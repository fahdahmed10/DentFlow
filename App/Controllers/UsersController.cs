using System.ComponentModel.DataAnnotations;
using App.Data;
using App.Models;
using App.Models.Entities;
using App.Models.ViewModels;
using App.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace App.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class UsersController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<UsersController> _logger;

    public UsersController(ApplicationDbContext db, ILogger<UsersController> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<IActionResult> Index(int page = 1)
    {
        const int pageSize = 10;

        var pendingRequests = await (
            from user in _db.Users.AsNoTracking()
            where user.IsPending
            join doctor in _db.Set<Doctor>().AsNoTracking()
                on user.Id equals doctor.UserId into doctorProfiles
            from doctor in doctorProfiles.DefaultIfEmpty()
            orderby user.CreatedAt
            select new PendingStaffRequestViewModel
            {
                Id = user.Id,
                Email = user.Email,
                FullName = user.FullName,
                RoleName = user.Role.Name,
                RequestedAt = user.CreatedAt,
                Specialty = doctor == null ? null : doctor.Specialty,
                LicenseNumber = doctor == null ? null : doctor.LicenseNumber
            })
            .ToListAsync();

        var normalUsers = _db.Users.Where(user => !user.IsPending);
        var totalUsers = await normalUsers.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalUsers / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var now = DateTimeOffset.UtcNow;
        var users = await normalUsers
            .AsNoTracking()
            .OrderByDescending(user => user.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(user => new UserListItemViewModel
            {
                Id = user.Id,
                Email = user.Email,
                FullName = user.FullName,
                RoleName = user.Role.Name,
                IsActive = user.IsActive,
                IsLocked = user.LockoutEnd.HasValue && user.LockoutEnd.Value > now,
                CreatedAt = user.CreatedAt
            })
            .ToListAsync();

        return View(new UserManagementViewModel
        {
            PendingRequests = pendingRequests,
            Users = users,
            Page = page,
            PageSize = pageSize,
            TotalUsers = totalUsers,
            TotalPages = totalPages
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(string id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(candidate => candidate.Id == id);
        if (user is null)
        {
            TempData["Error"] = "The account was not found.";
            return RedirectToAction(nameof(Index));
        }

        if (!user.IsPending)
        {
            TempData["Error"] = "This account is not a pending request.";
            return RedirectToAction(nameof(Index));
        }

        user.IsPending = false;
        user.IsActive = true;
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Approving pending user {UserId} failed.", id);
            TempData["Error"] = "The account could not be approved. Please try again.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "Account approved. The user can now sign in.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(string id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(candidate => candidate.Id == id);
        if (user is null)
        {
            TempData["Error"] = "The account was not found.";
            return RedirectToAction(nameof(Index));
        }

        if (!user.IsPending)
        {
            TempData["Error"] = "This account is not a pending request.";
            return RedirectToAction(nameof(Index));
        }

        var doctor = await _db.Set<Doctor>().FirstOrDefaultAsync(candidate => candidate.UserId == id);
        if (doctor is not null)
        {
            _db.Set<Doctor>().Remove(doctor);
        }

        // This is the single exception to the no-delete rule. A pending request never signed in, so it has no audit history that other tables reference.
        _db.Users.Remove(user);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Rejecting pending user {UserId} failed.", id);
            TempData["Error"] = "The request could not be rejected. Please try again.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "The request was rejected.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateRolesAsync();
        return View(new UserCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserCreateViewModel model)
    {
        var role = await _db.Roles.SingleOrDefaultAsync(role =>
            role.RoleId == model.RoleId &&
            (role.Name == RoleNames.Admin ||
             role.Name == RoleNames.Doctor ||
             role.Name == RoleNames.Receptionist));
        if (role is null)
        {
            ModelState.AddModelError(nameof(model.RoleId), "Please choose a valid role.");
            await PopulateRolesAsync(model.RoleId);
            return View(model);
        }

        model.RoleName = role.Name;
        foreach (var validationResult in model.Validate(new ValidationContext(model)))
        {
            foreach (var memberName in validationResult.MemberNames)
            {
                ModelState.AddModelError(memberName, validationResult.ErrorMessage ?? "Invalid value.");
            }
        }

        if (!ModelState.IsValid)
        {
            await PopulateRolesAsync(model.RoleId);
            return View(model);
        }

        var email = model.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(user => user.Email.ToLower() == email))
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
            await PopulateRolesAsync(model.RoleId);
            return View(model);
        }

        var licenseNumber = model.LicenseNumber?.Trim();
        if (role.Name == RoleNames.Doctor &&
            await _db.Set<Doctor>().AnyAsync(doctor => doctor.LicenseNumber == licenseNumber))
        {
            ModelState.AddModelError(nameof(model.LicenseNumber), "A Doctor with this license number already exists.");
            await PopulateRolesAsync(model.RoleId);
            return View(model);
        }

        var user = new ApplicationUser
        {
            Email = email,
            FullName = model.FullName.Trim(),
            PasswordHash = PasswordHasher.Hash(model.Password),
            IsActive = true,
            RoleId = role.RoleId
        };

        Doctor? doctorProfile = null;
        if (role.Name == RoleNames.Doctor)
        {
            doctorProfile = new Doctor
            {
                UserId = user.Id,
                Specialty = model.Specialty!.Trim(),
                LicenseNumber = licenseNumber!,
                Bio = string.IsNullOrWhiteSpace(model.Bio) ? null : model.Bio.Trim(),
                ExternalCalendarId = null
            };
        }

        _db.Users.Add(user);
        if (doctorProfile is not null)
        {
            _db.Set<Doctor>().Add(doctorProfile);
        }

        try
        {
            // One SaveChanges keeps a Doctor account and its profile atomic.
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Creating user account for {Email} failed.", email);
            ModelState.AddModelError(string.Empty, "User creation failed. Please try again.");
            await PopulateRolesAsync(model.RoleId);
            return View(model);
        }

        TempData["Success"] = "User account created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Activate(string id, int page = 1)
    {
        return ChangeActiveAsync(id, true, page);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Deactivate(string id, int page = 1)
    {
        return ChangeActiveAsync(id, false, page);
    }

    private async Task<IActionResult> ChangeActiveAsync(string id, bool newValue, int page)
    {
        var user = await _db.Users.FirstOrDefaultAsync(candidate => candidate.Id == id);
        if (user is null)
        {
            TempData["Error"] = "The user account was not found.";
            return RedirectToAction(nameof(Index), new { page });
        }

        if (user.IsPending)
        {
            TempData["Error"] = "This account is a pending request. Use Approve or Reject.";
            return RedirectToAction(nameof(Index), new { page });
        }

        if (!newValue && id == User.GetUserId())
        {
            TempData["Error"] = "You cannot deactivate your own account.";
            return RedirectToAction(nameof(Index), new { page });
        }

        if (user.IsActive == newValue)
        {
            TempData["Error"] = newValue
                ? "The account is already active."
                : "The account is already inactive.";
            return RedirectToAction(nameof(Index), new { page });
        }

        if (!newValue)
        {
            var adminRoleId = await _db.Roles
                .Where(role => role.Name == RoleNames.Admin)
                .Select(role => role.RoleId)
                .SingleOrDefaultAsync();

            if (adminRoleId == 0)
            {
                TempData["Error"] = "The Admin role could not be verified. The account was not changed.";
                return RedirectToAction(nameof(Index), new { page });
            }

            if (user.RoleId == adminRoleId)
            {
                var activeAdminCount = await _db.Users.CountAsync(candidate =>
                    candidate.IsActive && candidate.RoleId == adminRoleId);
                if (activeAdminCount <= 1)
                {
                    TempData["Error"] = "At least one active Admin account must remain.";
                    return RedirectToAction(nameof(Index), new { page });
                }
            }
        }

        user.IsActive = newValue;
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Changing active status for user {UserId} failed.", id);
            TempData["Error"] = "The user account could not be updated. Please try again.";
            return RedirectToAction(nameof(Index), new { page });
        }

        TempData["Success"] = newValue ? "User account activated." : "User account deactivated.";
        return RedirectToAction(nameof(Index), new { page });
    }

    private async Task PopulateRolesAsync(int? selectedRoleId = null)
    {
        var roles = await _db.Roles
            .AsNoTracking()
            .Where(role =>
                role.Name == RoleNames.Admin ||
                role.Name == RoleNames.Doctor ||
                role.Name == RoleNames.Receptionist)
            .OrderBy(role => role.Name)
            .ToListAsync();

        ViewBag.RoleId = new SelectList(roles, nameof(Role.RoleId), nameof(Role.Name), selectedRoleId);
        ViewBag.DoctorRoleId = roles
            .Where(role => role.Name == RoleNames.Doctor)
            .Select(role => role.RoleId)
            .SingleOrDefault();
    }
}

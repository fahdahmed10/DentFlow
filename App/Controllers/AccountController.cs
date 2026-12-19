using System.Security.Claims;
using App.Data;
using App.Models;
using App.Models.Entities;
using App.Models.ViewModels;
using App.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace App.Controllers;

public class AccountController : Controller
{
    // After this many wrong passwords in a row, the account is locked for LockoutDuration.
    private const int MaxFailedLogins = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(5);
    private static readonly string DummyHash = PasswordHasher.Hash(Guid.NewGuid().ToString());

    private readonly ApplicationDbContext _db;
    private readonly ILogger<AccountController> _logger;

    public AccountController(ApplicationDbContext db, ILogger<AccountController> logger)
    {
        _db = db;
        _logger = logger;
    }

    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Emails are stored in lower case, so "Reception@Clinic.test" finds the same user.
        var email = model.Email.Trim().ToLowerInvariant();
        var user = await _db.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Email == email);

        if (user is null)
        {
            // Spend password-hash time for unknown accounts to reduce timing differences.
            _ = PasswordHasher.Verify(model.Password, DummyHash);
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        if (!user.IsActive)
        {
            if (!PasswordHasher.Verify(model.Password, user.PasswordHash))
            {
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
                return View(model);
            }

            // Show account state only after the password is proven, so strangers cannot enumerate accounts.
            ModelState.AddModelError(
                string.Empty,
                user.IsPending
                    ? "Your account is waiting for administrator approval. You will be able to sign in once it is approved."
                    : "Your account has been deactivated. Please contact the clinic.");
            return View(model);
        }

        if (user.LockoutEnd > DateTimeOffset.UtcNow)
        {
            ModelState.AddModelError(string.Empty, "Your account is temporarily locked. Please try again later.");
            return View(model);
        }

        if (!PasswordHasher.Verify(model.Password, user.PasswordHash))
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= MaxFailedLogins)
            {
                user.FailedLoginCount = 0;
                user.LockoutEnd = DateTimeOffset.UtcNow.Add(LockoutDuration);
            }
            await _db.SaveChangesAsync();

            ModelState.AddModelError(string.Empty, user.LockoutEnd > DateTimeOffset.UtcNow
                ? "Your account is temporarily locked. Please try again later."
                : "Invalid email or password.");
            return View(model);
        }

        // Correct password: clear the failure counter and issue the authentication cookie.
        user.FailedLoginCount = 0;
        user.LockoutEnd = null;
        await _db.SaveChangesAsync();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.Email), // shown in the navigation bar as User.Identity.Name
            new(ClaimTypes.Role, user.Role.Name)
        };
        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = model.RememberMe });

        return RedirectToLocal(model.ReturnUrl, user.Role.Name);
    }

    [AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new RegisterViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(user => user.Email == email))
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
            return View(model);
        }

        var existingPatient = await _db.Patients
            .Where(patient => patient.Email.ToLower() == email.ToLower())
            .Select(patient => new { patient.UserId })
            .FirstOrDefaultAsync();
        if (existingPatient is not null)
        {
            ModelState.AddModelError(
                nameof(model.Email),
                existingPatient.UserId is null
                    ? "A patient record with this email already exists. Please contact the clinic so staff can link your account."
                    : "An account with this email already exists.");
            return View(model);
        }

        var role = await _db.Roles.SingleOrDefaultAsync(role => role.Name == RoleNames.Patient);
        if (role is null)
        {
            _logger.LogError("Patient registration failed because the Patient role does not exist.");
            ModelState.AddModelError(string.Empty, "Registration failed. Please try again.");
            return View(model);
        }

        var user = new ApplicationUser
        {
            Email = email,
            FullName = $"{model.FirstName.Trim()} {model.LastName.Trim()}".Trim(),
            PasswordHash = PasswordHasher.Hash(model.Password),
            IsActive = true,
            RoleId = role.RoleId
        };
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var patient = new Patient
        {
            FirstName = model.FirstName.Trim(),
            MiddleName = model.MiddleName?.Trim() ?? string.Empty,
            LastName = model.LastName.Trim(),
            DateOfBirth = model.DateOfBirth!.Value,
            Gender = model.Gender.Trim(),
            PhoneNumbers = model.PhoneNumbers.Trim(),
            Email = email,
            Address = model.Address.Trim(),
            PhotoPath = string.Empty,
            CreatedAt = today,
            CreatedById = user.Id,
            UpdatedAt = today,
            UpdatedById = null,
            UserId = user.Id
        };

        _db.Users.Add(user);
        _db.Patients.Add(patient);
        try
        {
            // One SaveChanges keeps the account and its patient profile atomic.
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Patient registration failed for {Email}.", email);
            ModelState.AddModelError(string.Empty, "Registration failed. Please try again.");
            return View(model);
        }

        TempData["Success"] = "Account created. You can now sign in.";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult RequestStaffAccess()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new StaffRequestViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestStaffAccess(StaffRequestViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (model.RequestedRole != RoleNames.Receptionist && model.RequestedRole != RoleNames.Doctor)
        {
            ModelState.AddModelError(nameof(model.RequestedRole), "Please select Receptionist or Doctor.");
            return View(model);
        }

        var email = model.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(user => user.Email.ToLower() == email))
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
            return View(model);
        }

        var licenseNumber = model.LicenseNumber?.Trim();
        if (model.RequestedRole == RoleNames.Doctor &&
            await _db.Set<Doctor>().AnyAsync(doctor => doctor.LicenseNumber == licenseNumber))
        {
            ModelState.AddModelError(nameof(model.LicenseNumber), "A Doctor with this license number already exists.");
            return View(model);
        }

        var role = await _db.Roles.SingleOrDefaultAsync(role => role.Name == model.RequestedRole);
        if (role is null)
        {
            _logger.LogError("Staff access request failed because role {Role} does not exist.", model.RequestedRole);
            ModelState.AddModelError(string.Empty, "Your request could not be submitted. Please try again.");
            return View(model);
        }

        var user = new ApplicationUser
        {
            Email = email,
            FullName = model.FullName.Trim(),
            PasswordHash = PasswordHasher.Hash(model.Password),
            IsActive = false,
            IsPending = true,
            RoleId = role.RoleId
        };

        Doctor? doctorProfile = null;
        if (model.RequestedRole == RoleNames.Doctor)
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
            // One SaveChanges keeps a Doctor's pending account and profile atomic.
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Staff access request failed for {Email}.", email);
            ModelState.AddModelError(string.Empty, "Your request could not be submitted. Please try again.");
            return View(model);
        }

        TempData["Success"] = "Your request was received. An administrator must approve it before you can sign in.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }

    // Only redirect to URLs inside this site, so a crafted ?returnUrl=https://evil.example cannot bounce users away.
    private IActionResult RedirectToLocal(string? returnUrl, string roleName)
    {
        if (Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl!);
        }

        return roleName == RoleNames.Patient
            ? RedirectToAction("Index", "Profile")
            : RedirectToAction("Index", "Home");
    }
}

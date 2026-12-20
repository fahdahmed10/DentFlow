using App.Data;
using App.Models;
using App.Models.Entities;
using App.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace App.Controllers;

// Class-level [Authorize]: everyone must be logged in. Edit is narrowed to Admin below.
[Authorize]
public class DoctorsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<DoctorsController> _logger;

    public DoctorsController(ApplicationDbContext db, ILogger<DoctorsController> logger)
    {
        _db = db;
        _logger = logger;
    }

    // GET /Doctors
    public async Task<IActionResult> Index()
    {
        var doctors = await _db.Set<Doctor>()
            .AsNoTracking()
            .OrderBy(d => d.User.FullName)
            .Select(d => new DoctorListItem
            {
                DoctorId = d.DoctorId,
                FullName = d.User.FullName,
                Specialty = d.Specialty,
                Bio = d.Bio
            })
            .ToListAsync();

        return View(doctors);
    }

    // GET /Doctors/Details/3
    public async Task<IActionResult> Details(int id)
    {
        var doctor = await _db.Set<Doctor>()
            .AsNoTracking()
            .Where(d => d.DoctorId == id)
            .Select(d => new DoctorDetailsViewModel
            {
                DoctorId = d.DoctorId,
                FullName = d.User.FullName,
                Specialty = d.Specialty,
                Bio = d.Bio,
                Email = d.User.Email,
                LicenseNumber = d.LicenseNumber
            })
            .SingleOrDefaultAsync();

        if (doctor is null)
        {
            return NotFound();
        }

        // Private details are removed on the server, not just hidden in the view.
        var isStaff = User.IsInRole(RoleNames.Admin) ||
                      User.IsInRole(RoleNames.Receptionist) ||
                      User.IsInRole(RoleNames.Doctor);

        if (!isStaff)
        {
            doctor.Email = null;
            doctor.LicenseNumber = null;
        }

        doctor.CanEdit = User.IsInRole(RoleNames.Admin);

        return View(doctor);
    }

    // GET /Doctors/Edit/3
    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var doctor = await _db.Set<Doctor>()
            .AsNoTracking()
            .Where(d => d.DoctorId == id)
            .Select(d => new DoctorEditViewModel
            {
                DoctorId = d.DoctorId,
                FullName = d.User.FullName,
                Specialty = d.Specialty,
                LicenseNumber = d.LicenseNumber,
                Bio = d.Bio
            })
            .SingleOrDefaultAsync();

        return doctor is null ? NotFound() : View(doctor);
    }

    // POST /Doctors/Edit/3
    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DoctorEditViewModel model)
    {
        if (id != model.DoctorId)
        {
            return BadRequest();
        }

        // Tracked on purpose: EF Core sees our changes and writes the UPDATE.
        var doctor = await _db.Set<Doctor>()
            .Include(d => d.User)
            .SingleOrDefaultAsync(d => d.DoctorId == id);

        if (doctor is null)
        {
            return NotFound();
        }

        model.FullName = doctor.User.FullName;   // never trust the form for the name

        var license = model.LicenseNumber?.Trim() ?? string.Empty;
        if (!string.IsNullOrEmpty(license) &&
            await _db.Set<Doctor>().AnyAsync(d => d.DoctorId != id && d.LicenseNumber == license))
        {
            ModelState.AddModelError(nameof(model.LicenseNumber), "Another doctor already uses this license number.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        doctor.Specialty = model.Specialty.Trim();
        doctor.LicenseNumber = license;
        doctor.Bio = string.IsNullOrWhiteSpace(model.Bio) ? null : model.Bio.Trim();

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Updating doctor {DoctorId} failed.", id);
            ModelState.AddModelError(string.Empty, "The doctor profile could not be saved. Please try again.");
            return View(model);
        }

        TempData["Success"] = "Doctor profile updated.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
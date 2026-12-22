using App.Data;
using App.Models;
using App.Models.Entities;
using App.Models.ViewModels;
using App.Services;
using App.Services.Calendar;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace App.Controllers;

// Class-level [Authorize]: everyone must be logged in. Edit is narrowed to Admin below.
[Authorize]
public class DoctorsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IPhotoStorage _photos;
    private readonly ICalendarService _calendar;
    private readonly AppointmentService _appointments;
    private readonly ILogger<DoctorsController> _logger;

    public DoctorsController(
        ApplicationDbContext db,
        IPhotoStorage photos,
        ICalendarService calendar,
        AppointmentService appointments,
        ILogger<DoctorsController> logger)
    {
        _db = db;
        _photos = photos;
        _calendar = calendar;
        _appointments = appointments;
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
                Bio = d.Bio,
                PhotoPath = d.User.PhotoPath
            })
            .ToListAsync();

        return View(doctors);
    }

    // GET /Doctors/Details/3
    public async Task<IActionResult> Details(int id)
    {
        var userId = User.GetUserId();

        var doctor = await _db.Set<Doctor>()
            .AsNoTracking()
            .Where(d => d.DoctorId == id)
            .Select(d => new DoctorDetailsViewModel
            {
                DoctorId = d.DoctorId,
                FullName = d.User.FullName,
                Specialty = d.Specialty,
                Bio = d.Bio,
                PhotoPath = d.User.PhotoPath,
                Email = d.User.Email,
                LicenseNumber = d.LicenseNumber,
                IsOwnProfile = d.UserId == userId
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
                Bio = d.Bio,
                CalendarId = d.ExternalCalendarId,
                CurrentPhotoPath = d.User.PhotoPath ?? string.Empty
            })
            .SingleOrDefaultAsync();

        if (doctor is null)
        {
            return NotFound();
        }

        doctor.CalendarServiceAccount = _calendar.ServiceAccountEmail;
        return View(doctor);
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

        // Never trust the form for the name or the photo path.
        model.FullName = doctor.User.FullName;
        model.CurrentPhotoPath = doctor.User.PhotoPath ?? string.Empty;
        model.CalendarServiceAccount = _calendar.ServiceAccountEmail;

        var license = model.LicenseNumber?.Trim() ?? string.Empty;
        if (!string.IsNullOrEmpty(license) &&
            await _db.Set<Doctor>().AnyAsync(d => d.DoctorId != id && d.LicenseNumber == license))
        {
            ModelState.AddModelError(nameof(model.LicenseNumber), "Another doctor already uses this license number.");
        }

        var oldCalendarId = doctor.ExternalCalendarId;
        var calendarId = string.IsNullOrWhiteSpace(model.CalendarId) ? null : model.CalendarId.Trim();
        var calendarChanged = calendarId != oldCalendarId;
        if (calendarChanged && calendarId is not null && ModelState.IsValid)
        {
            if (await _db.Set<Doctor>().AnyAsync(d => d.DoctorId != id && d.ExternalCalendarId == calendarId))
            {
                ModelState.AddModelError(nameof(model.CalendarId), "Another doctor already uses this calendar.");
            }
            else
            {
                try
                {
                    await _calendar.CheckAccessAsync(calendarId, HttpContext.RequestAborted);
                }
                catch (CalendarSyncException ex)
                {
                    ModelState.AddModelError(nameof(model.CalendarId), ex.Message);
                }
            }
        }

        // Same photo rules as patients (size, type, real image bytes).
        var photoError = await _photos.ValidateAsync(model.Photo);
        if (photoError is not null)
        {
            ModelState.AddModelError(nameof(model.Photo), photoError);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Photo decision: replace, remove, or keep.
        var oldPhotoPath = doctor.User.PhotoPath;
        string? newPhotoPath = null;

        if (model.Photo is not null && model.Photo.Length > 0)
        {
            // Save the new file first. The old one is deleted only after the database update succeeds.
            newPhotoPath = await _photos.SaveAsync(model.Photo);
            doctor.User.PhotoPath = newPhotoPath;
        }
        else if (model.RemovePhoto)
        {
            doctor.User.PhotoPath = null;
        }

        doctor.Specialty = model.Specialty.Trim();
        doctor.LicenseNumber = license;
        doctor.Bio = string.IsNullOrWhiteSpace(model.Bio) ? null : model.Bio.Trim();
        doctor.ExternalCalendarId = calendarId;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Updating doctor {DoctorId} failed.", id);

            // Not saved: remove the new file so no orphan stays on disk.
            _photos.Delete(newPhotoPath);

            ModelState.AddModelError(string.Empty, "The doctor profile could not be saved. Please try again.");
            return View(model);
        }

        // Saved: the old file is no longer referenced.
        if (!string.Equals(oldPhotoPath, doctor.User.PhotoPath, StringComparison.Ordinal))
        {
            _photos.Delete(oldPhotoPath);
        }

        if (calendarChanged)
        {
            TempData["Warning"] = await _appointments.MoveDoctorEventsAsync(id, oldCalendarId);
        }

        TempData["Success"] = "Doctor profile updated.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
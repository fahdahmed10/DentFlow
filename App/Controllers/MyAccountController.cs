using App.Data;
using App.Models;
using App.Models.Entities;
using App.Models.ViewModels;
using App.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace App.Controllers;

// Every signed-in user edits their OWN account here. There is deliberately no id parameter:
// the user id always comes from the login cookie, so nobody can edit someone else.
[Authorize]
public class MyAccountController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IPhotoStorage _photos;
    private readonly ILogger<MyAccountController> _logger;

    public MyAccountController(ApplicationDbContext db, IPhotoStorage photos, ILogger<MyAccountController> logger)
    {
        _db = db;
        _photos = photos;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var (user, patient, doctor) = await LoadAsync();

        var model = new MyAccountViewModel
        {
            NewFullName = user.FullName,
            PhoneNumbers = patient?.PhoneNumbers,
            Address = patient?.Address,
            Bio = doctor?.Bio
        };
        FillDisplayFields(model, user, patient, doctor);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(MyAccountViewModel model)
    {
        var (user, patient, doctor) = await LoadAsync();
        FillDisplayFields(model, user, patient, doctor);

        // Required only for the roles that actually have the field.
        if (model.CanEditName && string.IsNullOrWhiteSpace(model.NewFullName))
        {
            ModelState.AddModelError(nameof(model.NewFullName), "Full name is required.");
        }

        if (patient is not null)
        {
            if (string.IsNullOrWhiteSpace(model.PhoneNumbers))
            {
                ModelState.AddModelError(nameof(model.PhoneNumbers), "Phone number is required.");
            }

            if (string.IsNullOrWhiteSpace(model.Address))
            {
                ModelState.AddModelError(nameof(model.Address), "Address is required.");
            }
        }

        var photoError = await _photos.ValidateAsync(model.Photo);
        if (photoError is not null)
        {
            ModelState.AddModelError(nameof(model.Photo), photoError);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var oldPhotoPath = model.CurrentPhotoPath;
        var photoPath = oldPhotoPath;
        string? newPhotoPath = null;

        if (model.Photo is not null && model.Photo.Length > 0)
        {
            newPhotoPath = await _photos.SaveAsync(model.Photo);
            photoPath = newPhotoPath;
        }
        else if (model.RemovePhoto)
        {
            photoPath = null;
        }

        // Copy only the allowed fields. Anything else in the request is ignored.
        if (model.CanEditName)
        {
            user.FullName = model.NewFullName!.Trim();
        }

        if (patient is not null)
        {
            patient.PhoneNumbers = model.PhoneNumbers!.Trim();
            patient.Address = model.Address!.Trim();
            patient.PhotoPath = photoPath ?? string.Empty;
            patient.UpdatedAt = DateOnly.FromDateTime(DateTime.UtcNow);
            patient.UpdatedById = user.Id;
        }
        else if (doctor is not null)
        {
            doctor.Bio = string.IsNullOrWhiteSpace(model.Bio) ? null : model.Bio.Trim();
        }

        if (patient is null)
        {
            user.PhotoPath = photoPath;
        }

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Updating the account of user {UserId} failed.", user.Id);
            _photos.Delete(newPhotoPath); // not saved, so do not leave the new file behind
            ModelState.AddModelError(string.Empty, "Your changes could not be saved. Please try again.");
            return View(model);
        }

        if (oldPhotoPath != photoPath)
        {
            _photos.Delete(oldPhotoPath);
        }

        TempData["Success"] = "Your profile was updated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<(ApplicationUser User, Patient? Patient, Doctor? Doctor)> LoadAsync()
    {
        var userId = User.GetUserId();
        var user = await _db.Users.Include(u => u.Role).SingleAsync(u => u.Id == userId);

        var patient = User.IsInRole(RoleNames.Patient)
            ? await _db.Patients.SingleOrDefaultAsync(p => p.UserId == userId)
            : null;
        var doctor = User.IsInRole(RoleNames.Doctor)
            ? await _db.Set<Doctor>().SingleOrDefaultAsync(d => d.UserId == userId)
            : null;

        return (user, patient, doctor);
    }

    private void FillDisplayFields(MyAccountViewModel model, ApplicationUser user, Patient? patient, Doctor? doctor)
    {
        model.FullName = user.FullName;
        model.Email = user.Email;
        model.Role = user.Role.Name;
        // Names of patients and doctors appear on medical records, so only staff desk roles may change theirs.
        model.CanEditName = User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.Receptionist);
        model.HasPatientRecord = patient is not null;
        model.HasDoctorRecord = doctor is not null;
        model.CurrentPhotoPath = patient is not null ? patient.PhotoPath : user.PhotoPath;

        if (patient is not null)
        {
            model.FullName = string.Join(" ", new[] { patient.FirstName, patient.MiddleName, patient.LastName }
                .Where(part => !string.IsNullOrWhiteSpace(part)));
        }
    }
}

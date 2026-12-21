using App.Data;
using App.Models;
using App.Models.Entities;
using App.Models.ViewModels;
using App.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace App.Controllers;

[Authorize(Roles = RoleNames.PatientViewers)]
public class PatientsController : Controller
{
    // Class-level [Authorize]: every action in this controller requires login. Do not remove it.
    // Role rules: class level = who may enter; action level = narrower rule. Both must pass.

    private readonly ApplicationDbContext _db;
    private readonly IPhotoStorage _photos;
    private readonly ILogger<PatientsController> _logger;


    // Dependency injection: ASP.NET Core passes in the DbContext registered in Program.cs.
    public PatientsController(
        ApplicationDbContext db,
        IPhotoStorage photos,
        ILogger<PatientsController> logger)
    {
        _db = db;
        _photos = photos;
        _logger = logger;
    }

       // GET /Patients?page=2: show one page of the patients table.
    public async Task<IActionResult> Index(int page = 1)
    {
        const int pageSize = 10;

        IQueryable<Patient> query = _db.Patients;

        if (User.IsInRole(RoleNames.Doctor))
        {
            query = query.ServedByDoctor(User.GetUserId());
        }

        var totalPatients = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalPatients / (double)pageSize));

        // A user can type any number in the URL (?page=-5 or ?page=999): keep it inside 1..totalPages.
        page = Math.Clamp(page, 1, totalPages);

        // Skip + Take = pagination. Page 3 with size 10 means: skip the first 20 rows, take the next 10.
        // EF Core turns this into SQL (ORDER BY ... OFFSET 20 LIMIT 10), so only 10 rows leave the database.
        var patients = await query
            .AsNoTracking()                          // read-only list, no need for EF change tracking
            .OrderByDescending(p => p.PatientId)     // newest first: a just-registered patient shows on page 1
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new PatientListItem
            {
                PatientId = p.PatientId,
                FirstName = p.FirstName,
                MiddleName = p.MiddleName,
                LastName = p.LastName,
                DateOfBirth = p.DateOfBirth,
                PhoneNumbers = p.PhoneNumbers,
                Email = p.Email,
                PhotoPath = p.PhotoPath
            })
            .ToListAsync();                          // the query only runs here

        return View(new PatientListViewModel
        {
            Patients = patients,
            Page = page,
            PageSize = pageSize,
            TotalPatients = totalPatients,
            TotalPages = totalPages
        });
    }

    // GET /Patients/Create: show the empty "Register patient" form.
    [Authorize(Roles = RoleNames.PatientEditors)]
    [HttpGet]
    public IActionResult Create()
    {
        return View(new PatientCreateViewModel());
    }

    // POST /Patients/Create: validate the form, save the patient, then redirect to the list.
    [Authorize(Roles = RoleNames.PatientEditors)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PatientCreateViewModel model)
    {
        // Model binding has already filled `model` and run the data annotations ([Required] etc.).
        // The unique-email rule needs the database, so it is checked here.
        // Compared in lower case so "Omar@x.com" and "omar@x.com" count as the same email.
        var email = model.Email.Trim();
        if (!string.IsNullOrEmpty(email) &&
            await _db.Patients.AnyAsync(p => p.Email.ToLower() == email.ToLower()))
        {
            ModelState.AddModelError(nameof(model.Email), "A patient with this email is already registered.");
        }

        // Photo rules (size, type, real image bytes) live in PhotoStorage so every screen shares them.
        var photoError = await _photos.ValidateAsync(model.Photo);
        if (photoError is not null)
        {
            ModelState.AddModelError(nameof(model.Photo), photoError);
        }

        if (!ModelState.IsValid)
        {
            // Show the same form again, keeping what the user typed, with the error messages.
            // (A browser cannot refill a file input, so the user picks the photo again.)
            return View(model);
        }

        // Save the file first, so we know the path to store. Null means "no photo chosen".
        string? photoPath = null;
        if (model.Photo is not null && model.Photo.Length > 0)
        {
            photoPath = await _photos.SaveAsync(model.Photo);
        }

        // Map the ViewModel to the entity. Only the fields listed here can reach the database.
        var patient = new Patient
        {
            FirstName = model.FirstName.Trim(),
            MiddleName = model.MiddleName?.Trim() ?? string.Empty, // column is NOT NULL
            LastName = model.LastName.Trim(),
            DateOfBirth = model.DateOfBirth!.Value,                // [Required] guarantees a value here
            CreatedById = User.GetUserId(),
            CreatedAt = DateOnly.FromDateTime(DateTime.UtcNow),
            UpdatedAt = DateOnly.FromDateTime(DateTime.UtcNow),
            Gender = model.Gender,
            PhoneNumbers = model.PhoneNumbers.Trim(),
            Email = email,
            Address = model.Address.Trim(),
            PhotoPath = photoPath ?? string.Empty                  // column is NOT NULL; empty = no photo                              // set by the photo upload (member 4)
            // PatientId: generated by the database on INSERT.
        };

        _db.Patients.Add(patient);

        try
        {
            await _db.SaveChangesAsync(); // INSERT; afterwards patient.PatientId holds the new ID
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Creating patient failed.");

            // The row was not saved, so do not leave an orphan photo file on disk.
            _photos.Delete(photoPath);

            // Safety net: e.g. two people registered the same email at the same moment,
            // so the unique index on Email rejected the second INSERT.
            ModelState.AddModelError(string.Empty, "The patient could not be saved. Please check the details and try again.");
            return View(model);
        }

        // TempData survives one redirect, so the list page can show this message.
        TempData["Success"] = $"Patient #{patient.PatientId} ({patient.FirstName} {patient.LastName}) was registered.";

        // Post/Redirect/Get: refreshing the next page will not submit the form again.
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    // MEMBER 5: EDIT (Step 8) AND DELETE (Step 9)
    // =====================================================================

    // GET /Patients/Edit/5?page=2: show the form pre-filled with the patient's current data.
    [Authorize(Roles = RoleNames.PatientEditors)]
    [HttpGet]
    public async Task<IActionResult> Edit(int id, int page = 1)
    {
        var patient = await _db.Patients
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.PatientId == id);

        // Handle a missing record (deleted meanwhile, or a typed URL): go back to the list with a message.
        if (patient is null)
        {
            TempData["Error"] = $"Patient #{id} was not found. It may have been deleted.";
            return RedirectToAction(nameof(Index), new { page });
        }

        // Entity -> ViewModel, so the form only ever sees the fields it may change.
        return View(new PatientEditViewModel
        {
            PatientId = patient.PatientId,
            Page = page,
            FirstName = patient.FirstName,
            MiddleName = patient.MiddleName,
            LastName = patient.LastName,
            DateOfBirth = patient.DateOfBirth,
            Gender = patient.Gender,
            PhoneNumbers = patient.PhoneNumbers,
            Email = patient.Email,
            Address = patient.Address,
            CurrentPhotoPath = patient.PhotoPath
        });
    }

    // POST /Patients/Edit/5: validate again, update the row, handle the photo, redirect to the list.
    [Authorize(Roles = RoleNames.PatientEditors)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PatientEditViewModel model)
    {
        // The ID in the URL and the ID in the form must agree.
        if (id != model.PatientId)
        {
            return BadRequest();
        }

        // Tracked on purpose (no AsNoTracking): EF Core notices our changes and writes an UPDATE.
        var patient = await _db.Patients.FirstOrDefaultAsync(p => p.PatientId == id);
        if (patient is null)
        {
            TempData["Error"] = $"Patient #{id} was not found. It may have been deleted.";
            return RedirectToAction(nameof(Index), new { page = model.Page });
        }

        // Never trust the form for the photo path: use the one stored in the database.
        model.CurrentPhotoPath = patient.PhotoPath;

        // Unique email, but ignore this patient's own row, otherwise saving without changing the email would fail.
        var email = model.Email?.Trim() ?? string.Empty;
        if (!string.IsNullOrEmpty(email) &&
            await _db.Patients.AnyAsync(p => p.PatientId != id && p.Email.ToLower() == email.ToLower()))
        {
            ModelState.AddModelError(nameof(model.Email), "Another patient with this email is already registered.");
        }

        // Same photo rules as registration (size, type, real image bytes).
        var photoError = await _photos.ValidateAsync(model.Photo);
        if (photoError is not null)
        {
            ModelState.AddModelError(nameof(model.Photo), photoError);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // ---- Photo decision: keep the current one, replace it, or remove it ----
        var oldPhotoPath = patient.PhotoPath;
        string? newPhotoPath = null;

        if (model.Photo is not null && model.Photo.Length > 0)
        {
            // Replace: save the new file first. The old file is deleted only AFTER the database update succeeds,
            // so a failed save never leaves the patient without their photo.
            newPhotoPath = await _photos.SaveAsync(model.Photo);
            patient.PhotoPath = newPhotoPath;
        }
        else if (model.RemovePhoto)
        {
            patient.PhotoPath = string.Empty; // column is NOT NULL; empty = no photo
        }
        // else: keep. PhotoPath is not touched.

        // Copy the form values onto the loaded entity. PatientId and CreatedAt are never changed.
        patient.FirstName = model.FirstName.Trim();
        patient.MiddleName = model.MiddleName?.Trim() ?? string.Empty;
        patient.LastName = model.LastName.Trim();
        patient.DateOfBirth = model.DateOfBirth!.Value;
        patient.Gender = model.Gender;
        patient.PhoneNumbers = model.PhoneNumbers.Trim();
        patient.Email = email;
        patient.Address = model.Address.Trim();
        patient.UpdatedById = User.GetUserId();
        patient.UpdatedAt = DateOnly.FromDateTime(DateTime.UtcNow);

        try
        {
            await _db.SaveChangesAsync(); // UPDATE ... WHERE PatientId = @id
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Updating patient {PatientId} failed.", id);

            // Not saved: remove the new file we just wrote, the old photo is still on disk and in the database.
            _photos.Delete(newPhotoPath);

            ModelState.AddModelError(string.Empty, "The patient could not be updated. Please check the details and try again.");
            return View(model);
        }

        // The update is saved, so the old file is no longer referenced: delete it.
        if (!string.Equals(oldPhotoPath, patient.PhotoPath, StringComparison.Ordinal))
        {
            _photos.Delete(oldPhotoPath);
        }

        TempData["Success"] = $"Patient #{patient.PatientId} ({patient.FirstName} {patient.LastName}) was updated.";
        return RedirectToAction(nameof(Index), new { page = model.Page });
    }

    // POST /Patients/Delete: the confirmation is a modal on the list page. POST only, never GET,
    // so a link, a crawler or a prefetch can never delete a patient.
    [Authorize(Roles = RoleNames.PatientDeleters)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int page = 1)
    {
        var patient = await _db.Patients.FirstOrDefaultAsync(p => p.PatientId == id);
        if (patient is null)
        {
            TempData["Error"] = $"Patient #{id} was not found. It may already have been deleted.";
            return RedirectToAction(nameof(Index), new { page });
        }

        // Remember what we need after the row is gone.
        var photoPath = patient.PhotoPath;
        var displayName = $"{patient.FirstName} {patient.LastName}";

        _db.Patients.Remove(patient);

        try
        {
            await _db.SaveChangesAsync(); // DELETE ... WHERE PatientId = @id
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Deleting patient {PatientId} failed.", id);

            // In Phase 2, a restrict rule on visits/files would land here if the patient still has records.
            TempData["Error"] = $"Patient #{id} ({displayName}) could not be deleted. They may still have linked records.";
            return RedirectToAction(nameof(Index), new { page });
        }

        // Only after the row is really gone, delete the photo file (no orphan files, no missing photos).
        _photos.Delete(photoPath);

        TempData["Success"] = $"Patient #{id} ({displayName}) was deleted.";

        // Index clamps the page number, so deleting the last row of the last page lands on the new last page.
        return RedirectToAction(nameof(Index), new { page });
    }
}
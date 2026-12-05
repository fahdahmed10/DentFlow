using App.Data;
using App.Models.Entities;
using App.Models.ViewModels;
using App.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace App.Controllers;

[Authorize]
public class PatientsController : Controller
{
    // Class-level [Authorize]: every action in this controller requires login. Do not remove it.

    private readonly ApplicationDbContext _db;
    private readonly IPhotoStorage _photos;


    // Dependency injection: ASP.NET Core passes in the DbContext registered in Program.cs.
    public PatientsController(ApplicationDbContext db, IPhotoStorage photos)
    {
        _db = db;
        _photos = photos;
    }

       // GET /Patients?page=2: show one page of the patients table.
    public async Task<IActionResult> Index(int page = 1)
    {
        const int pageSize = 10;

        var totalPatients = await _db.Patients.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalPatients / (double)pageSize));

        // A user can type any number in the URL (?page=-5 or ?page=999): keep it inside 1..totalPages.
        page = Math.Clamp(page, 1, totalPages);

        // Skip + Take = pagination. Page 3 with size 10 means: skip the first 20 rows, take the next 10.
        // EF Core turns this into SQL (ORDER BY ... OFFSET 20 LIMIT 10), so only 10 rows leave the database.
        var patients = await _db.Patients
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
    [HttpGet]
    public IActionResult Create()
    {
        return View(new PatientCreateViewModel());
    }

    // POST /Patients/Create: validate the form, save the patient, then redirect to the list.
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
            Gender = model.Gender,
            PhoneNumbers = model.PhoneNumbers.Trim(),
            Email = email,
            Address = model.Address.Trim(),
            PhotoPath = photoPath ?? string.Empty                  // column is NOT NULL; empty = no photo                              // set by the photo upload (member 4)
            // PatientId: generated by the database on INSERT.
            // CreatedAt: defaults to today in the Patient class.
        };

        _db.Patients.Add(patient);

        try
        {
            await _db.SaveChangesAsync(); // INSERT; afterwards patient.PatientId holds the new ID
        }
        catch (DbUpdateException)
        {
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
}

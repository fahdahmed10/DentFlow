using App.Data;
using App.Models;
using App.Models.Entities;
using App.Models.ViewModels;
using App.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace App.Controllers;

[Authorize]
public class DocumentsController : Controller
{
    private const string Uploaders = RoleNames.Admin + "," + RoleNames.Receptionist + "," + RoleNames.Doctor;
    private static readonly string[] DocumentTypes = ["XRay", "Scan", "Report", "Referral"];

    private readonly ApplicationDbContext _db;
    private readonly IPatientAccess _access;
    private readonly DocumentStorage _storage;

    public DocumentsController(ApplicationDbContext db, IPatientAccess access, DocumentStorage storage)
    {
        _db = db;
        _access = access;
        _storage = storage;
    }

    // "My files" link for a signed-in patient.
    [Authorize(Roles = RoleNames.Patient)]
    public async Task<IActionResult> Mine()
    {
        var id = await _access.GetOwnPatientIdAsync(User);
        return id is null
            ? RedirectToAction("Index", "Profile")
            : RedirectToAction(nameof(Index), new { patientId = id });
    }

    public async Task<IActionResult> Index(int patientId)
    {
        if (!await _access.CanAccessPatientAsync(User, patientId)) return Forbid();

        var patient = await _db.Patients.AsNoTracking().SingleOrDefaultAsync(p => p.PatientId == patientId);
        if (patient is null) return NotFound();

        return View(new DocumentsViewModel
        {
            PatientId = patientId,
            PatientName = $"{patient.FirstName} {patient.LastName}",
            Documents = await _db.Set<DepartmentDocument>().AsNoTracking()
                .Include(d => d.UploadedBy).Include(d => d.Visit)
                .Where(d => d.PatientId == patientId)
                .OrderByDescending(d => d.UploadedAt).ToListAsync(),
            Visits = await _db.Set<ClinicalVisit>().AsNoTracking()
                .Where(v => v.PatientId == patientId)
                .OrderByDescending(v => v.VisitDate).ToListAsync()
        });
    }

    [HttpPost]
    [Authorize(Roles = Uploaders)]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(DocumentStorage.MaxBytes + 1024 * 1024)]
    public async Task<IActionResult> Upload(int patientId, int? visitId, string documentType, IFormFile? file)
    {
        if (!await _access.CanAccessPatientAsync(User, patientId)) return Forbid();
        if (!await _db.Patients.AnyAsync(p => p.PatientId == patientId)) return NotFound();

        // A visit id from the form must belong to this patient.
        if (visitId is not null &&
            !await _db.Set<ClinicalVisit>().AnyAsync(v => v.VisitId == visitId && v.PatientId == patientId))
        {
            return BadRequest();
        }

        var error = DocumentTypes.Contains(documentType)
            ? await _storage.ValidateAsync(file)
            : "Choose a document type.";
        if (error is not null)
        {
            TempData["Error"] = error;
            return RedirectToAction(nameof(Index), new { patientId });
        }

        var originalName = Path.GetFileName(file!.FileName);
        if (originalName.Length > 255) originalName = originalName[^255..];

        var storedName = await _storage.SaveAsync(file);
        _db.Set<DepartmentDocument>().Add(new DepartmentDocument
        {
            PatientId = patientId,
            VisitId = visitId,
            UploadedById = User.GetUserId(),
            DocumentType = documentType,
            OriginalFileName = originalName,
            FilePath = storedName,
            UploadedAt = DateTime.UtcNow
        });

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            _storage.Delete(storedName); // no orphan file on disk
            throw;
        }

        TempData["Success"] = "File uploaded.";
        return RedirectToAction(nameof(Index), new { patientId });
    }

    public async Task<IActionResult> Download(int id)
    {
        var document = await _db.Set<DepartmentDocument>().AsNoTracking()
            .SingleOrDefaultAsync(d => d.DocumentId == id);
        if (document is null) return NotFound();
        if (!await _access.CanAccessPatientAsync(User, document.PatientId)) return Forbid();

        var path = _storage.PathOf(document.FilePath);
        if (!System.IO.File.Exists(path)) return NotFound();

        Response.Headers.XContentTypeOptions = "nosniff";
        return PhysicalFile(path, DocumentStorage.ContentTypeOf(document.FilePath), document.OriginalFileName);
    }

    // A file can be changed (edited, replaced, deleted) by the staff member who uploaded it, or by an admin.
    // The uploader id is compared with the id in the login cookie, never with anything from the form.
    private bool CanModify(DepartmentDocument document) =>
        User.IsInRole(RoleNames.Admin) || document.UploadedById == User.GetUserId();

    [Authorize(Roles = Uploaders)]
    public async Task<IActionResult> Edit(int id)
    {
        var document = await _db.Set<DepartmentDocument>().AsNoTracking()
            .Include(d => d.Patient)
            .SingleOrDefaultAsync(d => d.DocumentId == id);
        if (document is null) return NotFound();
        if (!CanModify(document)) return Forbid();

        return View(await BuildEditModelAsync(document, document.DocumentType, document.VisitId));
    }

    // Changes the type / visit link and, when a new file is chosen, replaces the stored file.
    [HttpPost]
    [Authorize(Roles = Uploaders)]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(DocumentStorage.MaxBytes + 1024 * 1024)]
    public async Task<IActionResult> Edit(int id, int? visitId, string documentType, IFormFile? file)
    {
        var document = await _db.Set<DepartmentDocument>().Include(d => d.Patient)
            .SingleOrDefaultAsync(d => d.DocumentId == id);
        if (document is null) return NotFound();
        if (!CanModify(document)) return Forbid();

        // A visit id from the form must belong to this patient.
        if (visitId is not null &&
            !await _db.Set<ClinicalVisit>().AnyAsync(v => v.VisitId == visitId && v.PatientId == document.PatientId))
        {
            return BadRequest();
        }

        // The file is optional here: leaving it empty keeps the current one.
        var replacing = file is not null && file.Length > 0;
        var error = !DocumentTypes.Contains(documentType)
            ? "Choose a document type."
            : replacing ? await _storage.ValidateAsync(file) : null;
        if (error is not null)
        {
            ViewBag.Error = error;
            return View(await BuildEditModelAsync(document, documentType, visitId));
        }

        var oldStoredName = document.FilePath;
        string? newStoredName = null;

        document.DocumentType = documentType;
        document.VisitId = visitId;

        if (replacing)
        {
            var originalName = Path.GetFileName(file!.FileName);
            if (originalName.Length > 255) originalName = originalName[^255..];

            newStoredName = await _storage.SaveAsync(file);
            document.FilePath = newStoredName;
            document.OriginalFileName = originalName;
            document.UploadedAt = DateTime.UtcNow; // time of the current file
        }

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            if (newStoredName is not null) _storage.Delete(newStoredName); // no orphan file on disk
            throw;
        }

        if (newStoredName is not null) _storage.Delete(oldStoredName); // only after the database points to the new file

        TempData["Success"] = replacing ? "File replaced." : "File details updated.";
        return RedirectToAction(nameof(Index), new { patientId = document.PatientId });
    }

    [HttpPost]
    [Authorize(Roles = Uploaders)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var document = await _db.Set<DepartmentDocument>().FindAsync(id);
        if (document is null) return NotFound();
        if (!CanModify(document)) return Forbid();

        _db.Remove(document);
        await _db.SaveChangesAsync();
        _storage.Delete(document.FilePath);

        TempData["Success"] = "File deleted.";
        return RedirectToAction(nameof(Index), new { patientId = document.PatientId });
    }

    private async Task<DocumentEditViewModel> BuildEditModelAsync(DepartmentDocument document, string documentType, int? visitId) =>
        new()
        {
            DocumentId = document.DocumentId,
            PatientId = document.PatientId,
            PatientName = $"{document.Patient.FirstName} {document.Patient.LastName}",
            CurrentFileName = document.OriginalFileName,
            DocumentType = documentType,
            VisitId = visitId,
            Visits = await _db.Set<ClinicalVisit>().AsNoTracking()
                .Where(v => v.PatientId == document.PatientId)
                .OrderByDescending(v => v.VisitDate).ToListAsync()
        };
}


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

[Authorize(Roles = RoleNames.Admin + "," + RoleNames.Receptionist + "," + RoleNames.Doctor)]
public class ClinicalVisitsController : Controller
{
    private readonly ApplicationDbContext _db;

    public ClinicalVisitsController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET: /ClinicalVisits/Create
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new ClinicalVisitCreateViewModel
        {
            Treatments = [new TreatmentInputViewModel()]
        };

        await PopulateOptionsAsync(model);

        return View(model);
    }

    // POST: /ClinicalVisits/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClinicalVisitCreateViewModel model)
    {
        var isDoctor = User.IsInRole(RoleNames.Doctor);
        int? doctorId;

        if (isDoctor)
        {
            // A doctor must use their own linked Doctor record.
            var userId = User.GetUserId();

            doctorId = await _db.Set<Doctor>()
                .Where(d => d.UserId == userId)
                .Select(d => (int?)d.DoctorId)
                .SingleOrDefaultAsync();

            if (doctorId is null)
            {
                return Forbid();
            }
        }
        else
        {
            doctorId = model.DoctorId;
        }

        // Validate that the selected patient exists.
        var patientExists = model.PatientId.HasValue &&
            await _db.Patients.AnyAsync(p => p.PatientId == model.PatientId.Value);

        if (!patientExists)
        {
            ModelState.AddModelError(nameof(model.PatientId),
                "Please select a valid patient.");
        }

        // Validate that the selected doctor exists.
        var doctorExists = doctorId.HasValue &&
            await _db.Set<Doctor>().AnyAsync(d => d.DoctorId == doctorId.Value);

        if (!doctorExists)
        {
            ModelState.AddModelError(nameof(model.DoctorId),
                "Please select a valid doctor.");
        }

        // An appointment must belong to the same patient and doctor.
        if (model.AppointmentId.HasValue &&
            patientExists && doctorExists)
        {
            var appointmentMatches = await _db.Set<Appointment>()
                .AnyAsync(a =>
                    a.AppointmentId == model.AppointmentId.Value &&
                    a.PatientId == model.PatientId!.Value &&
                    a.DoctorId == doctorId!.Value);

            if (!appointmentMatches)
            {
                ModelState.AddModelError(nameof(model.AppointmentId),
                    "The selected appointment does not match this patient and doctor.");
            }
        }

        // Additional treatment validation.
        for (var i = 0; i < model.Treatments.Count; i++)
        {
            var treatment = model.Treatments[i];

            if (treatment.ToothNumber.HasValue &&
                treatment.ToothNumber.Value <= 0)
            {
                ModelState.AddModelError(
                    $"Treatments[{i}].ToothNumber",
                    "Tooth number must be greater than zero.");
            }

            if (treatment.Cost < 0)
            {
                ModelState.AddModelError(
                    $"Treatments[{i}].Cost",
                    "Treatment cost cannot be negative.");
            }
        }

        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync(model);
            return View(model);
        }

        // Convert the form model into the database entity.
        var visit = new ClinicalVisit
        {
            PatientId = model.PatientId!.Value,
            DoctorId = doctorId!.Value,
            AppointmentId = model.AppointmentId,
            VisitDate = model.VisitDate!.Value,
            Stage = model.Stage,
            Outcome = model.Outcome?.Trim(),
            ClinicalNotes = model.ClinicalNotes?.Trim(),

            Treatments = model.Treatments.Select(t => new Treatment
            {
                Procedure = t.Procedure.Trim(),
                ToothNumber = t.ToothNumber,
                Notes = t.Notes?.Trim(),
                Cost = t.Cost
            }).ToList()
        };

        _db.Set<ClinicalVisit>().Add(visit);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty,
                "The clinical visit could not be saved. Please check the information and try again.");

            await PopulateOptionsAsync(model);
            return View(model);
        }

        TempData["Success"] = "Clinical visit recorded successfully.";

        return RedirectToAction(nameof(Details), new { id = visit.VisitId });
    }

    // GET: /ClinicalVisits/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var visit = await _db.Set<ClinicalVisit>()
            .AsNoTracking()
            .Include(v => v.Patient)
            .Include(v => v.Doctor)
                .ThenInclude(d => d.User)
            .Include(v => v.Treatments)
            .SingleOrDefaultAsync(v => v.VisitId == id);

        if (visit is null)
        {
            return NotFound();
        }

        // Doctors may view only their own visits.
        if (User.IsInRole(RoleNames.Doctor))
        {
            var userId = User.GetUserId();

            if (visit.Doctor.UserId != userId)
            {
                return Forbid();
            }
        }

        return View(visit);
    }

    // Populate dropdowns when displaying or redisplaying the form.
    private async Task PopulateOptionsAsync(
        ClinicalVisitCreateViewModel model)
    {
        model.PatientOptions = await _db.Patients
            .AsNoTracking()
            .OrderBy(p => p.FirstName)
            .ThenBy(p => p.LastName)
            .Select(p => new SelectListItem
            {
                Value = p.PatientId.ToString(),
                Text = p.FirstName + " " + p.LastName
            })
            .ToListAsync();

        if (User.IsInRole(RoleNames.Doctor))
    {
        var userId = User.GetUserId();

        var ownDoctor = await _db.Set<Doctor>()
            .AsNoTracking()
            .Where(d => d.UserId == userId)
            .Select(d => new
            {
                d.DoctorId,
                DoctorName = d.User.FullName
            })
            .SingleOrDefaultAsync();

        if (ownDoctor != null)
        {
            model.DoctorId = ownDoctor.DoctorId;

            model.DoctorOptions =
            [
                new SelectListItem
                {
                    Value = ownDoctor.DoctorId.ToString(),
                    Text = ownDoctor.DoctorName
                }
            ];
        }
        else
        {
            model.DoctorOptions = [];
        }
    }
    else
    {
        model.DoctorOptions = await _db.Set<Doctor>()
            .AsNoTracking()
            .OrderBy(d => d.User.FullName)
            .Select(d => new SelectListItem
            {
                Value = d.DoctorId.ToString(),
                Text = d.User.FullName
            })
            .ToListAsync();
    }
        }
}

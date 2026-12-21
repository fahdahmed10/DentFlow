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

    // GET: /ClinicalVisits/Create?patientId=3  or  /ClinicalVisits/Create?appointmentId=7
    [HttpGet]
    public async Task<IActionResult> Create(int? patientId, int? appointmentId)
    {
    if (!appointmentId.HasValue)
    {
        TempData["Error"] = "A visit can only be recorded from an existing appointment.";
        return patientId.HasValue
            ? RedirectToAction("Details", "Profile", new { id = patientId.Value })
            : RedirectToAction("Index", "Patients");
    }

    var appointment = await _db.Set<Appointment>()
        .AsNoTracking()
        .Include(a => a.Doctor)
        .SingleOrDefaultAsync(a => a.AppointmentId == appointmentId.Value);

    if (appointment is null)
    {
        return NotFound();
    }

    // A doctor may record visits only for their own appointments.
    if (User.IsInRole(RoleNames.Doctor) && appointment.Doctor.UserId != User.GetUserId())
    {
        return Forbid();
    }

    if (appointment.Status == AppointmentStatus.Cancelled)
    {
        TempData["Error"] = "A cancelled appointment cannot have a visit.";
        return RedirectToAction("Details", "Profile", new { id = appointment.PatientId });
    }
        if (appointment.StartAt > DateTime.UtcNow)
    {
        TempData["Error"] = "This appointment has not started yet.";
        return RedirectToAction("Details", "Profile", new { id = appointment.PatientId });
    }

    if (await _db.Set<ClinicalVisit>().AnyAsync(v => v.AppointmentId == appointment.AppointmentId))
    {
        TempData["Error"] = "A visit has already been recorded for this appointment.";
        return RedirectToAction("Details", "Profile", new { id = appointment.PatientId });
    }

    var model = new ClinicalVisitCreateViewModel
    {
        Treatments = [new TreatmentInputViewModel()],
        AppointmentId = appointment.AppointmentId,
        PatientId = appointment.PatientId,
        DoctorId = appointment.DoctorId,
        VisitDate = ClinicTime.ToLocal(appointment.StartAt)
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
            // A doctor must use their own linked Doctor record (never trust the form for this).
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

        var patientExists = model.PatientId.HasValue &&
            await _db.Patients.AnyAsync(p => p.PatientId == model.PatientId.Value);

        if (!patientExists)
        {
            ModelState.AddModelError(nameof(model.PatientId), "Please select a valid patient.");
        }

        var doctorExists = doctorId.HasValue &&
            await _db.Set<Doctor>().AnyAsync(d => d.DoctorId == doctorId.Value);

        if (!doctorExists)
        {
            ModelState.AddModelError(nameof(model.DoctorId), "Please select a valid doctor.");
        }

        // A clock time skipped by daylight saving does not exist.
        if (model.VisitDate.HasValue && !ClinicTime.Exists(model.VisitDate.Value))
        {
            ModelState.AddModelError(nameof(model.VisitDate), "This time does not exist (daylight saving change).");
        }

        if (!model.AppointmentId.HasValue)
        {
            ModelState.AddModelError(string.Empty, "A visit can only be recorded from an existing appointment.");
        }
        else if (patientExists && doctorExists)
        {
            var appointment = await _db.Set<Appointment>()
                .AsNoTracking()
                .SingleOrDefaultAsync(a =>
                    a.AppointmentId == model.AppointmentId.Value &&
                    a.PatientId == model.PatientId!.Value &&
                    a.DoctorId == doctorId!.Value);

            // string.Empty = shown in the form's summary. AppointmentId is a hidden field, so an
            // error attached to it would never be visible to the user.
            if (appointment is null)
            {
                ModelState.AddModelError(string.Empty,
                    "The selected appointment does not match this patient and doctor.");
            }
            else if (appointment.Status == AppointmentStatus.Cancelled)
            {
                ModelState.AddModelError(string.Empty, "A cancelled appointment cannot have a visit.");
            }
            else if (appointment.StartAt > DateTime.UtcNow)
            {
                ModelState.AddModelError(string.Empty, "This appointment has not started yet.");
            }
            else if (await _db.Set<ClinicalVisit>().AnyAsync(v => v.AppointmentId == model.AppointmentId.Value))
            {
                ModelState.AddModelError(string.Empty, "A visit has already been recorded for this appointment.");
            }
        }

        for (var i = 0; i < model.Treatments.Count; i++)
        {
            var treatment = model.Treatments[i];

            if (treatment.ToothNumber.HasValue && treatment.ToothNumber.Value <= 0)
            {
                ModelState.AddModelError($"Treatments[{i}].ToothNumber", "Tooth number must be greater than zero.");
            }

            if (treatment.Cost < 0)
            {
                ModelState.AddModelError($"Treatments[{i}].Cost", "Treatment cost cannot be negative.");
            }
        }

        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync(model);
            return View(model);
        }

        var visit = new ClinicalVisit
        {
            PatientId = model.PatientId!.Value,
            DoctorId = doctorId!.Value,
            AppointmentId = model.AppointmentId!.Value,
            VisitDate = ClinicTime.ToUtc(model.VisitDate!.Value),   // local time typed -> UTC for the database
            Stage = model.Stage,
            Outcome = model.Outcome?.Trim(),
            ClinicalNotes = model.ClinicalNotes?.Trim(),

            // Treatments are saved together with the visit in one transaction (SaveChanges below).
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
        if (User.IsInRole(RoleNames.Doctor) && visit.Doctor.UserId != User.GetUserId())
        {
            return Forbid();
        }

        return View(visit);
    }

    // Fill the dropdowns when showing or re-showing the form.
    private async Task PopulateOptionsAsync(ClinicalVisitCreateViewModel model)
    {
        model.PatientOptions = await _db.Patients
            .AsNoTracking()
            .Where(p => p.PatientId == model.PatientId)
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
                .Select(d => new { d.DoctorId, DoctorName = d.User.FullName })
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
                .Where(d => d.DoctorId == model.DoctorId)                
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
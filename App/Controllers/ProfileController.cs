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
public class ProfileController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IPatientAccess _patientAccess;

    public ProfileController(ApplicationDbContext db, IPatientAccess patientAccess)
    {
        _db = db;
        _patientAccess = patientAccess;
    }

    public async Task<IActionResult> Index()
    {
        if (User.IsInRole(RoleNames.Patient))
        {
            var patientId = await _patientAccess.GetOwnPatientIdAsync(User);
            return patientId.HasValue
                ? RedirectToAction(nameof(Details), new { id = patientId.Value })
                : View("NoRecord");
        }

        if (User.IsInRole(RoleNames.Admin) ||
            User.IsInRole(RoleNames.Receptionist) ||
            User.IsInRole(RoleNames.Doctor))
        {
            return RedirectToAction("Index", "Patients");
        }

        return Forbid();
    }

    public async Task<IActionResult> Details(int id)
    {
        // Member 2's ownership helper: a patient can open only their own profile.
        if (!await _patientAccess.CanAccessPatientAsync(User, id))
        {
            return Forbid();
        }

        var profile = await _db.Patients
            .AsNoTracking()
            .Where(patient => patient.PatientId == id)
            .Select(patient => new PatientProfileViewModel
            {
                PatientId = patient.PatientId,
                FullName = string.IsNullOrEmpty(patient.MiddleName)
                    ? patient.FirstName + " " + patient.LastName
                    : patient.FirstName + " " + patient.MiddleName + " " + patient.LastName,
                DateOfBirth = patient.DateOfBirth,
                Gender = patient.Gender,
                PhoneNumbers = patient.PhoneNumbers,
                Email = patient.Email,
                Address = patient.Address,
                PhotoPath = patient.PhotoPath,
                CreatedAt = patient.CreatedAt
            })
            .SingleOrDefaultAsync();

        if (profile is null)
        {
            return NotFound();
        }

        var isPatient = User.IsInRole(RoleNames.Patient);

        // Role-aware buttons.
        profile.CanEdit = User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.Receptionist);
        profile.CanRecordVisit = User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.Doctor);
        profile.CanSeeClinicalNotes = !isPatient;

        // A doctor sees costs only on their own visits; other roles see all costs.
        var isDoctor = User.IsInRole(RoleNames.Doctor);
        var currentUserId = User.GetUserId();

        // Visits with their treatments, newest first.
        profile.Visits = await _db.Set<ClinicalVisit>()
            .AsNoTracking()
            .Where(v => v.PatientId == id)
            .OrderByDescending(v => v.VisitDate)
            .Select(v => new ProfileVisitItem
            {
                VisitId = v.VisitId,
                VisitDate = v.VisitDate,
                Stage = v.Stage,
                DoctorName = v.Doctor.User.FullName,
                CanSeeCost = !isDoctor || v.Doctor.UserId == currentUserId,
                Outcome = v.Outcome,
                ClinicalNotes = v.ClinicalNotes,
                Treatments = v.Treatments
                    .OrderBy(t => t.TreatmentId)
                    .Select(t => new ProfileTreatmentItem
                    {
                        Procedure = t.Procedure,
                        ToothNumber = t.ToothNumber,
                        Notes = t.Notes,
                        Cost = t.Cost
                    })
                    .ToList()
            })
            .ToListAsync();

        // Appointments (Member 3's table), read-only here.
        var appointmentQuery = _db.Set<Appointment>()
            .AsNoTracking()
            .Where(a => a.PatientId == id);

        // A doctor sees only their own appointments with this patient.
        if (isDoctor)
        {
            appointmentQuery = appointmentQuery.Where(a => a.Doctor.UserId == currentUserId);
        }

        var appointments = await appointmentQuery
            .OrderBy(a => a.StartAt)
            .Select(a => new ProfileAppointmentItem
            {
                AppointmentId = a.AppointmentId,
                StartAt = a.StartAt,
                EndAt = a.EndAt,
                Status = a.Status,
                DoctorName = a.Doctor.User.FullName,
                Reason = a.Reason,
                HasVisit = _db.Set<ClinicalVisit>().Any(v => v.AppointmentId == a.AppointmentId)
            })
            .ToListAsync();

        // Upcoming = still active (Booked/Rescheduled) and not started yet. Everything else is "past".
        var nowUtc = DateTime.UtcNow;

        profile.UpcomingAppointments = appointments
            .Where(a => a.StartAt >= nowUtc && AppointmentService.IsActive(a.Status))
            .OrderBy(a => a.StartAt)
            .ToList();

        profile.PastAppointments = appointments
            .Where(a => !(a.StartAt >= nowUtc && AppointmentService.IsActive(a.Status)))
            .OrderByDescending(a => a.StartAt)
            .ToList();

        return View(profile);
    }
}
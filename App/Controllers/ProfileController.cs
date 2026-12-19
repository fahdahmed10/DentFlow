using App.Data;
using App.Models;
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
        if (!await _patientAccess.CanAccessPatientAsync(User, id))
        {
            return Forbid();
        }

        var patient = await _db.Patients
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

        return patient is null ? NotFound() : View(patient);
    }
}

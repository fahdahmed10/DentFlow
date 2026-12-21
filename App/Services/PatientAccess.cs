using System.Security.Claims;
using App.Data;
using App.Models;
using App.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace App.Services;

public static class PatientQueries
{
    public static IQueryable<Patient> ServedByDoctor(this IQueryable<Patient> patients, string userId) =>
        patients.Where(p =>
            p.Appointments.Any(a => a.Doctor.UserId == userId && a.Status != AppointmentStatus.Cancelled) ||
            p.ClinicalVisits.Any(v => v.Doctor.UserId == userId));
}
public interface IPatientAccess
{
    Task<int?> GetOwnPatientIdAsync(ClaimsPrincipal user);
    Task<bool> CanAccessPatientAsync(ClaimsPrincipal user, int patientId);
}

public class PatientAccess : IPatientAccess
{
    private readonly ApplicationDbContext _db;

    public PatientAccess(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<int?> GetOwnPatientIdAsync(ClaimsPrincipal user)
    {
        var userId = user.GetUserId();
        return _db.Patients
            .AsNoTracking()
            .Where(patient => patient.UserId == userId)
            .Select(patient => (int?)patient.PatientId)
            .SingleOrDefaultAsync();
    }

    public async Task<bool> CanAccessPatientAsync(ClaimsPrincipal user, int patientId)
    {
        if (user.IsInRole(RoleNames.Admin) || user.IsInRole(RoleNames.Receptionist))
        {
            return true;
        }

        if (user.IsInRole(RoleNames.Doctor))
        {
            return await _db.Patients
                .ServedByDoctor(user.GetUserId())
                .AnyAsync(p => p.PatientId == patientId);
        }

        if (!user.IsInRole(RoleNames.Patient))
        {
            return false;
        }

        // Appointments and documents will call this with appointment.PatientId / document.PatientId.
        return await GetOwnPatientIdAsync(user) == patientId;
    }
}

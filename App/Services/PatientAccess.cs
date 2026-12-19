using System.Security.Claims;
using App.Data;
using App.Models;
using Microsoft.EntityFrameworkCore;

namespace App.Services;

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
        if (user.IsInRole(RoleNames.Admin) ||
            user.IsInRole(RoleNames.Receptionist) ||
            user.IsInRole(RoleNames.Doctor))
        {
            return true;
        }

        if (!user.IsInRole(RoleNames.Patient))
        {
            return false;
        }

        // Appointments and documents will call this with appointment.PatientId / document.PatientId.
        return await GetOwnPatientIdAsync(user) == patientId;
    }
}

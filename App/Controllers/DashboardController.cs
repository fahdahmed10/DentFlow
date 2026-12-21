using System.Globalization;
using App.Data;
using App.Models;
using App.Models.Entities;
using App.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace App.Controllers;

// Every statistic is a GROUP BY that PostgreSQL computes; only the totals per group come back.
[Authorize(Roles = RoleNames.Admin)]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;

    public DashboardController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var statuses = await _db.Set<Appointment>()
            .GroupBy(a => a.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        // Last 12 months, including this one. Months are taken from the stored UTC time.
        var now = DateTime.UtcNow;
        var from = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-11);
        var months = await _db.Set<ClinicalVisit>()
            .Where(v => v.VisitDate >= from)
            .GroupBy(v => new { v.VisitDate.Year, v.VisitDate.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
            .ToListAsync();

        var doctors = await _db.Set<Appointment>()
            .Where(a => a.Status != AppointmentStatus.Cancelled)
            .GroupBy(a => new { a.DoctorId, a.Doctor.User.FullName })
            .Select(g => new { g.Key.FullName, Count = g.Select(a => a.PatientId).Distinct().Count() })
            .ToListAsync();

        var treatments = await _db.Set<Treatment>()
            .GroupBy(t => t.Procedure)
            .Select(g => new { Procedure = g.Key, Count = g.Count(), Total = g.Sum(t => t.Cost) })
            .OrderByDescending(x => x.Count)
            .Take(10)
            .ToListAsync();

        return View(new DashboardViewModel
        {
            Patients = await _db.Patients.CountAsync(),
            Doctors = await _db.Set<Doctor>().CountAsync(d => d.User.IsActive),
            NewInquiries = await _db.Set<ContactInquiry>().CountAsync(i => i.Status == "New"),
            // Show every status and month, including those with zero.
            AppointmentsByStatus = AppointmentStatus.All
                .Select(s => new StatRow(s, statuses.FirstOrDefault(x => x.Status == s)?.Count ?? 0))
                .ToList(),
            VisitsByMonth = Enumerable.Range(0, 12).Select(i => from.AddMonths(i))
                .Select(m => new StatRow(
                    m.ToString("MMM yyyy", CultureInfo.InvariantCulture),
                    months.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month)?.Count ?? 0))
                .ToList(),
            PatientsPerDoctor = doctors.OrderByDescending(d => d.Count)
                .Select(d => new StatRow(d.FullName, d.Count)).ToList(),
            Treatments = treatments.Select(t => new StatRow(t.Procedure, t.Count, t.Total)).ToList()
        });
    }
}

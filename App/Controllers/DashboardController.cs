using System.Globalization;
using App.Data;
using App.Models;
using App.Models.Entities;
using App.Models.ViewModels;
using App.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace App.Controllers;

// Every statistic is a GROUP BY / COUNT that PostgreSQL computes; only the totals come back.
[Authorize(Roles = RoleNames.Admin)]
public class DashboardController : Controller
{
    private static readonly string[] InquiryStatuses = ["New", "InReview", "Resolved"];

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
        var thisMonth = from.AddMonths(11);

        var months = await _db.Set<ClinicalVisit>()
            .Where(v => v.VisitDate >= from)
            .GroupBy(v => new { v.VisitDate.Year, v.VisitDate.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
            .ToListAsync();

        var revenue = await _db.Set<Treatment>()
            .Where(t => t.Visit.VisitDate >= from)
            .GroupBy(t => new { t.Visit.VisitDate.Year, t.Visit.VisitDate.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count(), Total = g.Sum(t => t.Cost) })
            .ToListAsync();

        var doctors = await _db.Set<Appointment>()
            .Where(a => a.Status != AppointmentStatus.Cancelled)
            .GroupBy(a => new { a.DoctorId, a.Doctor.User.FullName })
            .Select(g => new { g.Key.FullName, Count = g.Select(a => a.PatientId).Distinct().Count() })
            .ToListAsync();

        // Completed / cancelled / still-to-come appointments for every doctor (a doctor with none shows zeros).
        var perDoctor = await _db.Set<Doctor>()
            .Where(d => d.User.IsActive || d.Appointments.Any())
            .Select(d => new
            {
                d.User.FullName,
                d.User.IsActive,
                Upcoming = d.Appointments.Count(a => a.Status == AppointmentStatus.Booked || a.Status == AppointmentStatus.Rescheduled),
                Completed = d.Appointments.Count(a => a.Status == AppointmentStatus.Completed),
                Cancelled = d.Appointments.Count(a => a.Status == AppointmentStatus.Cancelled)
            })
            .ToListAsync();

        var treatments = await _db.Set<Treatment>()
            .GroupBy(t => t.Procedure)
            .Select(g => new { Procedure = g.Key, Count = g.Count(), Total = g.Sum(t => t.Cost) })
            .OrderByDescending(x => x.Count)
            .Take(10)
            .ToListAsync();

        var inquiries = await _db.Set<ContactInquiry>()
            .GroupBy(i => i.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        // Headline numbers. "Today" and "this month" follow the clinic's clock, then are converted to UTC for the query.
        var todayStart = LocalMidnightToUtc(ClinicTime.Now.Date);
        var tomorrowStart = LocalMidnightToUtc(ClinicTime.Now.Date.AddDays(1));
        var monthStart = LocalMidnightToUtc(new DateTime(ClinicTime.Now.Year, ClinicTime.Now.Month, 1));
        var active = new[] { AppointmentStatus.Booked, AppointmentStatus.Rescheduled };

        var todayCount = await _db.Set<Appointment>()
            .CountAsync(a => a.StartAt >= todayStart && a.StartAt < tomorrowStart && a.Status != AppointmentStatus.Cancelled);
        var next7Days = await _db.Set<Appointment>()
            .CountAsync(a => active.Contains(a.Status) && a.StartAt >= now && a.StartAt < now.AddDays(7));
        // Still Booked/Rescheduled although the time has passed: someone has to mark them Completed or Cancelled.
        var overdue = await _db.Set<Appointment>()
            .CountAsync(a => active.Contains(a.Status) && a.EndAt < now);
        var syncFailed = await _db.Set<Appointment>()
            .CountAsync(a => a.CalendarSyncStatus == CalendarSyncStatus.Failed);
        var pendingStaff = await _db.Users.CountAsync(u => u.IsPending);
        var newInquiries = inquiries.FirstOrDefault(i => i.Status == "New")?.Count ?? 0;
        var newPatients = await _db.Patients
            .CountAsync(p => p.CreatedAt >= DateOnly.FromDateTime(thisMonth));
        var revenueThisMonth = await _db.Set<Treatment>()
            .Where(t => t.Visit.VisitDate >= monthStart)
            .SumAsync(t => (decimal?)t.Cost) ?? 0m;

        var total = statuses.Sum(s => s.Count);
        var cancelled = statuses.FirstOrDefault(s => s.Status == AppointmentStatus.Cancelled)?.Count ?? 0;
        var cancelRate = total == 0 ? 0 : (int)Math.Round(cancelled * 100.0 / total);

        return View(new DashboardViewModel
        {
            Cards =
            [
                new("Patients", (await _db.Patients.CountAsync()).ToString(), $"{newPatients} new this month"),
                new("Active doctors", (await _db.Set<Doctor>().CountAsync(d => d.User.IsActive)).ToString()),
                new("Appointments today", todayCount.ToString(), "not cancelled"),
                new("Next 7 days", next7Days.ToString(), "booked or rescheduled"),
                new("Cancellation rate", $"{cancelRate}%", $"{cancelled} of {total} appointments", cancelRate >= 20 ? "warning" : ""),
                new("Revenue this month", revenueThisMonth.ToString("N2"), "sum of treatment costs"),
                new("Overdue appointments", overdue.ToString(), "past, not completed or cancelled", overdue > 0 ? "warning" : ""),
                new("Calendar sync failed", syncFailed.ToString(), "appointments to retry", syncFailed > 0 ? "danger" : ""),
                new("New inquiries", newInquiries.ToString(), "waiting for a reply", newInquiries > 0 ? "warning" : ""),
                new("Pending staff requests", pendingStaff.ToString(), "waiting for approval", pendingStaff > 0 ? "warning" : "")
            ],
            AppointmentsPerDoctor = perDoctor
                .Select(d => new DoctorAppointmentRow(d.FullName, d.IsActive, d.Upcoming, d.Completed, d.Cancelled))
                .OrderByDescending(d => d.Completed).ThenBy(d => d.Doctor).ToList(),
            // Show every status and month, including those with zero.
            AppointmentsByStatus = AppointmentStatus.All
                .Select(s => new StatRow(s, statuses.FirstOrDefault(x => x.Status == s)?.Count ?? 0))
                .ToList(),
            VisitsByMonth = Enumerable.Range(0, 12).Select(i => from.AddMonths(i))
                .Select(m => new StatRow(
                    m.ToString("MMM yyyy", CultureInfo.InvariantCulture),
                    months.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month)?.Count ?? 0))
                .ToList(),
            RevenueByMonth = Enumerable.Range(0, 12).Select(i => from.AddMonths(i))
                .Select(m =>
                {
                    var row = revenue.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month);
                    return new StatRow(m.ToString("MMM yyyy", CultureInfo.InvariantCulture), row?.Count ?? 0, row?.Total ?? 0m);
                })
                .ToList(),
            PatientsPerDoctor = doctors.OrderByDescending(d => d.Count)
                .Select(d => new StatRow(d.FullName, d.Count)).ToList(),
            Treatments = treatments.Select(t => new StatRow(t.Procedure, t.Count, t.Total)).ToList(),
            InquiriesByStatus = InquiryStatuses
                .Select(s => new StatRow(s == "InReview" ? "In review" : s, inquiries.FirstOrDefault(x => x.Status == s)?.Count ?? 0))
                .ToList()
        });
    }

    // Midnight of a clinic-local date as UTC. A midnight skipped by daylight saving becomes 01:00.
    private static DateTime LocalMidnightToUtc(DateTime localMidnight) =>
        ClinicTime.ToUtc(ClinicTime.Exists(localMidnight) ? localMidnight : localMidnight.AddHours(1));
}

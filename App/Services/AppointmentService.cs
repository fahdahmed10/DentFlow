using App.Data;
using App.Models;
using App.Models.Entities;
using App.Services.Calendar;
using Microsoft.EntityFrameworkCore;

namespace App.Services;

// Appointment business rules that need the database, and the Google Calendar sync.
// The controller handles the screens; the rules live here so every screen applies them the same way.
public class AppointmentService
{
    private readonly ApplicationDbContext _db;
    private readonly ICalendarService _calendar;
    private readonly ILogger<AppointmentService> _logger;

    public AppointmentService(ApplicationDbContext db, ICalendarService calendar, ILogger<AppointmentService> logger)
    {
        _db = db;
        _calendar = calendar;
        _logger = logger;
    }

    public bool CalendarEnabled => _calendar.IsEnabled;

    // ---------- Status rules ----------

    // Booked/Rescheduled hold the doctor's time slot; Completed and Cancelled are final.
    public static bool IsActive(string status) =>
        status is AppointmentStatus.Booked or AppointmentStatus.Rescheduled;

    // Allowed status changes. Anything not listed (e.g. Cancelled -> Booked, Completed -> Cancelled) is refused.
    public static bool CanChangeStatus(string from, string to) => (from, to) switch
    {
        (AppointmentStatus.Booked or AppointmentStatus.Rescheduled, AppointmentStatus.Rescheduled) => true,
        (AppointmentStatus.Booked or AppointmentStatus.Rescheduled, AppointmentStatus.Completed) => true,
        (AppointmentStatus.Booked or AppointmentStatus.Rescheduled, AppointmentStatus.Cancelled) => true,
        _ => false
    };

    // ---------- Double-booking rule ----------

    // Returns the doctor's first active appointment that overlaps [startUtc, endUtc), or null when the slot is free.
    // Two ranges overlap when each starts before the other ends; 10:00-10:30 and 10:30-11:00 do not overlap.
    // Cancelled appointments free their slot. ignoreAppointmentId skips the appointment being rescheduled.
    // The (DoctorId, StartAt, EndAt) index keeps this query fast.
    public Task<Appointment?> FindOverlapAsync(int doctorId, DateTime startUtc, DateTime endUtc, int? ignoreAppointmentId = null)
    {
        return _db.Set<Appointment>()
            .AsNoTracking()
            .Where(a => a.DoctorId == doctorId
                        && a.Status != AppointmentStatus.Cancelled
                        && a.AppointmentId != ignoreAppointmentId
                        && a.StartAt < endUtc
                        && startUtc < a.EndAt)
            .OrderBy(a => a.StartAt)
            .FirstOrDefaultAsync();
    }
    
    public Task<Appointment?> FindPatientOverlapAsync(int patientId, DateTime startUtc, DateTime endUtc, int? ignoreAppointmentId = null)
    {
        return _db.Set<Appointment>()
            .AsNoTracking()
            .Where(a => a.PatientId == patientId
                        && a.Status != AppointmentStatus.Cancelled
                        && a.AppointmentId != ignoreAppointmentId
                        && a.StartAt < endUtc
                        && startUtc < a.EndAt)
            .OrderBy(a => a.StartAt)
            .FirstOrDefaultAsync();
    }

    // ---------- Google Calendar sync ----------

    // Brings the doctor's calendar in line with the saved appointment: create, update or delete its event.
    // Called after the database save, so the appointment is never lost because Google failed.
    // Returns null on success (or when sync is off), otherwise a warning to show to the user;
    // the appointment is then marked Failed and can be retried from the list.
    public async Task<string?> SyncCalendarAsync(int appointmentId, CancellationToken cancellationToken = default)
    {
        if (!_calendar.IsEnabled)
        {
            return null; // stays NotSynced; nothing to retry until sync is configured
        }

        var appointment = await _db.Set<Appointment>()
            .Include(a => a.Patient)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .SingleOrDefaultAsync(a => a.AppointmentId == appointmentId, cancellationToken);

        if (appointment is null)
        {
            return null;
        }

        try
        {
            if (appointment.Status == AppointmentStatus.Cancelled)
            {
                if (appointment.ExternalCalendarEventId is null)
                {
                    return null; // never reached the calendar, so there is nothing to remove
                }

                await _calendar.DeleteEventAsync(
                    appointment.Doctor.ExternalCalendarId, appointment.ExternalCalendarEventId, cancellationToken);
            }
            else
            {
                var details = ToEventDetails(appointment);
                appointment.ExternalCalendarEventId = appointment.ExternalCalendarEventId is null
                    ? await _calendar.CreateEventAsync(details, cancellationToken)
                    : await _calendar.UpdateEventAsync(appointment.ExternalCalendarEventId, details, cancellationToken);
            }

            appointment.CalendarSyncStatus = CalendarSyncStatus.Synced;
            appointment.CalendarSyncError = null;
            await _db.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (CalendarSyncException ex)
        {
            _logger.LogWarning(ex, "Calendar sync failed for appointment {AppointmentId}", appointmentId);

            appointment.CalendarSyncStatus = CalendarSyncStatus.Failed;
            appointment.CalendarSyncError = ex.Message.Length <= 500 ? ex.Message : ex.Message[..500];
            await _db.SaveChangesAsync(cancellationToken);

            return $"The appointment was saved, but the doctor's Google Calendar was not updated. {ex.Message} " +
                   "Staff can retry from the appointments list.";
        }
    }

    // Call after a doctor's calendar was changed and saved: moves the doctor's events from the old calendar
    // to the new one (null = the default clinic calendar). Finished appointments stay in the old calendar as
    // history; Failed ones are included because a later retry would look for them in the new calendar.
    // Returns null on success, otherwise a warning to show to the user.
    public async Task<string?> MoveDoctorEventsAsync(int doctorId, string? oldCalendarId)
    {
        if (!_calendar.IsEnabled)
        {
            return null;
        }

        var appointments = await _db.Set<Appointment>()
            .Include(a => a.Patient)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Where(a => a.DoctorId == doctorId
                        && (a.Status == AppointmentStatus.Booked
                            || a.Status == AppointmentStatus.Rescheduled
                            || (a.CalendarSyncStatus == CalendarSyncStatus.Failed && a.ExternalCalendarEventId != null)))
            .OrderBy(a => a.StartAt)
            .ToListAsync();

        var notRemoved = 0;
        var notAdded = 0;

        foreach (var appointment in appointments)
        {
            var removed = true;
            if (appointment.ExternalCalendarEventId is not null)
            {
                try
                {
                    await _calendar.DeleteEventAsync(oldCalendarId, appointment.ExternalCalendarEventId);
                }
                catch (CalendarSyncException ex)
                {
                    _logger.LogWarning(ex, "Old calendar event of appointment {AppointmentId} was not removed", appointment.AppointmentId);
                    removed = false;
                    notRemoved++;
                }
            }

            if (appointment.Status == AppointmentStatus.Cancelled)
            {
                // Only its removal was outstanding; a cancelled appointment gets no event in the new calendar.
                if (removed)
                {
                    appointment.CalendarSyncStatus = CalendarSyncStatus.Synced;
                    appointment.CalendarSyncError = null;
                }
            }
            else
            {
                // The old id means nothing in the new calendar. Save per appointment, so an interruption
                // halfway never leaves an id that points to the wrong calendar.
                appointment.ExternalCalendarEventId = null;
                if (await SyncCalendarAsync(appointment.AppointmentId) is not null)
                {
                    notAdded++;
                }
            }

            await _db.SaveChangesAsync();
        }

        var problems = new List<string>();
        if (notAdded > 0)
        {
            problems.Add($"{notAdded} appointment(s) could not be added to the new calendar; retry them from the appointments list.");
        }
        if (notRemoved > 0)
        {
            problems.Add($"{notRemoved} event(s) could not be removed from the old calendar; delete them there by hand.");
        }

        return problems.Count == 0 ? null : string.Join(" ", problems);
    }

    // Whether this appointment's calendar copy is out of date and worth retrying.
    public static bool NeedsCalendarSync(string calendarSyncStatus, string status) =>
        calendarSyncStatus == CalendarSyncStatus.Failed
        || (calendarSyncStatus == CalendarSyncStatus.NotSynced && IsActive(status));

    private static CalendarEventDetails ToEventDetails(Appointment appointment)
    {
        var patientName = FullName(appointment.Patient);
        var lines = new List<string> { $"Doctor: Dr. {appointment.Doctor.User.FullName}" };
        if (!string.IsNullOrWhiteSpace(appointment.Reason))
        {
            lines.Add($"Reason: {appointment.Reason}");
        }
        if (appointment.Status == AppointmentStatus.Completed)
        {
            lines.Add("Status: Completed");
        }
        lines.Add($"DentFlow appointment #{appointment.AppointmentId}");

        return new CalendarEventDetails(
            appointment.Doctor.ExternalCalendarId,
            $"{patientName} - dental appointment",
            string.Join("\n", lines),
            DateTime.SpecifyKind(appointment.StartAt, DateTimeKind.Utc),
            DateTime.SpecifyKind(appointment.EndAt, DateTimeKind.Utc));
    }

    public static string FullName(Patient patient) =>
        string.IsNullOrEmpty(patient.MiddleName)
            ? $"{patient.FirstName} {patient.LastName}"
            : $"{patient.FirstName} {patient.MiddleName} {patient.LastName}";
}

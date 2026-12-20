namespace App.Models.Entities;

public class Appointment
{
    public int AppointmentId { get; set; }

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }

    public string Status { get; set; } = string.Empty; // Booked, Rescheduled, Completed, Cancelled
    public string? Reason { get; set; }
    public string? Notes { get; set; }
    public string? ExternalCalendarEventId { get; set; }

    // Google Calendar copy of this appointment: NotSynced, Synced or Failed (see App.Models.CalendarSyncStatus).
    public string CalendarSyncStatus { get; set; } = App.Models.CalendarSyncStatus.NotSynced;
    // Why the last sync failed, shown to staff next to the Retry button. Null when not failed.
    public string? CalendarSyncError { get; set; }
}

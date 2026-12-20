namespace App.Models;

// Allowed values of Appointments.Status (also enforced by a CHECK constraint).
// Booked/Rescheduled are "active": they hold the doctor's time slot. Completed and Cancelled are final.
public static class AppointmentStatus
{
    public const string Booked = "Booked";
    public const string Rescheduled = "Rescheduled";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";

    public static readonly IReadOnlyList<string> All = [Booked, Rescheduled, Completed, Cancelled];
}

// Allowed values of Appointments.CalendarSyncStatus: whether the Google Calendar copy matches the database.
public static class CalendarSyncStatus
{
    public const string NotSynced = "NotSynced"; // never sent (e.g. sync switched off)
    public const string Synced = "Synced";       // calendar matches the appointment
    public const string Failed = "Failed";       // last attempt failed; see CalendarSyncError, can be retried

    public static readonly IReadOnlyList<string> All = [NotSynced, Synced, Failed];
}

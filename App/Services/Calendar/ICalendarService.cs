namespace App.Services.Calendar;

// One-way sync: the app's database is the source of truth, the doctor's Google calendar is a copy of it.
// Controllers save the appointment first, then call this service; a CalendarSyncException means the
// appointment is saved but the calendar is out of date (shown as "not synced", with a retry).
public interface ICalendarService
{
    // False when no Google settings are configured: the app works, but nothing is sent to Google.
    bool IsEnabled { get; }

    // The Google account doctors must share their calendar with; null when sync is switched off.
    string? ServiceAccountEmail { get; }

    // Checks that events can be written to this calendar. Throws CalendarSyncException when they cannot.
    // Changes nothing in Google.
    Task CheckAccessAsync(string calendarId, CancellationToken cancellationToken = default);

    // Returns the new event's id (store it in Appointment.ExternalCalendarEventId),
    // or null when sync is switched off.
    Task<string?> CreateEventAsync(CalendarEventDetails details, CancellationToken cancellationToken = default);

    // Moves/renames the event. If it no longer exists in Google (deleted by hand), it is created again,
    // so always store the returned id. Returns null when sync is switched off.
    Task<string?> UpdateEventAsync(string eventId, CalendarEventDetails details, CancellationToken cancellationToken = default);

    // Removes the event. An event that is already gone counts as success, so retries are safe.
    Task DeleteEventAsync(string? calendarId, string eventId, CancellationToken cancellationToken = default);
}

// What the calendar needs to know about one appointment.
// CalendarId: the doctor's own calendar (Doctor.ExternalCalendarId); null uses GOOGLE_CALENDAR_ID.
public sealed record CalendarEventDetails(
    string? CalendarId,
    string Summary,
    string? Description,
    DateTime StartUtc,
    DateTime EndUtc);

// Thrown when Google could not be reached or refused the request. Message is safe to show to staff.
public sealed class CalendarSyncException : Exception
{
    public CalendarSyncException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

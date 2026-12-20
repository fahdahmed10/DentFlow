namespace App.Services.Calendar;

// Used when GOOGLE_CREDENTIALS_PATH / GOOGLE_CALENDAR_ID are empty, so teammates can run the app
// without the Google key. Booking works normally; nothing is sent to Google.
public sealed class DisabledCalendarService : ICalendarService
{
    public bool IsEnabled => false;

    public Task<string?> CreateEventAsync(CalendarEventDetails details, CancellationToken cancellationToken = default) =>
        Task.FromResult<string?>(null);

    public Task<string?> UpdateEventAsync(string eventId, CalendarEventDetails details, CancellationToken cancellationToken = default) =>
        Task.FromResult<string?>(null);

    public Task DeleteEventAsync(string? calendarId, string eventId, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}

using System.Net;
using Google;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using Google.Apis.Services;

namespace App.Services.Calendar;

// Talks to Google Calendar with a service account (see docs/google-calendar-setup.md).
// Registered as a singleton: the Google client and its access token are reused across requests.
public sealed class GoogleCalendarService : ICalendarService, IDisposable
{
    private readonly CalendarService _calendar;
    private readonly string _defaultCalendarId;
    private readonly ILogger<GoogleCalendarService> _logger;

    public GoogleCalendarService(string credentialsPath, string defaultCalendarId, ILogger<GoogleCalendarService> logger)
    {
        _defaultCalendarId = defaultCalendarId;
        _logger = logger;

        // Loading the key as a ServiceAccountCredential refuses any other kind of credential file.
        var serviceAccount = CredentialFactory.FromFile<ServiceAccountCredential>(credentialsPath);
        ServiceAccountEmail = serviceAccount.Id;

        var credential = serviceAccount
            .ToGoogleCredential()
            .CreateScoped(CalendarService.Scope.CalendarEvents);

        _calendar = new CalendarService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "DentFlow"
        });

        // Staff are waiting on the page, so fail fast instead of the 100-second default.
        _calendar.HttpClient.Timeout = TimeSpan.FromSeconds(15);
    }

    public bool IsEnabled => true;

    public string? ServiceAccountEmail { get; }

    public async Task CheckAccessAsync(string calendarId, CancellationToken cancellationToken = default)
    {
        // Listing events also reports our permission on the calendar, so no test event is needed.
        var request = _calendar.Events.List(calendarId);
        request.MaxResults = 1;
        request.Fields = "accessRole";
        var result = await RunAsync("open the calendar", () =>
            request.ExecuteAsync(cancellationToken), cancellationToken);

        if (result.AccessRole is "none" or "freeBusyReader" or "reader")
        {
            throw new CalendarSyncException(
                "The calendar is shared with the service account as view-only; it needs a \"Make changes\" permission.");
        }
    }

    public async Task<string?> CreateEventAsync(CalendarEventDetails details, CancellationToken cancellationToken = default)
    {
        var calendarId = CalendarIdFor(details.CalendarId);
        var created = await RunAsync("create the calendar event", () =>
            _calendar.Events.Insert(ToEvent(details), calendarId).ExecuteAsync(cancellationToken), cancellationToken);

        _logger.LogInformation("Created calendar event {EventId}", created.Id);
        return created.Id;
    }

    public async Task<string?> UpdateEventAsync(string eventId, CalendarEventDetails details, CancellationToken cancellationToken = default)
    {
        var calendarId = CalendarIdFor(details.CalendarId);
        try
        {
            // Patch sends only the fields we set, so anything else on the event is left alone.
            await _calendar.Events.Patch(ToEvent(details), calendarId, eventId).ExecuteAsync(cancellationToken);
            _logger.LogInformation("Updated calendar event {EventId}", eventId);
            return eventId;
        }
        catch (GoogleApiException ex) when (IsGone(ex))
        {
            // Someone deleted the event in Google Calendar; put it back so the calendar matches the database.
            _logger.LogWarning("Calendar event {EventId} no longer exists; creating it again", eventId);
            return await CreateEventAsync(details, cancellationToken);
        }
        catch (Exception ex) when (IsSyncFailure(ex, cancellationToken))
        {
            throw ToSyncException("update the calendar event", ex);
        }
    }

    public async Task DeleteEventAsync(string? calendarId, string eventId, CancellationToken cancellationToken = default)
    {
        try
        {
            await _calendar.Events.Delete(CalendarIdFor(calendarId), eventId).ExecuteAsync(cancellationToken);
            _logger.LogInformation("Deleted calendar event {EventId}", eventId);
        }
        catch (GoogleApiException ex) when (IsGone(ex))
        {
            // Already gone: that is the result we wanted.
            _logger.LogInformation("Calendar event {EventId} was already deleted", eventId);
        }
        catch (Exception ex) when (IsSyncFailure(ex, cancellationToken))
        {
            throw ToSyncException("delete the calendar event", ex);
        }
    }

    public void Dispose() => _calendar.Dispose();

    private string CalendarIdFor(string? doctorCalendarId) =>
        string.IsNullOrWhiteSpace(doctorCalendarId) ? _defaultCalendarId : doctorCalendarId;

    private static Event ToEvent(CalendarEventDetails details) => new()
    {
        // Google keeps a deleted event for a while with status "cancelled" and still accepts a patch to it;
        // setting "confirmed" makes such a patch bring the event back instead of updating an invisible one.
        Status = "confirmed",
        Summary = details.Summary,
        Description = details.Description,
        Start = new EventDateTime { DateTimeDateTimeOffset = ToUtc(details.StartUtc, nameof(details.StartUtc)) },
        End = new EventDateTime { DateTimeDateTimeOffset = ToUtc(details.EndUtc, nameof(details.EndUtc)) }
    };

    // Appointments are stored in UTC (Npgsql requires it for "timestamp with time zone").
    // An Unspecified time would be ambiguous, so it is a programming error rather than a guess.
    private static DateTimeOffset ToUtc(DateTime value, string name) => value.Kind switch
    {
        DateTimeKind.Utc => new DateTimeOffset(value),
        DateTimeKind.Local => new DateTimeOffset(value.ToUniversalTime()),
        _ => throw new ArgumentException($"{name} must be a UTC DateTime, not DateTimeKind.Unspecified.", name)
    };

    private async Task<T> RunAsync<T>(string action, Func<Task<T>> call, CancellationToken cancellationToken)
    {
        try
        {
            return await call();
        }
        catch (Exception ex) when (IsSyncFailure(ex, cancellationToken))
        {
            throw ToSyncException(action, ex);
        }
    }

    private static bool IsGone(GoogleApiException ex) =>
        ex.HttpStatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone;

    // Errors that mean "Google did not do it". A cancelled page request is not one of them.
    private static bool IsSyncFailure(Exception ex, CancellationToken cancellationToken) =>
        ex is GoogleApiException or TokenResponseException or HttpRequestException
        || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested); // timeout

    private CalendarSyncException ToSyncException(string action, Exception ex)
    {
        _logger.LogError(ex, "Could not {Action}", action);

        var reason = ex switch
        {
            GoogleApiException { HttpStatusCode: HttpStatusCode.NotFound } =>
                "the calendar was not found or is not shared with the service account",
            GoogleApiException { HttpStatusCode: HttpStatusCode.Forbidden } =>
                "the service account may not change this calendar",
            GoogleApiException { HttpStatusCode: HttpStatusCode.TooManyRequests } =>
                "Google is limiting requests, try again shortly",
            TokenResponseException =>
                "Google rejected the service account key",
            TaskCanceledException or HttpRequestException =>
                "Google Calendar could not be reached",
            _ => "Google Calendar returned an error"
        };

        return new CalendarSyncException($"Could not {action}: {reason}.", ex);
    }
}

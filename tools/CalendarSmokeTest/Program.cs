// Standalone check that our Google Calendar setup works, before any of it goes into the web app.
// It creates one event, moves it, then deletes it, pausing between steps so you can watch the calendar.
// Run from this folder:  dotnet run            (add --no-pause to run straight through)

using System.Net;
using DotNetEnv;
using Google;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using Google.Apis.Services;

// Uses the web app's App/.env, so the Google settings live in one place. Run from this folder.
var appEnvPath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "App", ".env"));
if (!File.Exists(appEnvPath))
{
    Console.Error.WriteLine($"Not found: {appEnvPath}. Run this from tools/CalendarSmokeTest, and create App/.env from App/.env.example.");
    return 1;
}
Env.Load(appEnvPath);

var credentialsPath = Environment.GetEnvironmentVariable("GOOGLE_CREDENTIALS_PATH");
var calendarId = Environment.GetEnvironmentVariable("GOOGLE_CALENDAR_ID");
var pause = !args.Contains("--no-pause");

if (string.IsNullOrWhiteSpace(credentialsPath) || string.IsNullOrWhiteSpace(calendarId))
{
    Console.Error.WriteLine("Set GOOGLE_CREDENTIALS_PATH and GOOGLE_CALENDAR_ID in App/.env (see App/.env.example).");
    return 1;
}

if (!File.Exists(credentialsPath))
{
    Console.Error.WriteLine($"Key file not found: {Path.GetFullPath(credentialsPath)}");
    return 1;
}

// A service account signs in with its own key file, so there is no browser sign-in and no token to store.
// Loading it as a ServiceAccountCredential (not a generic credential) refuses any other kind of JSON file.
var credential = CredentialFactory
    .FromFile<ServiceAccountCredential>(credentialsPath)
    .ToGoogleCredential()
    .CreateScoped(CalendarService.Scope.CalendarEvents);

using var calendar = new CalendarService(new BaseClientService.Initializer
{
    HttpClientInitializer = credential,
    ApplicationName = "DentFlow Calendar Smoke Test"
});

try
{
    // 1. Create: tomorrow 10:00-10:30 in this computer's time zone.
    var start = new DateTimeOffset(DateTime.Today.AddDays(1).AddHours(10), TimeZoneInfo.Local.GetUtcOffset(DateTime.Today.AddDays(1)));
    var created = await calendar.Events.Insert(new Event
    {
        Summary = "DentFlow test – Patient X with Dr. Y",
        Description = "Created by the DentFlow calendar smoke test. Safe to delete.",
        Start = new EventDateTime { DateTimeDateTimeOffset = start },
        End = new EventDateTime { DateTimeDateTimeOffset = start.AddMinutes(30) }
    }, calendarId).ExecuteAsync();

    Console.WriteLine($"1/3 Created event {created.Id}");
    Console.WriteLine($"    {start:yyyy-MM-dd HH:mm} – {start.AddMinutes(30):HH:mm}");
    Console.WriteLine($"    {created.HtmlLink}");
    Wait("Check the calendar, then press Enter to move the event one hour later...");

    // 2. Update (reschedule): Patch sends only the fields we change.
    var moved = start.AddHours(1);
    await calendar.Events.Patch(new Event
    {
        Summary = "DentFlow test – rescheduled",
        Start = new EventDateTime { DateTimeDateTimeOffset = moved },
        End = new EventDateTime { DateTimeDateTimeOffset = moved.AddMinutes(30) }
    }, calendarId, created.Id).ExecuteAsync();

    Console.WriteLine($"2/3 Moved event to {moved:yyyy-MM-dd HH:mm} – {moved.AddMinutes(30):HH:mm}");
    Wait("Check the calendar, then press Enter to delete the event...");

    // 3. Delete (cancel).
    await calendar.Events.Delete(calendarId, created.Id).ExecuteAsync();
    Console.WriteLine("3/3 Deleted event");

    Console.WriteLine();
    Console.WriteLine("Success: create, update and delete all work.");
    return 0;
}
catch (GoogleApiException ex)
{
    Console.Error.WriteLine($"Google API error {(int)ex.HttpStatusCode}: {ex.Error?.Message ?? ex.Message}");
    Console.Error.WriteLine(ex.HttpStatusCode switch
    {
        HttpStatusCode.NotFound =>
            "Hint: the calendar ID is wrong, or the calendar is not shared with the service account's email.",
        HttpStatusCode.Forbidden =>
            "Hint: share the calendar with the service account as \"Make changes to events\", and check the Calendar API is enabled.",
        HttpStatusCode.Unauthorized =>
            "Hint: the key file is invalid or its key was deleted. Create a new key.",
        _ => "See docs/google-calendar-setup.md."
    });
    return 1;
}

void Wait(string message)
{
    if (!pause) return;
    Console.WriteLine($"    {message}");
    Console.ReadLine();
}

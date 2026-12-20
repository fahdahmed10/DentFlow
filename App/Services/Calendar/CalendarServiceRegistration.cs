namespace App.Services.Calendar;

public static class CalendarServiceRegistration
{
    // Reads GOOGLE_CREDENTIALS_PATH and GOOGLE_CALENDAR_ID (from App/.env). With both set and the key
    // file present, events go to Google; otherwise sync is switched off and the app still runs.
    public static IServiceCollection AddCalendarSync(this IServiceCollection services)
    {
        var credentialsPath = Environment.GetEnvironmentVariable("GOOGLE_CREDENTIALS_PATH");
        var calendarId = Environment.GetEnvironmentVariable("GOOGLE_CALENDAR_ID");

        services.AddSingleton<ICalendarService>(provider =>
        {
            var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("CalendarSync");

            if (string.IsNullOrWhiteSpace(credentialsPath) || string.IsNullOrWhiteSpace(calendarId))
            {
                logger.LogInformation("Google Calendar sync is off: GOOGLE_CREDENTIALS_PATH or GOOGLE_CALENDAR_ID is not set.");
                return new DisabledCalendarService();
            }

            if (!File.Exists(credentialsPath))
            {
                logger.LogWarning("Google Calendar sync is off: key file not found at {Path}.", credentialsPath);
                return new DisabledCalendarService();
            }

            logger.LogInformation("Google Calendar sync is on.");
            return new GoogleCalendarService(
                credentialsPath, calendarId, provider.GetRequiredService<ILogger<GoogleCalendarService>>());
        });

        return services;
    }
}

namespace App.Services;

// Appointments are stored in UTC (Npgsql requires it for "timestamp with time zone"), but people type and
// read times in the clinic's local time. All conversions go through here so they are done one way only.
// The clinic's time zone is the server's time zone.
public static class ClinicTime
{
    private static TimeZoneInfo Zone => TimeZoneInfo.Local;

    // Current clinic time, for "not in the past" checks and for the date pickers' minimum.
    public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone);

    // A time typed in a form (clinic local time) -> UTC for the database.
    public static DateTime ToUtc(DateTime local) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), Zone);

    // A UTC time from the database -> clinic local time for display.
    public static DateTime ToLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

    // False for a clock time skipped when daylight saving starts (it never happens, so it cannot be booked).
    public static bool Exists(DateTime local) =>
        !Zone.IsInvalidTime(DateTime.SpecifyKind(local, DateTimeKind.Unspecified));
}

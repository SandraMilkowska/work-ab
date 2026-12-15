namespace Rezerwo.Api.Rooms;

/// <summary>
/// Finance week of an office: from Monday 06:00 local time (inclusive)
/// to the following Monday 06:00 local time (exclusive), returned in UTC.
/// </summary>
public static class FinanceWeekWindow
{
    private static readonly TimeSpan WeekStartTime = TimeSpan.FromHours(6);

    public static (DateTime StartUtc, DateTime EndUtc) ForOffice(DateTimeOffset now, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(now, zone).DateTime;
        var daysSinceMonday = (7 + (int)local.DayOfWeek - (int)DayOfWeek.Monday) % 7;
        var start = local.Date.AddDays(-daysSinceMonday).Add(WeekStartTime);
        if (start > local)
            start = start.AddDays(-7);
        var end = start.AddDays(7);
        return (TimeZoneInfo.ConvertTimeToUtc(start, zone), TimeZoneInfo.ConvertTimeToUtc(end, zone));
    }
}

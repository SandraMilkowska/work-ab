using Rezerwo.Finance.Weeks;

namespace Rezerwo.Api.Rooms;

/// <summary>
/// Finance week of an office: from Monday 06:00 local time (inclusive)
/// to the following Monday 06:00 local time (exclusive), returned in UTC.
/// </summary>
public static class FinanceWeekWindow
{
    public static (DateTime StartUtc, DateTime EndUtc) ForOffice(DateTimeOffset now, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(now, zone).DateTime;
        var day = FinanceWeek.LocalDay(now, zone);
        // Bounds returns local wall-clock times (DateTimeKind.Unspecified).
        var (start, endExclusive) = FinanceWeek.Bounds(day, zone);
        // On Monday before 06:00 local time the current week is still the previous one.
        if (start > local)
            (start, endExclusive) = FinanceWeek.Bounds(day.AddDays(-1), zone);
        // Convert each bound separately: the UTC offset can differ across a DST change.
        return (
            TimeZoneInfo.ConvertTimeToUtc(start, zone),
            TimeZoneInfo.ConvertTimeToUtc(endExclusive, zone)
        );
    }
}

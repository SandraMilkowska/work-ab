using Rezerwo.Api.Rooms;

namespace Rezerwo.Api.Tests;

[TestFixture]
public sealed class FinanceWeekWindowTests
{
    private static readonly TimeZoneInfo Warsaw = TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");
    private static readonly TimeZoneInfo Lisbon = TimeZoneInfo.FindSystemTimeZoneById("Europe/Lisbon");

    private static DateTime Utc(string value) =>
        DateTime.SpecifyKind(DateTime.Parse(value.TrimEnd('Z')), DateTimeKind.Utc);

    [TestCase("Europe/Warsaw", "2026-11-30T05:00:00Z", "2026-11-30T05:00:00Z", "2026-12-07T05:00:00Z")]
    [TestCase("Europe/Warsaw", "2026-11-30T04:59:00Z", "2026-11-23T05:00:00Z", "2026-11-30T05:00:00Z")]
    [TestCase("Europe/Lisbon", "2026-11-30T06:00:00Z", "2026-11-30T06:00:00Z", "2026-12-07T06:00:00Z")]
    [TestCase("Europe/Lisbon", "2026-11-30T05:59:00Z", "2026-11-23T06:00:00Z", "2026-11-30T06:00:00Z")]
    public void Week_starts_on_Monday_at_06_00_office_time(
        string zoneId,
        string now,
        string expectedStart,
        string expectedEnd
    )
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId);

        var (start, end) = FinanceWeekWindow.ForOffice(DateTimeOffset.Parse(now), zone);

        Assert.That(start, Is.EqualTo(Utc(expectedStart)));
        Assert.That(end, Is.EqualTo(Utc(expectedEnd)));
        Assert.That(start.Kind, Is.EqualTo(DateTimeKind.Utc));
        Assert.That(end.Kind, Is.EqualTo(DateTimeKind.Utc));
    }

    [Test]
    public void Same_instant_gives_different_weeks_for_Warsaw_and_Lisbon()
    {
        var now = DateTimeOffset.Parse("2026-11-30T05:30:00Z");

        var warsaw = FinanceWeekWindow.ForOffice(now, Warsaw);
        var lisbon = FinanceWeekWindow.ForOffice(now, Lisbon);

        Assert.That(warsaw.StartUtc, Is.EqualTo(Utc("2026-11-30T05:00:00Z")));
        Assert.That(lisbon.StartUtc, Is.EqualTo(Utc("2026-11-23T06:00:00Z")));
    }

    [Test]
    public void Week_with_daylight_saving_change_ends_at_local_06_00()
    {
        // Spring forward on Sunday 2026-03-29: Monday 06:00 CEST is 04:00 UTC, so the week lasts 167 hours.
        var (start, end) = FinanceWeekWindow.ForOffice(DateTimeOffset.Parse("2026-03-25T12:00:00Z"), Warsaw);

        Assert.That(start, Is.EqualTo(Utc("2026-03-23T05:00:00Z")));
        Assert.That(end, Is.EqualTo(Utc("2026-03-30T04:00:00Z")));
    }
}

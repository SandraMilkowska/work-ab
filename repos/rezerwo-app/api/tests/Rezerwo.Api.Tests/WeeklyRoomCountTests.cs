using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Rezerwo.Api.Infrastructure;

namespace Rezerwo.Api.Tests;

[TestFixture]
public sealed class WeeklyRoomCountTests
{
    // Monday 2026-11-30 05:30 UTC: 06:30 in Warsaw (new week), 05:30 in Lisbon (previous week).
    // Warsaw week: [2026-11-30T05:00Z, 2026-12-07T05:00Z); Lisbon week: [2026-11-23T06:00Z, 2026-11-30T06:00Z).
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-11-30T05:30:00Z");

    private static DateTime Utc(string value) =>
        DateTime.SpecifyKind(DateTime.Parse(value.TrimEnd('Z')), DateTimeKind.Utc);

    private static async Task<(ApiFactory App, HttpClient Client)> StartAsync()
    {
        var app = new ApiFactory();
        app.Clock.AdjustTime(Now);
        var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-User-Id", "1");

        await using var c = app.Services.GetRequiredService<Db>().Open();
        // Warsaw, room 4 (Narew); the seed already has 4 confirmed bookings in this room on 1-4 Dec.
        await Insert(c, 4, "2026-11-30T05:00:00Z", "2026-11-30T06:00:00Z", "confirmed"); // week start: counted
        await Insert(c, 4, "2026-12-07T05:00:00Z", "2026-12-07T06:00:00Z", "confirmed"); // week end: not counted
        await Insert(c, 4, "2026-11-30T04:00:00Z", "2026-11-30T06:00:00Z", "confirmed"); // overlaps only: not counted
        await Insert(c, 4, "2026-12-02T10:00:00Z", "2026-12-02T11:00:00Z", "cancelled"); // cancelled: not counted
        // Lisbon, room 9 (Sado); no seeded bookings.
        await Insert(c, 9, "2026-11-23T06:00:00Z", "2026-11-23T07:00:00Z", "confirmed"); // week start: counted
        await Insert(c, 9, "2026-11-30T06:00:00Z", "2026-11-30T07:00:00Z", "confirmed"); // week end: not counted
        await Insert(c, 9, "2026-11-25T10:00:00Z", "2026-11-25T11:00:00Z", "cancelled"); // cancelled: not counted
        return (app, client);
    }

    private static Task Insert(
        Microsoft.Data.Sqlite.SqliteConnection c,
        int room,
        string start,
        string end,
        string status
    ) =>
        c.ExecuteAsync(
            "INSERT INTO bookings(room_id,organizer_id,cost_center_id,title,attendees_count,"
                + "starts_at_utc,ends_at_utc,status,cost_minor,created_at_utc) "
                + "VALUES(@room,1,1,'REZ-101',1,@start,@end,@status,0,@created)",
            new
            {
                room,
                start = Utc(start),
                end = Utc(end),
                status,
                created = Utc("2026-11-01T00:00:00Z"),
            }
        );

    private static async Task<Dictionary<int, int>> Counts(HttpClient client, string path)
    {
        var rooms = await client.GetFromJsonAsync<JsonElement[]>(path);
        return rooms!.ToDictionary(
            r => r.GetProperty("id").GetInt32(),
            r => r.GetProperty("weekly_booking_count").GetInt32()
        );
    }

    [Test]
    public async Task Rooms_list_counts_confirmed_bookings_in_each_office_finance_week()
    {
        var (app, client) = await StartAsync();
        using var _ = app;
        using var __ = client;

        var counts = await Counts(client, "/rooms");

        Assert.That(
            counts,
            Is.EquivalentTo(
                new Dictionary<int, int>
                {
                    [1] = 4,
                    [2] = 4,
                    [3] = 4,
                    [4] = 5,
                    [5] = 4,
                    [7] = 0,
                    [8] = 0,
                    [9] = 1,
                }
            )
        );
    }

    [Test]
    public async Task Office_filter_keeps_counts()
    {
        var (app, client) = await StartAsync();
        using var _ = app;
        using var __ = client;

        var counts = await Counts(client, "/rooms?officeId=2");

        Assert.That(counts, Is.EquivalentTo(new Dictionary<int, int> { [7] = 0, [8] = 0, [9] = 1 }));
    }

    [Test]
    public async Task Equipment_filter_is_case_insensitive_and_keeps_counts()
    {
        var (app, client) = await StartAsync();
        using var _ = app;
        using var __ = client;

        var counts = await Counts(client, "/rooms?equipment=TABLICA");

        Assert.That(
            counts,
            Is.EquivalentTo(new Dictionary<int, int> { [1] = 4, [2] = 4, [3] = 4, [8] = 0 })
        );
    }

    [Test]
    public async Task Availability_response_does_not_get_the_new_field()
    {
        var (app, client) = await StartAsync();
        using var _ = app;
        using var __ = client;

        var slots = await client.GetFromJsonAsync<JsonElement[]>("/rooms/4/availability?date=2026-12-01");

        Assert.That(slots, Is.Not.Empty);
        foreach (var slot in slots!)
            Assert.That(
                slot.EnumerateObject().Select(p => p.Name),
                Is.EquivalentTo(new[] { "startsAtUtc", "endsAtUtc" })
            );
    }
}

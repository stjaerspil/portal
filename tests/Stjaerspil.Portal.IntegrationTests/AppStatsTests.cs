using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stjaerspil.Portal.Infrastructure.Persistence;

namespace Stjaerspil.Portal.IntegrationTests;

/// <summary>Statistik fra appen (/api/v1/app/visits og /rounds), og at admin kan se platformene samlet og hver for sig.</summary>
public partial class AppStatsTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    private const string Portal = "https://stjaerspillet.dk";
    private const string Visits = "/api/v1/app/visits", Rounds = "/api/v1/app/rounds";
    private CancellationToken Ct => TestContext.Current.CancellationToken;
    private static string NewGame() => "spil-" + Guid.NewGuid().ToString("N")[..12];

    private async Task<HttpStatusCode> PostAsync(HttpClient client, string url, object body, string? game)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
        req.Headers.Add("Origin", Portal);
        if (game is not null) req.Headers.Add("X-Stjaer-Spil", game);
        return (await client.SendAsync(req, Ct)).StatusCode;
    }
    private async Task<T> DbAsync<T>(Func<PortalDbContext, Task<T>> work)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await work(scope.ServiceProvider.GetRequiredService<PortalDbContext>());
    }

    private static HttpClient? _admin;
    /// <summary>Admin-nummeret må kun få tre SMS'er i timen, så testene deler ét login.</summary>
    private async Task<HttpClient> AdminAsync()
    {
        if (_admin is not null) return _admin;
        var client = factory.CreateBrowser();
        await client.PostFormAsync("/log-ind", new Dictionary<string, string> { ["Phone"] = PortalFactory.AdminPhone[3..] }, Ct);
        var code = CodeRegex().Match(factory.Sms.LastTo(PortalFactory.AdminPhone)!.Text).Value;
        await client.PostFormAsync("/log-ind/kode", new Dictionary<string, string> { ["Code"] = code }, Ct);
        await client.PostFormAsync("/profil/ny", new Dictionary<string, string> { ["FirstName"] = "Voksen", ["Avatar"] = "fox" }, Ct);
        return _admin = client;
    }

    private static void Close(DateTimeOffset expected, DateTimeOffset actual) =>
        Assert.InRange((actual - expected).Duration(), TimeSpan.Zero, TimeSpan.FromMilliseconds(1));

    [Fact]
    public async Task A_late_visit_keeps_its_own_time_and_counts_once()
    {
        var game = NewGame();
        var visit = Guid.NewGuid();
        var client = factory.CreateBrowser();
        var began = factory.Clock.GetUtcNow().AddDays(-3);

        foreach (var seconds in new[] { 60, 600, 600, 300 })
            Assert.Equal(HttpStatusCode.NoContent, await PostAsync(client, Visits, new { visit, platform = "ipad", seconds, age = 3 * 86400 }, game));

        var saved = await DbAsync(db => db.GameVisits.SingleAsync(v => v.Game == game, Ct));
        Assert.Equal((visit, "ipad", 600), (saved.Id, saved.Platform, saved.Seconds));
        Assert.Null(saved.DeviceId);
        Close(began, saved.StartedAt);
    }

    [Fact]
    public async Task A_queue_of_rounds_is_taken_at_once_and_each_round_counts_once()
    {
        var game = NewGame();
        var client = factory.CreateBrowser();
        var now = factory.Clock.GetUtcNow();
        var rounds = Enumerable.Range(1, 6).Select(i => new { round = Guid.NewGuid(), platform = "iphone", level = i, points = i * 10, trophy = "guld", age = i * 100 }).ToList();

        // Alle to gange, også på samme tid: som når svaret blev væk
        foreach (var status in await Task.WhenAll(rounds.Concat(rounds).Select(r => PostAsync(client, Rounds, r, game))))
            Assert.Equal(HttpStatusCode.NoContent, status);

        var saved = await DbAsync(db => db.GameRounds.Where(r => r.Game == game).OrderBy(r => r.Level).ToListAsync(Ct));
        Assert.Equal(rounds.Select(r => (r.round, "iphone", r.level, (long)r.points, "guld")), saved.Select(r => (r.Id, r.Platform!, r.Level, r.Points, r.Trophy!)));
        Assert.All(saved, r => Close(now.AddSeconds(-100 * r.Level), r.CreatedAt));
    }

    [Fact]
    public async Task A_login_is_never_saved_even_when_it_is_sent()
    {
        var game = NewGame();
        var admin = await AdminAsync();
        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(admin, Visits, new { visit = Guid.NewGuid(), platform = "ipad", seconds = 5, age = 5, device = Guid.NewGuid() }, game));
        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(admin, Rounds, new { round = Guid.NewGuid(), platform = "ipad", points = 1, age = 0, device = Guid.NewGuid() }, game));

        var visit = await DbAsync(db => db.GameVisits.SingleAsync(v => v.Game == game, Ct));
        var round = await DbAsync(db => db.GameRounds.SingleAsync(r => r.Game == game, Ct));
        Assert.Equal((null, false), (visit.DeviceId, visit.LoggedIn));
        Assert.Equal((null, null), (round.DeviceId, round.ProfileId));
    }

    [Fact]
    public async Task Invalid_numbers_are_rejected()
    {
        var game = NewGame();
        var client = factory.CreateBrowser();
        var id = Guid.NewGuid();
        foreach (var body in new object[]
                 {
                     new { }, new { visit = Guid.Empty, platform = "ipad", seconds = 1, age = 1 }, new { visit = id, seconds = 1, age = 1 },
                     new { visit = id, platform = "web", seconds = 1, age = 1 }, new { visit = id, platform = "ipad", seconds = 43201, age = 1 },
                     new { visit = id, platform = "ipad", seconds = 1 }, new { visit = id, platform = "ipad", seconds = 1, age = -1 },
                     new { visit = id, platform = "ipad", seconds = 1, age = 30 * 86400 + 1 },
                 })
            Assert.Equal(HttpStatusCode.BadRequest, await PostAsync(client, Visits, body, game));
        foreach (var body in new object[]
                 {
                     new { }, new { round = Guid.Empty, platform = "ipad", points = 1, age = 1 }, new { round = id, points = 1, age = 1 },
                     new { round = id, platform = "android", points = 1, age = 1 }, new { round = id, platform = "ipad", points = -1, age = 1 },
                     new { round = id, platform = "ipad", points = 1, level = 1000, age = 1 }, new { round = id, platform = "ipad", points = 1, trophy = "Guld!", age = 1 },
                     new { round = id, platform = "ipad", points = 1 }, new { round = id, platform = "ipad", points = 1, age = -1 },
                 })
            Assert.Equal(HttpStatusCode.BadRequest, await PostAsync(client, Rounds, body, game));
        Assert.Equal(HttpStatusCode.BadRequest, await PostAsync(client, Visits, new { visit = id, platform = "ipad", seconds = 1, age = 1 }, null));
        Assert.False(await DbAsync(db => db.GameVisits.AnyAsync(v => v.Game == game, Ct)));
        Assert.False(await DbAsync(db => db.GameRounds.AnyAsync(r => r.Game == game, Ct)));
    }

    [Fact]
    public async Task Admin_sees_all_platforms_together_and_each_alone_and_devices_only_for_the_website()
    {
        // Egen uge, så de andre tests ikke tæller med
        factory.Clock.Advance(TimeSpan.FromDays(40));
        var game = NewGame();
        var guest = factory.CreateBrowser();
        var device = Guid.NewGuid();
        foreach (var _ in new[] { 1, 2 })
            Assert.Equal(HttpStatusCode.NoContent, await PostAsync(guest, "/api/v1/visits", new { visit = Guid.NewGuid(), device, seconds = 60 }, game));
        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(guest, "/api/v1/rounds", new { points = 5, device }, game));
        foreach (var (platform, count) in new[] { ("ipad", 3), ("iphone", 1) })
            for (var i = 0; i < count; i++)
            {
                Assert.Equal(HttpStatusCode.NoContent, await PostAsync(guest, Visits, new { visit = Guid.NewGuid(), platform, seconds = 120, age = 120 }, game));
                Assert.Equal(HttpStatusCode.NoContent, await PostAsync(guest, Rounds, new { round = Guid.NewGuid(), platform, points = 5, age = 0 }, game));
            }
        // Den gamle udgave af portalen kender ikke kolonnen og skriver uden den, mens den nye bliver rullet ud
        await DbAsync(db => db.Database.ExecuteSqlAsync(
            $"INSERT INTO game_visits (\"Id\", \"Game\", \"DeviceId\", \"LoggedIn\", \"Seconds\", \"StartedAt\") VALUES ({Guid.NewGuid()}, {game}, {device}, {true}, {60}, {factory.Clock.GetUtcNow()})", Ct));

        var admin = await AdminAsync();
        async Task<(string[] Total, string[][] Platforms, string[] Game)> ReadAsync(string query)
        {
            var html = await admin.GetStringAsync("/admin/statistik?dage=7" + query, Ct);
            return (Numbers(Rows(html, "statistik-total").Single()), [.. Rows(html, "statistik-platform").Select(Cells)],
                Cells(Rows(html, "statistik-spil").Single(r => r.Contains(game, StringComparison.Ordinal))));
        }

        var all = await ReadAsync("");
        Assert.Equal(["7", "11", "1", "1", "0"], all.Total);
        Assert.Equal([["Hjemmeside", "3 min.", "3"], ["iPad", "6 min.", "3"], ["iPhone", "2 min.", "1"]], all.Platforms);
        Assert.Equal([game, "11 min.", "7", "1", "1", "0"], all.Game);
        Assert.Equal([game, "3 min.", "3", "1", "1", "0"], (await ReadAsync("&platform=web")).Game);
        var ipad = await ReadAsync("&platform=ipad");
        Assert.Equal(["3", "6"], ipad.Total);
        Assert.Empty(ipad.Platforms);
        Assert.Equal([game, "6 min.", "3"], ipad.Game);
        Assert.Equal([game, "2 min.", "1"], (await ReadAsync("&platform=iphone")).Game);
        Assert.Equal(all.Game, (await ReadAsync("&platform=ukendt")).Game);

        async Task<string[]> RoundsAsync(string query) =>
            Cells(Rows(await admin.GetStringAsync("/admin/runder" + query, Ct), "runde-row").Single(r => r.Contains(game, StringComparison.Ordinal)));
        Assert.Equal([game, "0", "5", "1", "0", "5", "5", "ingen 5"], await RoundsAsync(""));
        Assert.Equal([game, "0", "1", "1", "0", "5", "5", "ingen 1"], await RoundsAsync("?platform=web"));
        Assert.Equal([game, "0", "3", "5", "5", "ingen 3"], await RoundsAsync("?platform=ipad"));
    }

    private static IEnumerable<string> Rows(string html, string testId) =>
        Regex.Matches(html, $"<(tr|p) data-testid=\"{testId}\">(.*?)</\\1>", RegexOptions.Singleline).Select(m => m.Groups[2].Value);
    private static string[] Cells(string row) =>
        [.. Regex.Matches(row, "<td[^>]*>(.*?)</td>", RegexOptions.Singleline).Select(m => WebUtility.HtmlDecode(m.Groups[1].Value))];
    private static string[] Numbers(string text) => [.. Regex.Matches(text, "[0-9]+").Select(m => m.Value)];

    [GeneratedRegex(@"\b\d{6}\b")]
    private static partial Regex CodeRegex();
}

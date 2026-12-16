using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stjaerspil.Portal.Application.Accounts;

namespace Stjaerspil.Portal.IntegrationTests;

/// <summary>Ranglisten (/api/v1/rangliste): bedste point pr. profil pr. spil, top 100, egen plads, synlighed og sletning.</summary>
public partial class PlayApiTests
{
    private static int _nextGame;
    /// <summary>Hver test får sit eget spil, så listerne ikke blandes (databasen deles af testene).</summary>
    private static string NewGame() => $"hul-{Interlocked.Increment(ref _nextGame)}";

    private async Task<JsonElement> SubmitAsync(HttpClient client, string game, long points)
    {
        var res = await SendAsync(client, HttpMethod.Post, "/api/v1/rangliste", new { points }, game);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return await res.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }

    [Fact]
    public async Task Leaderboard_keeps_the_best_round_per_player_and_ranks_them()
    {
        var game = NewGame();
        var alice = await PlayerAsync();
        var bob = await PlayerAsync();

        var first = await SubmitAsync(alice, game, 500);
        Assert.Equal(500, first.GetProperty("best").GetInt64());
        Assert.True(first.GetProperty("newBest").GetBoolean());
        Assert.Equal(1, first.GetProperty("rank").GetInt32());

        var worse = await SubmitAsync(alice, game, 200);
        Assert.Equal(500, worse.GetProperty("best").GetInt64());
        Assert.False(worse.GetProperty("newBest").GetBoolean());

        Assert.Equal(1, (await SubmitAsync(bob, game, 800)).GetProperty("rank").GetInt32());
        factory.Clock.Advance(TimeSpan.FromSeconds(1));
        // Lige mange point: den der kom først, står øverst.
        Assert.Equal(2, (await SubmitAsync(alice, game, 800)).GetProperty("rank").GetInt32());

        var board = await JsonAsync(bob, "/api/v1/rangliste", game);
        var items = board.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(new[] { 800L, 800L }, items.Select(i => i.GetProperty("points").GetInt64()));
        Assert.Equal(new[] { 1, 2 }, items.Select(i => i.GetProperty("rank").GetInt32()));
        Assert.True(items[0].GetProperty("mine").GetBoolean());
        Assert.Equal("🦊", items[1].GetProperty("creator").GetProperty("avatarEmoji").GetString());
        Assert.False(items[1].TryGetProperty("profileId", out _));
        Assert.Equal(1, board.GetProperty("mine").GetProperty("rank").GetInt32());

        // Uden login kan listen læses, men ingen runde sendes.
        var guest = factory.CreateBrowser();
        Assert.Equal(2, (await JsonAsync(guest, "/api/v1/rangliste", game)).GetProperty("items").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, (await JsonAsync(guest, "/api/v1/rangliste", game)).GetProperty("mine").ValueKind);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await SendAsync(guest, HttpMethod.Post, "/api/v1/rangliste", new { points = 1 }, game)).StatusCode);

        // Andre spil har deres egen liste.
        Assert.Equal(0, (await JsonAsync(bob, "/api/v1/rangliste", NewGame())).GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task Leaderboard_rejects_missing_negative_and_huge_points_and_calls_without_a_game()
    {
        var game = NewGame();
        var alice = await PlayerAsync();
        foreach (var body in new object[] { new { }, new { points = -1 }, new { points = 100_000_001L } })
            Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(alice, HttpMethod.Post, "/api/v1/rangliste", body, game)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(alice, HttpMethod.Get, "/api/v1/rangliste", game: null)).StatusCode);
        Assert.Equal(0, (await JsonAsync(alice, "/api/v1/rangliste", game)).GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task Leaderboard_shows_the_top_100_and_my_own_place_below_it()
    {
        var game = NewGame();
        var alice = await PlayerAsync();
        var aliceId = await ProfileIdAsync(alice);
        // 100 andre profiler med flere point end Alice, lagt direkte i databasen (hurtigere end 100 logins).
        var accountId = await DbAsync(async db => (await db.Profiles.SingleAsync(p => p.Id == aliceId, Ct)).AccountId);
        await DbAsync(async db =>
        {
            var account = await db.Accounts.Include(a => a.Profiles).SingleAsync(a => a.Id == accountId, Ct);
            var now = DateTimeOffset.UtcNow;
            for (var i = 0; i < 100; i++)
            {
                var p = account.AddProfile($"Barn{i}", "owl", null, false, now);
                db.Scores.Add(new Domain.Play.Score(game, p.Id, 1000 + i, now));
            }
            return await db.SaveChangesAsync(Ct);
        });
        await SubmitAsync(alice, game, 10);

        var board = await JsonAsync(alice, "/api/v1/rangliste", game);
        var items = board.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(100, items.Count);
        Assert.Equal(1099, items[0].GetProperty("points").GetInt64());
        Assert.DoesNotContain(items, i => i.GetProperty("mine").GetBoolean());
        Assert.Equal(101, board.GetProperty("mine").GetProperty("rank").GetInt32());
        Assert.Equal(10, board.GetProperty("mine").GetProperty("points").GetInt64());
    }

    [Fact]
    public async Task Others_do_not_see_a_player_the_adult_has_hidden_and_see_the_name_only_when_approved()
    {
        var game = NewGame();
        var alice = await PlayerAsync("Alice");
        var bob = await PlayerAsync();
        await SubmitAsync(alice, game, 50);
        await SubmitAsync(bob, game, 10);

        var forBob = (await JsonAsync(bob, "/api/v1/rangliste", game)).GetProperty("items")[0];
        Assert.Equal(JsonValueKind.Null, forBob.GetProperty("creator").GetProperty("name").ValueKind);
        Assert.Equal("Alice", (await JsonAsync(alice, "/api/v1/rangliste", game)).GetProperty("items")[0]
            .GetProperty("creator").GetProperty("name").GetString());

        var profileId = await ProfileIdAsync(alice);
        await SetShowcaseVisibleAsync(alice, profileId, false);
        var hidden = await JsonAsync(bob, "/api/v1/rangliste", game);
        Assert.Single(hidden.GetProperty("items").EnumerateArray());
        Assert.Equal(1, hidden.GetProperty("mine").GetProperty("rank").GetInt32());
        // Alice ser stadig sig selv.
        Assert.True((await JsonAsync(alice, "/api/v1/rangliste", game)).GetProperty("mine").GetProperty("mine").GetBoolean());
    }

    [Fact]
    public async Task Deleting_the_account_removes_the_scores()
    {
        var game = NewGame();
        var alice = await PlayerAsync();
        var bob = await PlayerAsync();
        await SubmitAsync(alice, game, 50);
        var profileId = await ProfileIdAsync(alice);
        var accountId = await DbAsync(async db => (await db.Profiles.SingleAsync(p => p.Id == profileId, Ct)).AccountId);
        await using (var scope = factory.Services.CreateAsyncScope())
            Assert.True(await scope.ServiceProvider.GetRequiredService<AccountService>().DeleteAccountAsync(accountId, Ct));
        Assert.Equal(0, await DbAsync(db => db.Scores.CountAsync(s => s.ProfileId == profileId, Ct)));
        Assert.Equal(0, (await JsonAsync(bob, "/api/v1/rangliste", game)).GetProperty("items").GetArrayLength());
    }
}

using System.Net;
using Microsoft.EntityFrameworkCore;

namespace Stjaerspil.Portal.IntegrationTests;

/// <summary>Spillede runder (/api/v1/rounds) og ranglister pr. bane (/api/v1/leaderboard?level=).</summary>
public partial class PlayApiTests
{
    [Fact]
    public async Task A_round_is_saved_without_login_with_the_device_but_without_a_profile()
    {
        var game = NewGame();
        var device = Guid.NewGuid();
        var guest = factory.CreateBrowser();
        var res = await SendAsync(guest, HttpMethod.Post, "/api/v1/rounds", new { level = 2, points = 950, trophy = "bronze", device }, game);
        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);

        var round = await DbAsync(db => db.GameRounds.SingleAsync(r => r.Game == game, Ct));
        Assert.Equal((2, 950L, "bronze", device), (round.Level, round.Points, round.Trophy, round.DeviceId));
        Assert.Null(round.ProfileId);
    }

    [Fact]
    public async Task A_round_with_login_keeps_the_profile_and_loses_it_when_the_profile_is_deleted()
    {
        var game = NewGame();
        var alice = await PlayerAsync();
        var aliceId = await ProfileIdAsync(alice);
        Assert.Equal(HttpStatusCode.NoContent,
            (await SendAsync(alice, HttpMethod.Post, "/api/v1/rounds", new { level = 1, points = 10 }, game)).StatusCode);
        Assert.Equal(aliceId, await DbAsync(db => db.GameRounds.Where(r => r.Game == game).Select(r => r.ProfileId).SingleAsync(Ct)));

        await DbAsync(async db =>
        {
            db.Profiles.Remove(await db.Profiles.SingleAsync(p => p.Id == aliceId, Ct));
            return await db.SaveChangesAsync(Ct);
        });
        Assert.Null(await DbAsync(db => db.GameRounds.Where(r => r.Game == game).Select(r => r.ProfileId).SingleAsync(Ct)));
    }

    [Fact]
    public async Task The_same_device_must_wait_a_moment_between_rounds_in_the_same_game()
    {
        var game = NewGame();
        var device = Guid.NewGuid();
        var guest = factory.CreateBrowser();
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(guest, HttpMethod.Post, "/api/v1/rounds", new { points = 1, device }, game)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await SendAsync(guest, HttpMethod.Post, "/api/v1/rounds", new { points = 2, device }, game)).StatusCode);
        // Et andet spil på samme enhed er fint.
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(guest, HttpMethod.Post, "/api/v1/rounds", new { points = 3, device }, NewGame())).StatusCode);
        factory.Clock.Advance(TimeSpan.FromSeconds(6));
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(guest, HttpMethod.Post, "/api/v1/rounds", new { points = 4, device }, game)).StatusCode);
    }

    [Fact]
    public async Task Invalid_rounds_are_rejected()
    {
        var game = NewGame();
        var guest = factory.CreateBrowser();
        foreach (var body in new object[]
                 {
                     new { }, new { points = -1 }, new { points = 1, level = -1 }, new { points = 1, level = 1000 },
                     new { points = 1, trophy = "Guld!" }, new { points = 1, device = Guid.Empty },
                 })
            Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(guest, HttpMethod.Post, "/api/v1/rounds", body, game)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(guest, HttpMethod.Post, "/api/v1/rounds", new { points = 1 }, game: null)).StatusCode);
        Assert.False(await DbAsync(db => db.GameRounds.AnyAsync(r => r.Game == game, Ct)));
    }

    [Fact]
    public async Task Each_level_has_its_own_leaderboard_and_the_old_name_still_works()
    {
        var game = NewGame();
        var alice = await PlayerAsync();
        var bob = await PlayerAsync();
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(alice, HttpMethod.Post, "/api/v1/leaderboard", new { points = 900, level = 1 }, game)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(alice, HttpMethod.Post, "/api/v1/leaderboard", new { points = 100, level = 2 }, game)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(bob, HttpMethod.Post, "/api/v1/leaderboard", new { points = 500, level = 2 }, game)).StatusCode);

        var level1 = await JsonAsync(bob, "/api/v1/leaderboard?level=1", game);
        Assert.Equal(new[] { 900L }, level1.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("points").GetInt64()));
        Assert.Equal(System.Text.Json.JsonValueKind.Null, level1.GetProperty("mine").ValueKind);

        var level2 = await JsonAsync(alice, "/api/v1/leaderboard?level=2", game);
        Assert.Equal(new[] { 500L, 100L }, level2.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("points").GetInt64()));
        Assert.Equal(2, level2.GetProperty("mine").GetProperty("rank").GetInt32());

        // Uden level er det hele spillets liste (bane 0), og /rangliste er samme liste.
        Assert.Equal(0, (await JsonAsync(alice, "/api/v1/leaderboard", game)).GetProperty("items").GetArrayLength());
        Assert.Equal(2, (await JsonAsync(alice, "/api/v1/rangliste?level=2", game)).GetProperty("items").GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(alice, HttpMethod.Get, "/api/v1/leaderboard?level=-1", game: game)).StatusCode);
    }
}

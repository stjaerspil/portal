using System.Net;
using Microsoft.EntityFrameworkCore;

namespace Stjaerspil.Portal.IntegrationTests;

/// <summary>Besøg i spillene (/api/v1/visits), også uden login.</summary>
public partial class PlayApiTests
{
    [Fact]
    public async Task A_visit_is_saved_once_and_its_time_only_grows()
    {
        var game = NewGame();
        var (visit, device) = (Guid.NewGuid(), Guid.NewGuid());
        var guest = factory.CreateBrowser();
        foreach (var seconds in new[] { 0, 60, 30, 95 })
            Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(guest, HttpMethod.Post, "/api/v1/visits", new { visit, device, seconds }, game)).StatusCode);

        var saved = await DbAsync(db => db.GameVisits.SingleAsync(v => v.Game == game, Ct));
        Assert.Equal((visit, device, 95, false), (saved.Id, saved.DeviceId!.Value, saved.Seconds, saved.LoggedIn));
    }

    [Fact]
    public async Task A_visit_knows_only_that_someone_was_logged_in()
    {
        var game = NewGame();
        var alice = await PlayerAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(alice, HttpMethod.Post, "/api/v1/visits", new { visit = Guid.NewGuid() }, game)).StatusCode);
        var saved = await DbAsync(db => db.GameVisits.SingleAsync(v => v.Game == game, Ct));
        Assert.True(saved.LoggedIn);
        Assert.Null(saved.DeviceId);
    }

    [Fact]
    public async Task Reports_of_the_same_visit_at_the_same_time_make_one_visit()
    {
        var game = NewGame();
        var visit = Guid.NewGuid();
        var guest = factory.CreateBrowser();
        var results = await Task.WhenAll(Enumerable.Range(1, 8).Select(s =>
            SendAsync(guest, HttpMethod.Post, "/api/v1/visits", new { visit, seconds = s }, game)));
        Assert.All(results, r => Assert.Equal(HttpStatusCode.NoContent, r.StatusCode));
        Assert.Equal(8, (await DbAsync(db => db.GameVisits.SingleAsync(v => v.Game == game, Ct))).Seconds);
    }

    [Fact]
    public async Task Invalid_visits_are_rejected()
    {
        var game = NewGame();
        var guest = factory.CreateBrowser();
        var visit = Guid.NewGuid();
        foreach (var body in new object[]
                 { new { }, new { visit = Guid.Empty }, new { visit, seconds = -1 }, new { visit, seconds = 43201 }, new { visit, device = Guid.Empty } })
            Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(guest, HttpMethod.Post, "/api/v1/visits", body, game)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(guest, HttpMethod.Post, "/api/v1/visits", new { visit }, game: null)).StatusCode);
        Assert.False(await DbAsync(db => db.GameVisits.AnyAsync(v => v.Game == game, Ct)));
    }
}

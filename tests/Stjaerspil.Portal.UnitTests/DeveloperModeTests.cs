using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Stjaerspil.Portal.Web.Developer;
using Stjaerspil.Portal.Web.FrontPage;

namespace Stjaerspil.Portal.UnitTests;

public class DeveloperModeTests
{
    // Opdigtet: den rigtige kode står kun i serverens miljø.
    private const string Code = "0000";
    private const string Wrong = "1111";
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));

    // De samme nøgler hver gang, som når portalen genstarter og læser dem fra databasen.
    private readonly IDataProtectionProvider _keys = new EphemeralDataProtectionProvider();

    private DeveloperMode Mode(string? code = Code) =>
        new(Options.Create(new DeveloperModeOptions { Code = code }), _clock, _keys, NullLogger<DeveloperMode>.Instance);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("000")]
    [InlineData("00000")]
    [InlineData("00a0")]
    [InlineData("٠٠٠٠")]
    public void Without_four_digits_it_does_not_exist(string? code)
    {
        var mode = Mode(code);

        Assert.False(mode.IsEnabled);
        Assert.Equal(DeveloperStart.WrongCode, mode.Start("a", code, out var key));
        Assert.Null(key);
        Assert.Null(mode.Touch(key));
    }

    [Fact]
    public void Ends_after_more_than_an_hour_without_activity()
    {
        var mode = Mode();
        Assert.Equal(DeveloperStart.Started, mode.Start("a", Code, out var key));

        // Aktivitet flytter fristen, så man godt kan være i gang i flere timer.
        for (var i = 0; i < 3; i++)
        {
            _clock.Advance(TimeSpan.FromMinutes(60));
            Assert.NotNull(key = mode.Touch(key));
        }
        _clock.Advance(TimeSpan.FromMinutes(60) + TimeSpan.FromSeconds(1));
        Assert.Null(mode.Touch(key));
        Assert.Null(mode.Touch(key));
    }

    [Fact]
    public void Survives_a_restart_but_the_hour_goes_on()
    {
        Mode().Start("a", Code, out var key);
        _clock.Advance(TimeSpan.FromMinutes(50));
        key = Mode().Touch(key);
        Assert.NotNull(key);
        _clock.Advance(TimeSpan.FromMinutes(60));
        Assert.NotNull(Mode().Touch(key));
        _clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Null(Mode().Touch(key));
    }

    [Fact]
    public void A_new_code_or_none_ends_old_keys()
    {
        Mode().Start("a", Code, out var key);
        Assert.Null(Mode("2222").Touch(key));
        Assert.Null(Mode(null).Touch(key));
        Assert.NotNull(Mode().Touch(key));
    }

    [Fact]
    public void Only_this_servers_keys_count_and_the_code_cannot_be_read_from_them()
    {
        var mode = Mode();
        mode.Start("a", Code, out var key);
        Assert.Null(mode.Touch(key![..^2]));
        Assert.Null(mode.Touch(_keys.CreateProtector("noget andet").Protect($"{Code}|{Guid.NewGuid():N}|{_clock.GetUtcNow().UtcTicks}")));
        Assert.DoesNotContain($"{Code}|", System.Text.Encoding.Latin1.GetString(Convert.FromBase64String(key.Replace('-', '+').Replace('_', '/').PadRight((key.Length + 3) / 4 * 4, '='))));
    }

    [Fact]
    public void Each_tab_has_its_own_key_and_ending_one_leaves_the_other()
    {
        var mode = Mode();
        mode.Start("a", Code, out var first);
        mode.Start("a", Code, out var second);
        Assert.NotEqual(first, second);

        var renewed = mode.Touch(first);
        mode.End(first);

        Assert.Null(mode.Touch(first));
        Assert.Null(mode.Touch(renewed));
        Assert.NotNull(mode.Touch(second));
        Assert.Null(mode.Touch("gæt"));
        Assert.Null(mode.Touch(null));
    }

    [Fact]
    public void Five_wrong_codes_pause_that_address_even_for_the_right_code()
    {
        var mode = Mode();
        for (var i = 1; i < DeveloperMode.MaxWrongPerIp; i++) Assert.Equal(DeveloperStart.WrongCode, mode.Start("a", Wrong, out _));
        Assert.Equal(DeveloperStart.Paused, mode.Start("a", Wrong, out _));
        Assert.Equal(DeveloperStart.Paused, mode.Start("a", Code, out var key));
        Assert.Null(key);
        Assert.Equal(DeveloperStart.Started, mode.Start("b", Code, out _));

        _clock.Advance(DeveloperMode.Pause - TimeSpan.FromSeconds(1));
        Assert.Equal(DeveloperStart.Paused, mode.Start("a", Code, out _));
        _clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(DeveloperStart.Started, mode.Start("a", Code, out _));
    }

    [Fact]
    public void The_right_code_clears_earlier_mistakes()
    {
        var mode = Mode();
        for (var round = 0; round < 3; round++)
        {
            for (var i = 1; i < DeveloperMode.MaxWrongPerIp; i++) mode.Start("a", Wrong, out _);
            Assert.Equal(DeveloperStart.Started, mode.Start("a", Code, out _));
        }
    }

    [Fact]
    public void Guessing_from_many_addresses_stops_for_the_day()
    {
        var mode = Mode();
        mode.Start("hjemme", Code, out var key);
        for (var i = 0; i < DeveloperMode.MaxWrongPerDay; i++) Assert.Equal(DeveloperStart.WrongCode, mode.Start($"ip{i}", Wrong, out _));

        Assert.Equal(DeveloperStart.Paused, mode.Start("ny", Code, out _));
        Assert.NotNull(mode.Touch(key));   // den, der allerede er i gang, mærker det ikke

        _clock.Advance(TimeSpan.FromDays(1));
        Assert.Equal(DeveloperStart.Started, mode.Start("ny", Code, out _));
    }

    [Fact]
    public void Every_game_under_development_has_its_own_known_place()
    {
        Assert.All(DeveloperGames.All, g => Assert.Contains(g.Place, FrontPageGames.Places));
        Assert.Equal(DeveloperGames.All.Count, DeveloperGames.All.Select(g => g.Place).Distinct().Count());
        // SDK'en kender spillene på starten af stien, så skråstregen til sidst skal med.
        Assert.All(DeveloperGames.All, g => Assert.Matches("^/spil/[a-z0-9-]+/$", g.Url));
    }

    [Fact]
    public void A_published_game_is_not_shown_twice_and_keeps_its_place()
    {
        // Det samme spil på et andet sted, og et andet spil på samme sted.
        GameLink[] elsewhere = [new() { Place = "skolen", Name = "Stak op!", Url = "/spil/stak-op" }];
        GameLink[] samePlace = [new() { Place = "vulkanen", Name = "Et andet spil", Url = "/spil/andet/" }];

        foreach (var published in new[] { elsewhere, samePlace })
        {
            var rest = DeveloperGames.NotOnMap(published);

            Assert.DoesNotContain(rest, g => g.Place is "vulkanen");
            Assert.Equal(DeveloperGames.All.Count - 1, rest.Count);
        }
        Assert.Equal(DeveloperGames.All.Count, DeveloperGames.NotOnMap([]).Count);
    }
}

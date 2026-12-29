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

    private DeveloperMode Mode(string? code = Code) =>
        new(Options.Create(new DeveloperModeOptions { Code = code }), _clock, NullLogger<DeveloperMode>.Instance);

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
        Assert.False(mode.Touch(key));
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
            Assert.True(mode.Touch(key));
        }
        _clock.Advance(TimeSpan.FromMinutes(60) + TimeSpan.FromSeconds(1));
        Assert.False(mode.Touch(key));
        Assert.False(mode.Touch(key));
    }

    [Fact]
    public void Each_tab_has_its_own_key_and_ending_one_leaves_the_other()
    {
        var mode = Mode();
        mode.Start("a", Code, out var first);
        mode.Start("a", Code, out var second);
        Assert.NotEqual(first, second);

        mode.End(first);

        Assert.False(mode.Touch(first));
        Assert.True(mode.Touch(second));
        Assert.False(mode.Touch("gæt"));
        Assert.False(mode.Touch(null));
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
        Assert.True(mode.Touch(key));   // den, der allerede er i gang, mærker det ikke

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
        GameLink[] published =
        [
            new() { Place = "skolen", Name = "Stjær Tivoli", Url = "/spil/tivoli" },
            new() { Place = "minen", Name = "Et andet spil", Url = "/spil/andet/" },
        ];

        var rest = DeveloperGames.NotOnMap(published);

        Assert.DoesNotContain(rest, g => g.Place is "tivoli" or "minen");
        Assert.Equal(DeveloperGames.All.Count - 2, rest.Count);
        Assert.Equal(DeveloperGames.All.Count, DeveloperGames.NotOnMap([]).Count);
    }
}

using Stjaerspil.Portal.Domain.Play;

namespace Stjaerspil.Portal.UnitTests;

public class PlayTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("hjerte", true)]
    [InlineData("blomst", true)]
    [InlineData("vand:mark-3", true)]
    [InlineData("bod:plads-2:aeble", true)]
    [InlineData("a", true)]
    [InlineData("", false)]
    [InlineData("Hjerte", false)]
    [InlineData("hej med dig", false)]
    [InlineData("æble", false)]
    [InlineData(":vand", false)]
    [InlineData("vand:", false)]
    [InlineData("vand::mark", false)]
    [InlineData("-vand", false)]
    [InlineData("vand-:mark", false)]
    [InlineData(null, false)]
    public void Greeting_codes_are_fixed_words_without_free_text(string? code, bool valid) =>
        Assert.Equal(valid, Greeting.IsValidCode(code));

    [Fact]
    public void Greeting_code_is_at_most_32_characters()
    {
        Assert.True(Greeting.IsValidCode(new string('a', 32)));
        Assert.False(Greeting.IsValidCode(new string('a', 33)));
    }

    [Theory]
    [InlineData("hjerte", "hjerte")]
    [InlineData("vand:mark-3", "vand")]
    [InlineData("bod:plads-2:aeble", "bod")]
    public void Greeting_kind_is_the_part_before_the_first_colon(string code, string kind)
    {
        Assert.Equal(kind, Greeting.KindOf(code));
        Assert.Equal(kind, new Greeting("gaard", Guid.NewGuid(), Guid.NewGuid(), code, Now).Kind);
    }

    [Fact]
    public void Greeting_rejects_invalid_code_and_game() 
    {
        Assert.Throws<ArgumentException>(() => new Greeting("gaard", Guid.NewGuid(), Guid.NewGuid(), "Hej!", Now));
        Assert.Throws<ArgumentException>(() => new Greeting("Gård", Guid.NewGuid(), Guid.NewGuid(), "hjerte", Now));
    }

    [Fact]
    public void The_day_changes_at_midnight_in_denmark()
    {
        // 22:30 UTC om vinteren er 23:30 i Danmark; 23:30 UTC er 00:30 næste dag.
        Assert.Equal(new DateOnly(2026, 12, 8), DanishDay.Of(new DateTimeOffset(2026, 12, 8, 22, 30, 0, TimeSpan.Zero)));
        Assert.Equal(new DateOnly(2026, 12, 9), DanishDay.Of(new DateTimeOffset(2026, 12, 8, 23, 30, 0, TimeSpan.Zero)));
        // Om sommeren er Danmark to timer foran UTC.
        Assert.Equal(new DateOnly(2026, 7, 2), DanishDay.Of(new DateTimeOffset(2026, 7, 1, 22, 30, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void Saved_state_counts_versions_and_limits_size()
    {
        var state = new SavedState("gaard", Guid.NewGuid(), "gaard", "{}", Now);
        Assert.Equal(1, state.Version);
        state.Change("{\"a\":1}", Now.AddMinutes(1));
        Assert.Equal(2, state.Version);
        Assert.Equal(Now.AddMinutes(1), state.UpdatedAt);
        Assert.Throws<ArgumentException>(() => state.Change(new string('x', SavedState.MaxDataBytes + 1), Now));
        Assert.Throws<ArgumentException>(() => state.Change("", Now));
        Assert.Throws<ArgumentException>(() => new SavedState("gaard", Guid.NewGuid(), "Min Gård", "{}", Now));
        Assert.Equal(2, state.Version);
    }

    [Fact]
    public void Showcase_allows_60_saves_a_danish_day()
    {
        var showcase = new Showcase("gaard", Guid.NewGuid(), Now);
        for (var i = 0; i < Showcase.MaxUpdatesPerDay; i++)
            Assert.True(showcase.TryChange($"{i}", null, Now.AddMinutes(i)));
        Assert.False(showcase.TryChange("99", null, Now.AddHours(2)));
        Assert.Equal("59", showcase.Data);
        Assert.True(showcase.TryChange("100", null, Now.AddDays(1)));
        Assert.Equal(1, showcase.UpdatesToday);
        Assert.Throws<ArgumentException>(() => showcase.TryChange(new string('x', Showcase.MaxDataBytes + 1), null, Now.AddDays(1)));
    }

    [Fact]
    public void Hiding_a_showcase_survives_a_new_save()
    {
        var showcase = new Showcase("gaard", Guid.NewGuid(), Now);
        showcase.Hide(Now);
        showcase.TryChange("{}", null, Now.AddMinutes(1));
        Assert.Equal(Now, showcase.HiddenAt);
        showcase.Unhide();
        Assert.Null(showcase.HiddenAt);
    }

    [Fact]
    public void A_score_keeps_only_the_best_round()
    {
        var score = new Score("hole", Guid.NewGuid(), 100, Now);
        Assert.False(score.Submit(50, Now.AddMinutes(1)));
        Assert.Equal(100, score.Points);
        Assert.Equal(Now, score.AchievedAt);
        Assert.True(score.Submit(150, Now.AddMinutes(2)));
        Assert.Equal(150, score.Points);
        Assert.Equal(Now.AddMinutes(2), score.AchievedAt);
        Assert.Equal(3, score.Rounds);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(Score.MaxPoints + 1)]
    public void A_score_must_be_between_0_and_the_cap(long points)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Score("hole", Guid.NewGuid(), points, Now));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Score("hole", Guid.NewGuid(), 1, Now).Submit(points, Now));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(GameRound.MaxLevel + 1)]
    public void A_score_and_a_round_need_a_valid_level(int level)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Score("hole", Guid.NewGuid(), 1, Now, level));
        Assert.False(GameRound.IsValidLevel(level));
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("bronze", true)]
    [InlineData("regnbue", true)]
    [InlineData("Bronze", false)]
    [InlineData("guld med tekst", false)]
    [InlineData("abcdefghijklmnopq", false)]
    public void A_trophy_is_a_short_lowercase_key(string? trophy, bool valid) =>
        Assert.Equal(valid, GameRound.IsValidTrophy(trophy));

    [Fact]
    public void Percentile_picks_the_nearest_rank()
    {
        long[] none = [];
        Assert.Equal(0, Application.Play.RoundService.Percentile(none, 0.5));
        long[] one = [7];
        Assert.Equal(7, Application.Play.RoundService.Percentile(one, 0.9));
        var ten = Enumerable.Range(1, 10).Select(i => (long)i * 100).ToList();
        Assert.Equal(500, Application.Play.RoundService.Percentile(ten, 0.5));
        Assert.Equal(900, Application.Play.RoundService.Percentile(ten, 0.9));
        Assert.Equal(1000, Application.Play.RoundService.Percentile(ten, 1));
    }
}

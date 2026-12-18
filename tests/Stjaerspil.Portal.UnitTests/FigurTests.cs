using System.Text.Json;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Domain.Login;
using Stjaerspil.Portal.Web.Figurer;

namespace Stjaerspil.Portal.UnitTests;

public class FigurTests
{
    [Theory]
    [InlineData("fox", "fox-0-0-0-0")]
    [InlineData("robot", "robot-0-0-0-0")]
    [InlineData("fox-2-1-0-5", "fox-2-1-0-5")]
    [InlineData("tiger-7-11-7-7", "tiger-7-11-7-7")]
    public void Valid_keys_parse_to_one_canonical_key(string key, string canonical)
    {
        Assert.True(Figur.TryParse(key, out var f));
        Assert.Equal(canonical, f.Noegle);
        Assert.True(Figur.TryParse(f.Noegle, out var igen));
        Assert.Equal(f, igen);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ukendt")]
    [InlineData("Fox")]
    [InlineData("fox-0-0-0")]
    [InlineData("fox-0-0-0-0-0")]
    [InlineData("fox-8-0-0-0")]
    [InlineData("fox-0-12-0-0")]
    [InlineData("fox-0-0-8-0")]
    [InlineData("fox-0-0-0-8")]
    [InlineData("fox-01-0-0-0")]
    [InlineData("fox--1-0-0-0")]
    [InlineData("fox-a-0-0-0")]
    [InlineData("fox-0-0-0-0.svg")]
    public void Invalid_keys_are_rejected(string? key)
    {
        Assert.False(Figur.TryParse(key, out _));
        Assert.False(Avatars.IsValid(key));
    }

    [Fact]
    public void Old_emoji_keys_still_work()
    {
        foreach (var gammel in new[] { "fox", "bear", "cat", "dog", "rabbit", "frog", "owl", "lion", "panda", "unicorn", "dragon", "robot" })
        {
            Assert.True(Avatars.IsValid(gammel));
            Assert.Equal(gammel, Avatars.Get(gammel).Key);
        }
    }

    [Fact]
    public void Every_key_fits_the_database_column()
    {
        var laengste = Avatars.All.Max(a => a.Key.Length) + "-7-11-7-7".Length;
        Assert.True(laengste <= 32);
    }

    [Fact]
    public void Random_figure_is_valid()
    {
        var random = new Random(1);
        for (var i = 0; i < 200; i++)
            Assert.True(Figur.TryParse(Figur.Tilfaeldig(random).Noegle, out _));
    }

    [Fact]
    public void Profile_stores_the_canonical_key()
    {
        var now = new DateTimeOffset(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);
        var account = new Account(PhoneNumber.Parse("41000009"), now);
        Assert.Equal("owl-0-0-0-0", account.AddProfile("Ida", "owl", null, false, now).Avatar);
        Assert.Equal("seal-3-2-1-4", account.AddProfile("Bo", "seal-3-2-1-4", null, false, now).Avatar);
    }

    [Fact]
    public void Url_points_at_the_canonical_figure()
    {
        Assert.Equal("/figur/fox-0-0-0-0.svg", Avatars.Url("fox"));
        Assert.Equal("/figur/cow-1-2-3-4.svg", Avatars.Url("cow-1-2-3-4"));
        Assert.Equal("/figur/fox-0-0-0-0.svg", Avatars.Url("ukendt"));
    }

    /// <summary>figur-eksempler.json skrives af tools/figur/skriv.mjs: portalen skal tegne præcis som tegnekoden.</summary>
    [Fact]
    public void Portal_draws_exactly_like_the_drawing_code()
    {
        var eksempler = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText("figur-eksempler.json"))!;
        var tegner = new FigurTegner();
        Assert.NotEmpty(eksempler);
        foreach (var (noegle, svg) in eksempler)
        {
            Assert.True(Figur.TryParse(noegle, out var f));
            Assert.Equal(svg, tegner.Tegn(f));
        }
    }

    [Fact]
    public void Every_animal_and_part_can_be_drawn()
    {
        var tegner = new FigurTegner();
        for (var d = 0; d < Figur.AntalDyr; d++)
        for (var fa = 0; fa < Figur.AntalFarver; fa++)
        {
            var svg = tegner.Tegn(new Figur(d, fa, (d + fa) % Figur.AntalHovedpynt, fa % Figur.AntalTing, d % Figur.AntalBaggrunde));
            Assert.StartsWith("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 200 200\">", svg);
            Assert.EndsWith("</svg>", svg);
            Assert.DoesNotContain("{", svg);
            Assert.DoesNotContain("undefined", svg);
        }
    }
}

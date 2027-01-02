using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Stjaerspil.Portal.Web.Api;
using Stjaerspil.Portal.Web.Developer;

namespace Stjaerspil.Portal.IntegrationTests;

public class AlleSpilTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_game_made_from_a_drawing_shows_the_idea_and_the_drawing()
    {
        var app = factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("FrontPage:Games:0:Place", "oeen");
            b.UseSetting("FrontPage:Games:0:Name", "Dinokamp");
            b.UseSetting("FrontPage:Games:0:Url", "/spil/dinokamp/");
            b.UseSetting("FrontPage:Games:0:IdeaBy", "Testbarn");
        });
        var client = app.CreateClient();

        Assert.Contains("tegning: Testbarn", await client.GetStringAsync("/alle-spil", Ct));

        var html = await client.GetStringAsync("/alle-spil/dinokamp", Ct);
        Assert.Contains("data-testid=\"ide\"", html);
        Assert.Contains("<strong>Testbarn</strong>", html);
        Assert.Contains("src=\"/img/spil/dinos-tegning.jpg\"", html);
        var image = await client.GetAsync("/img/spil/dinos-tegning.jpg", Ct);
        Assert.Equal("image/jpeg", image.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Pet_salon_has_a_page_with_its_music_and_credits_the_original()
    {
        var app = factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("FrontPage:Games:0:Place", "engsoeen");
            b.UseSetting("FrontPage:Games:0:Name", "Dyrefrisøren");
            b.UseSetting("FrontPage:Games:0:Url", "/spil/dyrefrisoeren/");
        });
        var client = app.CreateClient();

        Assert.Contains("href=\"/alle-spil/dyrefrisoeren\"", await client.GetStringAsync("/alle-spil", Ct));

        var html = await client.GetStringAsync("/alle-spil/dyrefrisoeren", Ct);
        Assert.Contains("src=\"/img/spil/pet-salon-1.jpg\"", html);
        Assert.Contains("Inspireret af <strong>Toca Hair Salon fra Toca Boca</strong>", html);
        Assert.Contains("<audio controls preload=\"none\" src=\"/musik/pet-salon/bossa-nova.mp3\"", html);
        Assert.Contains("href=\"/spil/dyrefrisoeren/\"", html);
    }

    [Fact]
    public async Task Stjaer_mine_has_a_page_with_its_music_and_credits_the_original()
    {
        var app = factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("FrontPage:Games:0:Place", "minen");
            b.UseSetting("FrontPage:Games:0:Name", "Stjær Mine");
            b.UseSetting("FrontPage:Games:0:Url", "/spil/mine/");
        });
        var client = app.CreateClient();

        var overview = await client.GetStringAsync("/alle-spil", Ct);
        Assert.Contains("href=\"/alle-spil/mine\"", overview);
        Assert.Contains("src=\"/img/spil/deep-5.jpg\"", overview);

        var html = await client.GetStringAsync("/alle-spil/mine", Ct);
        Assert.Contains("src=\"/img/spil/deep-1.jpg\"", html);
        Assert.Contains("Inspireret af <strong>Idle Miner Tycoon fra Kolibri Games</strong>", html);
        Assert.Contains("<audio controls preload=\"none\" src=\"/musik/deep/marimba.mp3\"", html);
        Assert.Equal(System.Net.HttpStatusCode.OK, (await client.GetAsync("/musik/deep/kalimba.mp3", Ct)).StatusCode);
    }

    [Fact]
    public async Task Stjaer_tivoli_has_a_page_with_its_music_and_credits_the_original()
    {
        var app = factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("FrontPage:Games:0:Place", "tivoli");
            b.UseSetting("FrontPage:Games:0:Name", "Stjær Tivoli");
            b.UseSetting("FrontPage:Games:0:Url", "/spil/tivoli/");
        });
        var client = app.CreateClient();

        var html = await client.GetStringAsync("/alle-spil/tivoli", Ct);
        Assert.Contains("src=\"/img/spil/coaster-1.jpg\"", html);
        Assert.Contains("Inspireret af <strong>RollerCoaster Tycoon af Chris Sawyer</strong>", html);
        Assert.Contains("<audio controls preload=\"none\" src=\"/musik/coaster/karrusel.mp3\"", html);
        foreach (var file in new[] { "musik/coaster/karrusel.mp3", "musik/coaster/surf.mp3", "musik/coaster/ragtime.mp3", "img/spil/coaster-5.jpg" })
            Assert.Equal(System.Net.HttpStatusCode.OK, (await client.GetAsync($"/{file}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Dinomuseet_has_a_page_with_its_music()
    {
        var app = factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("FrontPage:Games:0:Place", "spejderhytten");
            b.UseSetting("FrontPage:Games:0:Name", "Dinomuseet");
            b.UseSetting("FrontPage:Games:0:Url", "/spil/dinomuseet/");
        });
        var client = app.CreateClient();

        var html = await client.GetStringAsync("/alle-spil/dinomuseet", Ct);
        Assert.Contains("src=\"/img/spil/museum-1.jpg\"", html);
        Assert.Contains("<audio controls preload=\"none\" src=\"/musik/dino-museum/celeste-og-fagot.mp3\"", html);
        foreach (var file in new[] { "musik/dino-museum/celeste-og-fagot.mp3", "musik/dino-museum/harpe-og-horn.mp3", "musik/dino-museum/marimba-knogler.mp3", "musik/dino-museum/spilledaase-og-klarinet.mp3", "musik/dino-museum/harpe-og-vibrafon.mp3", "img/spil/museum-6.jpg" })
            Assert.Equal(System.Net.HttpStatusCode.OK, (await client.GetAsync($"/{file}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Menu_on_the_front_page_links_to_all_games()
    {
        var html = await factory.CreateClient().GetStringAsync("/", Ct);

        Assert.Contains("href=\"/alle-spil\"", html);
    }

    [Fact]
    public async Task All_games_shows_a_card_per_game_on_the_map_with_the_newest_first()
    {
        var app = factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("FrontPage:Games:0:Place", "kirken");
            b.UseSetting("FrontPage:Games:0:Name", "Klokkeringeren");
            b.UseSetting("FrontPage:Games:0:Url", "/spil/mini/klokkeringeren/");
            b.UseSetting("FrontPage:Games:1:Place", "bondegaarden");
            b.UseSetting("FrontPage:Games:1:Name", "Gård");
            b.UseSetting("FrontPage:Games:1:Url", "/spil/bondegaarden/");
        });
        var client = app.CreateClient();

        var html = await client.GetStringAsync("/alle-spil", Ct);

        Assert.Contains("Alle spil</h1>", html);
        Assert.True(html.IndexOf("Bondegården", StringComparison.Ordinal) < html.IndexOf("Klokkeringeren", StringComparison.Ordinal));
        Assert.Contains("data-testid=\"nyhed\"", html);
        Assert.Contains("href=\"/spil/bondegaarden/\"", html);
        Assert.Contains("src=\"/img/spil/gaard-1.jpg\"", html);
        Assert.Contains("/js/alle-spil.", html);
        Assert.DoesNotContain("Age Of Stjær", html); // ikke på kortet her
        // Menuen peger ikke på siden, man står på.
        Assert.DoesNotContain("href=\"/alle-spil\"", html);
        Assert.DoesNotContain("<script>", html);
        Assert.DoesNotContain(" style=\"", html);

        var image = await client.GetAsync("/img/spil/gaard-1.jpg", Ct);
        Assert.Equal(HttpStatusCode.OK, image.StatusCode);
        Assert.Equal("image/jpeg", image.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Upcoming_games_are_only_shown_in_developer_mode_and_only_link_to_games_that_can_be_tried()
    {
        var app = factory.WithWebHostBuilder(b => b.UseSetting("DeveloperMode:Code", "0000"));
        var client = app.CreateClient();
        const string sectionUrl = "/alle-spil?handler=undervejs";

        var page = await client.GetStringAsync("/alle-spil", Ct);
        Assert.DoesNotContain("Undervejs", page);
        Assert.DoesNotContain("Stjær Rundt", page);

        async Task<(string Html, string? Key)> SectionAsync(string? key)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, sectionUrl);
            if (key is not null) request.Headers.Add(DeveloperApi.KeyHeader, key);
            var response = await client.SendAsync(request, Ct);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.True(response.Headers.CacheControl!.NoStore);
            return (await response.Content.ReadAsStringAsync(Ct), response.Headers.TryGetValues(DeveloperApi.KeyHeader, out var v) ? v.Single() : null);
        }

        Assert.Equal(("", null), await SectionAsync(null));
        Assert.Equal(("", null), await SectionAsync("forkert"));

        app.Services.GetRequiredService<DeveloperMode>().Start("test", "0000", out var key);
        var (html, renewed) = await SectionAsync(key);
        Assert.NotNull(renewed);
        Assert.StartsWith("<section", html.TrimStart());
        Assert.Contains("Undervejs</h2>", html);
        foreach (var game in DeveloperGames.All) Assert.Contains($"href=\"{game.Url}\"", html);
        Assert.Contains("aria-label=\"Prøv Stak op!\"", html);
        // Spil uden egen side krediterer det originale spil på kortet.
        Assert.Contains("Inspireret af Burger Please! fra Supercent</p>", html);
        Assert.Contains("Stjær Rundt", html);
        Assert.Contains("Kommer snart", html);
        Assert.DoesNotContain("href=\"/spil/matador/\"", html);
    }

    [Fact]
    public async Task Without_a_developer_code_the_section_does_not_exist() =>
        Assert.Equal(HttpStatusCode.NotFound, (await factory.CreateClient().GetAsync("/alle-spil?handler=undervejs", Ct)).StatusCode);

    [Fact]
    public async Task Each_game_has_a_page_with_title_image_details_and_music()
    {
        var app = factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("FrontPage:Games:0:Place", "bondegaarden");
            b.UseSetting("FrontPage:Games:0:Name", "Gård");
            b.UseSetting("FrontPage:Games:0:Url", "/spil/bondegaarden/");
        });
        var client = app.CreateClient();

        var oversigt = await client.GetStringAsync("/alle-spil", Ct);
        Assert.Contains("href=\"/alle-spil/bondegaarden\"", oversigt);

        var html = await client.GetStringAsync("/alle-spil/bondegaarden", Ct);
        Assert.Contains("Bondegården</h1>", html);
        Assert.Contains("src=\"/img/spil/gaard-1.jpg\"", html);
        Assert.Contains("<table>", html);
        Assert.Contains("Lirekassemanden", html);
        Assert.Contains("Inspireret af <strong>Hay Day fra Supercell og FarmVille fra Zynga</strong>. Tak for idéen!</p>", html);
        // Et barns alder må aldrig stå på en offentlig side
        Assert.Contains("indtalt af et barn, ", html);
        Assert.Contains("<audio controls preload=\"none\" src=\"/musik/gaard/gaarden.mp3\"", html);
        Assert.Contains("href=\"/spil/bondegaarden/\"", html);
        Assert.DoesNotContain("<script>", html);
        Assert.DoesNotContain(" style=\"", html);

        var mp3 = await client.GetAsync("/musik/gaard/gaarden.mp3", HttpCompletionOption.ResponseHeadersRead, Ct);
        Assert.Equal(HttpStatusCode.OK, mp3.StatusCode);
        Assert.Equal("audio/mpeg", mp3.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Dj_stjaer_has_a_page_with_every_track_of_each_theme()
    {
        var app = factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("FrontPage:Games:0:Place", "spejderhytten");
            b.UseSetting("FrontPage:Games:0:Name", "DJ Stjær");
            b.UseSetting("FrontPage:Games:0:Url", "/spil/dj/");
            b.UseSetting("FrontPage:Games:1:Place", "bondegaarden");
            b.UseSetting("FrontPage:Games:1:Name", "Gård");
            b.UseSetting("FrontPage:Games:1:Url", "/spil/bondegaarden/");
        });
        var client = app.CreateClient();

        var oversigt = await client.GetStringAsync("/alle-spil", Ct);
        Assert.Contains("href=\"/alle-spil/dj\"", oversigt);
        Assert.Contains("src=\"/img/spil/dj-1.jpg\"", oversigt);
        // Det nyeste spil står først.
        Assert.True(oversigt.IndexOf("DJ Stjær", StringComparison.Ordinal) < oversigt.IndexOf("Bondegården", StringComparison.Ordinal));

        var html = await client.GetStringAsync("/alle-spil/dj", Ct);
        Assert.Contains("DJ Stjær</h1>", html);
        Assert.DoesNotContain("data-testid=\"inspireret\"", html);
        Assert.Contains("<table>", html);
        Assert.Contains("href=\"/spil/dj/\"", html);
        Assert.Equal(9, System.Text.RegularExpressions.Regex.Matches(html, "<audio controls preload=\"none\" src=\"/musik/dj/disco-[a-z]+\\.mp3\"").Count);
        Assert.Equal(9, System.Text.RegularExpressions.Regex.Matches(html, "<audio controls preload=\"none\" src=\"/musik/dj/jungle-[a-z]+\\.mp3\"").Count);
        Assert.Contains("Panfløjte", html);

        var mp3 = await client.GetAsync("/musik/dj/jungle-alle.mp3", HttpCompletionOption.ResponseHeadersRead, Ct);
        Assert.Equal(HttpStatusCode.OK, mp3.StatusCode);
        Assert.Equal("audio/mpeg", mp3.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Grand_prix_has_a_page_that_credits_the_original_games()
    {
        var app = factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("FrontPage:Games:0:Place", "racerbanen");
            b.UseSetting("FrontPage:Games:0:Name", "Stjær Grand Prix");
            b.UseSetting("FrontPage:Games:0:Url", "/spil/grand-prix/");
        });
        var client = app.CreateClient();

        Assert.Contains("href=\"/alle-spil/grand-prix\"", await client.GetStringAsync("/alle-spil", Ct));

        var html = await client.GetStringAsync("/alle-spil/grand-prix", Ct);
        Assert.Contains("Stjær Grand Prix</h1>", html);
        Assert.Contains("Inspireret af <strong>Mario Kart fra Nintendo og Micro Machines fra Codemasters</strong>", html);
        Assert.Contains("<table>", html);
        Assert.Contains("href=\"/spil/grand-prix/\"", html);
        Assert.Contains("<audio controls preload=\"none\" src=\"/musik/grandprix/surf.mp3\"", html);
    }

    [Fact]
    public async Task Mini_games_have_one_card_that_leads_to_a_page_with_links_to_each_game()
    {
        var app = factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("FrontPage:Games:0:Place", "kirken");
            b.UseSetting("FrontPage:Games:0:Name", "Klokkeringeren");
            b.UseSetting("FrontPage:Games:0:Url", "/spil/mini/klokkeringeren/");
            b.UseSetting("FrontPage:Games:1:Place", "soeen");
            b.UseSetting("FrontPage:Games:1:Name", "Fiskeren");
            b.UseSetting("FrontPage:Games:1:Url", "/spil/mini/fiskeren/");
        });
        var client = app.CreateClient();

        var oversigt = await client.GetStringAsync("/alle-spil", Ct);
        Assert.Contains("href=\"/alle-spil/mini\" aria-label=\"Se alle minispil\"", oversigt);
        Assert.Contains("src=\"/img/spil/kirken-1.jpg\"", oversigt);
        Assert.Contains("src=\"/img/spil/soeen-1.jpg\"", oversigt);
        Assert.DoesNotContain("href=\"/spil/mini/", oversigt);

        var html = await client.GetStringAsync("/alle-spil/mini", Ct);
        Assert.Contains("Minispil</h1>", html);
        Assert.Contains("href=\"/spil/mini/klokkeringeren/\"", html);
        Assert.Contains("href=\"/alle-spil/mini/klokkeringeren\"", html);
        Assert.Contains("href=\"/spil/mini/fiskeren/\"", html);
        Assert.Contains("href=\"/alle-spil/mini/fiskeren\"", html);

        // Spillets egen side fører tilbage til minispillene.
        Assert.Contains("href=\"/alle-spil/mini\"", await client.GetStringAsync("/alle-spil/mini/fiskeren", Ct));
    }

    [Theory]
    [InlineData("/alle-spil/mini")]          // ingen små spil på kortet her
    [InlineData("/alle-spil/aoe2")]          // ikke på kortet her
    [InlineData("/alle-spil/findes-ikke")]
    [InlineData("/alle-spil/..%2Fprivatliv")]
    public async Task Games_not_on_the_map_have_no_page(string url)
    {
        var response = await factory.CreateClient().GetAsync(url, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

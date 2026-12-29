using System.Net;
using Microsoft.AspNetCore.Hosting;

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
    public async Task Menu_on_the_front_page_links_to_all_games()
    {
        var html = await factory.CreateClient().GetStringAsync("/", Ct);

        Assert.Contains("href=\"/alle-spil\"", html);
    }

    [Fact]
    public async Task All_games_shows_a_card_per_game_on_the_map_with_the_news_first()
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
    public async Task Upcoming_games_have_their_own_section_below_the_games_and_only_link_to_games_that_can_be_tried()
    {
        var html = await factory.CreateClient().GetStringAsync("/alle-spil", Ct);

        var start = html.IndexOf("data-testid=\"undervejs\"", StringComparison.Ordinal);
        Assert.True(start > html.IndexOf("data-testid=\"alle-spil\"", StringComparison.Ordinal));
        var section = html[start..];
        Assert.Contains("Undervejs</h2>", section);
        Assert.Contains("href=\"/spil/expressen/\" aria-label=\"Prøv Stjær Expressen\"", section);
        Assert.Contains("href=\"/spil/fabrikken/\" aria-label=\"Prøv Stjærfabrikken\"", section);
        Assert.Contains("Stjær Rundt", section);
        Assert.Contains("Kommer snart", section);
        // Spil uden egen side krediterer det originale spil på kortet.
        Assert.Contains("Inspireret af Guldkorn Expressen fra SilverRock Productions</p>", section);
        Assert.DoesNotContain("href=\"/spil/matador/\"", html);
    }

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
        Assert.Contains("Inspireret af <strong>Hay Day fra Supercell og FarmVille fra Zynga</strong>", html);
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

using Microsoft.AspNetCore.Hosting;
using Microsoft.Playwright;

namespace Stjaerspil.Portal.BrowserTests;

/// <summary>Portalen med to spil på kortet (i Hallen og Remisen), som peger på en lokal side.</summary>
public sealed class MapFixture : BrowserFixture
{
    protected override void ConfigurePortal(IWebHostBuilder builder)
    {
        builder.UseSetting("FrontPage:Games:0:Place", "hallen");
        builder.UseSetting("FrontPage:Games:0:Name", "Testspil");
        builder.UseSetting("FrontPage:Games:0:Url", "/privatliv");
        // Herfra kan kortet trækkes så langt, at ikonet er helt ude af skærmen
        builder.UseSetting("FrontPage:Games:1:Place", "remisen");
        builder.UseSetting("FrontPage:Games:1:Name", "Togspil");
        builder.UseSetting("FrontPage:Games:1:Url", "/privatliv");
    }
}

/// <summary>Forsidens kort i en rigtig browser i telefon- og iPad-størrelse.</summary>
public class FrontPageMapTests(MapFixture fx) : IClassFixture<MapFixture>
{
    public static TheoryData<string> Devices => new() { "iPhone 13", "iPad (gen 7)", "iPad (gen 7) landscape" };

    private async Task<(IBrowserContext Context, IPage Page, List<string> Errors)> OpenAsync(string device, bool reducedMotion)
    {
        // Kopi: Devices giver den samme instans hver gang, så ændringer ville smitte af på andre tests.
        var options = new BrowserNewContextOptions(fx.Playwright.Devices[device])
        {
            ReducedMotion = reducedMotion ? ReducedMotion.Reduce : ReducedMotion.NoPreference,
        };
        var context = await fx.Browser.NewContextAsync(options);
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        // ERR_NETWORK_CHANGED kommer fra CI-maskinen, når Docker ændrer netværket under testen (som i AlleSpilTests).
        page.Console += (_, m) => { if (m.Type == "error" && !m.Text.Contains("ERR_NETWORK_CHANGED")) errors.Add(m.Text); };
        page.PageError += (_, e) => errors.Add(e);
        page.Response += (_, r) => { if (r.Status >= 400) errors.Add($"{r.Status} {r.Url}"); };
        await page.GotoAsync(fx.BaseUrl + "/");
        return (context, page, errors);
    }

    /// <summary>En finger trækker kortet fra midten op mod venstre og slipper i fart. Svarer med udsnittet, lige før fingeren slipper.</summary>
    private const string Svirp = """
        async () => {
          const kort = document.getElementById('kort'), x = innerWidth / 2, y = innerHeight / 2;
          const send = (navn, n) => kort.dispatchEvent(new PointerEvent(navn, { pointerId: 7, isPrimary: true, bubbles: true, clientX: x - n * 30, clientY: y - n * 12 }));
          send('pointerdown', 0);
          for (let n = 1; n <= 6; n++) { await new Promise(f => setTimeout(f, 12)); send('pointermove', n); }
          const sluppet = stjaerKort.udsnit();
          send('pointerup', 6);
          return sluppet;
        }
        """;

    private static Task KlarAsync(IPage page) => Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-kort", "klar");

    private static async Task<(float X, float Y)> PunktAsync(IPage page, string js)
    {
        var p = await page.EvaluateAsync<float[]>($"() => {{ const p = {js}; return [p.x, p.y]; }}");
        return (p[0], p[1]);
    }

    /// <summary>Flytter kortet, så stedet er midt på skærmen, og trykker på det med en finger.</summary>
    private static async Task TapAsync(IPage page, string place)
    {
        await page.EvaluateAsync("id => stjaerKort.seSted(id)", place);
        var (x, y) = await PunktAsync(page, $"stjaerKort.punkt('{place}')");
        await page.Touchscreen.TapAsync(x, y);
    }

    [Theory]
    [MemberData(nameof(Devices))]
    public async Task Map_shows_all_places_and_tapping_a_game_opens_it(string device)
    {
        var (context, page, errors) = await OpenAsync(device, reducedMotion: true);
        await using var _ = context;
        var html = page.Locator("html");
        var steder = page.Locator("#kort-steder");

        await Assertions.Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Stjær Spillet" })).ToBeVisibleAsync();
        await KlarAsync(page);
        await Assertions.Expect(steder.Locator("[data-id]")).ToHaveCountAsync(39);
        // Menuen øverst til højre: åbner ved tryk, og lukker igen ved tryk udenfor uden at ramme kortet.
        var om = page.GetByRole(AriaRole.Link, new() { Name = "Om.." });
        await Assertions.Expect(om).ToBeHiddenAsync();
        await page.GetByTestId("menu").TapAsync();
        await Assertions.Expect(om).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByRole(AriaRole.Link, new() { Name = "Log ind" })).ToBeVisibleAsync();
        await Assertions.Expect(om).ToHaveAttributeAsync("href", "/privatliv");
        Assert.True(await page.EvaluateAsync<bool>("() => { const r = document.querySelector('.menu-panel').getBoundingClientRect(); return r.left >= 0 && r.right <= innerWidth && r.bottom <= innerHeight; }"));
        var size = page.ViewportSize!;
        await page.Touchscreen.TapAsync(size.Width / 2f, size.Height * 0.75f);
        await Assertions.Expect(om).ToBeHiddenAsync();
        Assert.Null(await page.EvaluateAsync<string?>("() => stjaerKort.egn()"));
        // Spillet fra konfigurationen er et link; de andre steder er knapper. Både gamle og nye steder er med.
        await Assertions.Expect(steder.Locator("a[data-id=hallen]")).ToHaveTextAsync("Testspil");
        await Assertions.Expect(steder.Locator("a[data-id=hallen]")).ToHaveAttributeAsync("href", new System.Text.RegularExpressions.Regex("/privatliv$"));
        await Assertions.Expect(steder.Locator("button[data-id=kirken]")).ToHaveTextAsync("Kirken");
        await Assertions.Expect(steder.Locator("button[data-id=borgen]")).ToHaveTextAsync("Borgen");
        await Assertions.Expect(steder.Locator("button[data-id=gamleskole]")).ToHaveTextAsync("Den gamle skole");
        await Assertions.Expect(steder.Locator("button[data-id=racerbanen]")).ToHaveTextAsync("Racerbanen");
        await Assertions.Expect(steder.Locator("button[data-id=tivoli]")).ToHaveTextAsync("Tivoli");
        await Assertions.Expect(steder.Locator("button[data-id=skibet]")).ToHaveTextAsync("Sørøverskibet");
        // Kortet fylder skærmen, og siden kan ikke rulle. På oversigten er der ingen knap til at zoome ud.
        Assert.True(await page.EvaluateAsync<bool>("() => { const r = document.getElementById('kort').getBoundingClientRect(); return r.width === innerWidth && r.height === innerHeight && document.documentElement.scrollHeight <= innerHeight; }"));
        var ud = page.GetByTestId("kort-ud");
        await Assertions.Expect(ud).ToBeHiddenAsync();

        // Et tryk på oversigten zoomer ind på egnen og starter ikke et spil. Knappen zoomer ud igen.
        foreach (var (egn, sted) in new[] { ("tivoli", "pariserhjulet"), ("bjerg", "minen"), ("havn", "badeland"), ("station", "stationen"), ("land", "moellen"), ("by", "kirken") })
        {
            var (ex, ey) = await PunktAsync(page, $"stjaerKort.punkt('{sted}')");
            await page.Touchscreen.TapAsync(ex, ey);
            Assert.Equal(egn, await page.EvaluateAsync<string?>("() => stjaerKort.egn()"));
            await Assertions.Expect(html).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("kort-zoomet"));
            await Assertions.Expect(html).Not.ToHaveAttributeAsync("data-kort-boble", new System.Text.RegularExpressions.Regex(".+"));
            await Assertions.Expect(ud).ToBeVisibleAsync();
            var knap = await ud.BoundingBoxAsync();
            Assert.True(knap!.Width >= 64 && knap.Height >= 64);
            await ud.TapAsync();
            Assert.Null(await page.EvaluateAsync<string?>("() => stjaerKort.egn()"));
        }
        Assert.EndsWith("/", page.Url);

        // Inde på egnen: et sted uden spil hopper bare og viser sin boble.
        await TapAsync(page, "kirken");
        await Assertions.Expect(html).ToHaveAttributeAsync("data-kort-boble", "kirken");
        Assert.EndsWith("/", page.Url);
        // Det kan de andre steder også, både i og uden for byen.
        foreach (var sted in new[] { "bondegaarden", "racerbanen", "minen", "fyrtaarnet", "fabrikken", "haven", "skibet" })
        {
            await TapAsync(page, sted);
            await Assertions.Expect(html).ToHaveAttributeAsync("data-kort-boble", sted);
        }
        Assert.EndsWith("/", page.Url);

        // Et sted med spil åbner spillet.
        await TapAsync(page, "hallen");
        await page.WaitForURLAsync("**/privatliv");

        Assert.Empty(errors);
    }

    [Theory]
    [MemberData(nameof(Devices))]
    public async Task Two_fingers_pinch_the_map_and_never_open_a_game(string device)
    {
        var (context, page, errors) = await OpenAsync(device, reducedMotion: true);
        await using var _ = context;
        await KlarAsync(page);
        var cdp = await context.NewCDPSessionAsync(page);
        Task Fingre(string type, params (float X, float Y)[] f) => cdp.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object>
        {
            ["type"] = type,
            ["touchPoints"] = f.Select((p, n) => new Dictionary<string, object> { ["x"] = p.X, ["y"] = p.Y, ["id"] = n }).ToArray(),
        });
        async Task KnibAsync(float x, float y, float fra, float til)
        {
            await Fingre("touchStart", (x - fra, y));
            await Fingre("touchStart", (x - fra, y), (x + fra, y));
            for (var n = 1; n <= 6; n++) { var d = fra + (til - fra) * n / 6; await Fingre("touchMove", (x - d, y), (x + d, y)); }
        }
        // Browseren sender fingrenes sidste bevægelse med næste billede, så vent på det.
        Task<double[]> Udsnit() => page.EvaluateAsync<double[]>("() => new Promise(f => requestAnimationFrame(() => requestAnimationFrame(() => f(stjaerKort.udsnit()))))");
        Task<string?> Egn() => page.EvaluateAsync<string?>("() => stjaerKort.egn()");

        // Knib ud over Hallen: den bliver mellem fingrene, og kortet er zoomet ind på dens egn.
        var hele = await Udsnit();
        var (x, y) = await PunktAsync(page, "stjaerKort.punkt('hallen')");
        await KnibAsync(x, y, 25, 100);
        var inde = await Udsnit();
        Assert.Equal(hele[2] / 4, inde[2], hele[2] * 0.02);
        var (x2, y2) = await PunktAsync(page, "stjaerKort.punkt('hallen')");
        Assert.True(Math.Abs(x2 - x) < 3 && Math.Abs(y2 - y) < 3, $"Hallen flyttede sig fra {x},{y} til {x2},{y2}");
        Assert.Equal("by", await Egn());

        // Slippes den ene finger, trækker den anden kortet videre uden et hop, og intet spil åbner.
        await cdp.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object> { ["type"] = "touchEnd", ["touchPoints"] = new[] { new { x = x + 100, y, id = 1 } } });
        Assert.Equal(inde, await Udsnit());
        await Fingre("touchMove", (x - 70, y));
        Assert.Equal(inde[2], (await Udsnit())[2]);
        Assert.NotEqual(inde[0], (await Udsnit())[0]);
        await Fingre("touchEnd");
        await Assertions.Expect(page.Locator("html")).Not.ToHaveAttributeAsync("data-kort-boble", new System.Text.RegularExpressions.Regex(".+"));
        await Assertions.Expect(page.GetByTestId("kort-ud")).ToBeVisibleAsync();

        // Der er en grænse for, hvor tæt på man kan komme, og helt ud giver oversigten.
        var midt = (X: page.ViewportSize!.Width / 2f, Y: page.ViewportSize.Height / 2f);
        await KnibAsync(midt.X, midt.Y, 16, 180);
        await Fingre("touchEnd");
        var taettest = (await Udsnit())[2];
        await KnibAsync(midt.X, midt.Y, 16, 180);
        await Fingre("touchEnd");
        Assert.Equal(taettest, (await Udsnit())[2], 0.01);
        for (var n = 0; n < 2; n++) { await KnibAsync(midt.X, midt.Y, 180, 16); await Fingre("touchEnd"); }
        Assert.Null(await Egn());
        Assert.Equal(hele, await Udsnit());
        await Assertions.Expect(page.GetByTestId("kort-ud")).ToBeHiddenAsync();

        // Et almindeligt tryk virker bagefter.
        await TapAsync(page, "hallen");
        await page.WaitForURLAsync("**/privatliv");
        Assert.Empty(errors);
    }

    /// <summary>Ikonet svarer, mens fingeren er nede. Trækkes kortet, åbner intet, og ikonet fjedrer tilbage.</summary>
    [Fact]
    public async Task Game_icon_answers_while_the_finger_is_down_and_a_drag_opens_nothing()
    {
        var (context, page, errors) = await OpenAsync("iPad (gen 7) landscape", reducedMotion: false);
        await using var _ = context;
        await KlarAsync(page);
        await page.EvaluateAsync("() => stjaerKort.seSted('hallen')");
        var (x, y) = await PunktAsync(page, "stjaerKort.punkt('hallen')");
        const string nede = "() => stjaerKort.ikoner().some(i => i.id === 'hallen' && i.ned)";

        await page.Mouse.MoveAsync(x, y);
        await page.Mouse.DownAsync();
        Assert.True(await page.EvaluateAsync<bool>(nede));
        await page.Mouse.MoveAsync(x + 60, y);
        await page.WaitForFunctionAsync("() => !stjaerKort.ikoner().some(i => i.ned)");
        await page.Mouse.UpAsync();
        await Assertions.Expect(page.Locator("html")).Not.ToHaveAttributeAsync("data-kort-boble", new System.Text.RegularExpressions.Regex(".+"));
        Assert.EndsWith("/", page.Url);

        // Af sig selv viser ikonet efter lidt tid, hvad spillet går ud på.
        await page.WaitForFunctionAsync("() => stjaerKort.ikoner().some(i => i.id === 'hallen' && i.gor)");
        Assert.Empty(errors);
    }

    /// <summary>Trækkes et trykket ikon helt ud af skærmen, er det ikke nede længere, og med mindre bevægelse tegnes kortet ikke igen og igen.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Pressed_icon_dragged_off_the_screen_is_released(bool reducedMotion)
    {
        var (context, page, errors) = await OpenAsync("iPad (gen 7) landscape", reducedMotion);
        await using var _ = context;
        await KlarAsync(page);
        await page.EvaluateAsync("() => stjaerKort.seSted('remisen')");
        await page.WaitForFunctionAsync("() => !stjaerKort.flyver()");
        var (x, y) = await PunktAsync(page, "stjaerKort.punkt('remisen')");

        // Ét langt ryk, så ikonet er væk, før det når at fjedre tilbage
        await page.Mouse.MoveAsync(x, y);
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync(x + 1500, y + 1500);
        await page.Mouse.UpAsync();
        var (x2, y2) = await PunktAsync(page, "stjaerKort.punkt('remisen')");
        Assert.True(x2 > page.ViewportSize!.Width + 200 || y2 > page.ViewportSize.Height + 300, $"Remisen er stadig på skærmen ({x2}, {y2})");

        await page.WaitForFunctionAsync("() => !stjaerKort.ikoner().some(i => i.ned)", null, new() { Timeout = 5000 });
        if (reducedMotion)
            Assert.True(await page.EvaluateAsync<bool>("""
                () => new Promise(svar => {
                  const bed = window.requestAnimationFrame, frist = performance.now() + 5000;
                  let sidst = performance.now();
                  window.requestAnimationFrame = f => { sidst = performance.now(); return bed(f); };
                  const se = setInterval(() => {
                    const nu = performance.now();
                    if (nu - sidst > 500 || nu > frist) { clearInterval(se); window.requestAnimationFrame = bed; svar(nu - sidst > 500); }
                  }, 50);
                })
                """), "Kortet tegnes stadig");
        Assert.Empty(errors);
    }

    /// <summary>
    /// Kortet flyver direkte mod egnen: midten af skærmen flytter sig i takt med zoomet hele vejen. Før blev den holdt på midten af øen, til kortet
    /// var zoomet et stykke ind, og først derefter gled den ud til egnen.
    /// </summary>
    [Theory]
    [MemberData(nameof(Devices))]
    public async Task Map_flies_straight_to_the_tapped_region_and_back(string device)
    {
        var (context, page, errors) = await OpenAsync(device, reducedMotion: false);
        await using var _ = context;
        await KlarAsync(page);

        foreach (var egn in new[] { "bjerg", "havn", "station" })
        {
            var skaevt = await page.EvaluateAsync<float[]>("""
                async egn => {
                  const kort = document.getElementById('kort'), p = stjaerKort.egnPunkt(egn);
                  const flyv = async start => {
                    const spor = [stjaerKort.udsnit()];
                    start();
                    if (!stjaerKort.flyver()) throw new Error('kortet flyver ikke');
                    while (stjaerKort.flyver()) { await new Promise(requestAnimationFrame); spor.push(stjaerKort.udsnit()); }
                    // Hvor langt midten er fra den lige vej, målt i skærmbredder
                    const [a, b] = [spor[0], spor.at(-1)], midt = u => [u[0] + u[2] / 2, u[1] + u[3] / 2];
                    if (spor.length < 5) throw new Error('for få billeder til at måle');
                    const vej = Math.hypot(midt(a)[0] - midt(b)[0], midt(a)[1] - midt(b)[1]);
                    if (vej < 100) throw new Error(`${egn}: egnen ligger midt på øen (${Math.round(vej)})`);
                    return Math.max(...spor.map(u => {
                      const del = (u[2] - a[2]) / (b[2] - a[2]);
                      return Math.hypot(...[0, 1].map(n => midt(u)[n] - midt(a)[n] - (midt(b)[n] - midt(a)[n]) * del)) / u[2];
                    }));
                  };
                  const tryk = () => { for (const navn of ['pointerdown', 'pointerup']) kort.dispatchEvent(new PointerEvent(navn, { pointerId: 7, isPrimary: true, bubbles: true, clientX: p.x, clientY: p.y })); };
                  return [await flyv(tryk), await flyv(() => stjaerKort.vis(null, false))];
                }
                """, egn);
            Assert.All(skaevt, v => Assert.True(v < 0.001, $"{egn}: midten er {v:P1} af skærmen fra den lige vej"));
        }
        Assert.Empty(errors);
    }

    /// <summary>Finger nede på hele øen viser, hvad trykket gør: egnen lyser, og dens ikoner løfter sig. Det andet tryk i et dobbelttryk sluges.</summary>
    [Fact]
    public async Task Region_lights_up_under_the_finger_and_a_double_tap_opens_nothing()
    {
        var (context, page, errors) = await OpenAsync("iPad (gen 7) landscape", reducedMotion: false);
        await using var _ = context;
        await KlarAsync(page);
        var (x, y) = await PunktAsync(page, "stjaerKort.punkt('hallen')");

        await page.Mouse.MoveAsync(x, y);
        await page.Mouse.DownAsync();
        Assert.Equal("by", await page.EvaluateAsync<string?>("() => stjaerKort.nedEgn()"));
        Assert.True(await page.EvaluateAsync<bool>("() => stjaerKort.ikoner().some(i => i.id === 'hallen' && i.loeftet)"));
        Assert.False(await page.EvaluateAsync<bool>("() => stjaerKort.ikoner().some(i => i.id === 'remisen' && i.loeftet)"));
        await page.Mouse.UpAsync();
        Assert.Null(await page.EvaluateAsync<string?>("() => stjaerKort.nedEgn()"));
        Assert.Equal("by", await page.EvaluateAsync<string?>("() => stjaerKort.egn()"));
        // Kortet flyver: fingeren rammer igen, dér hvor ikonet er på vej hen. Intet åbner. Trykket laves inde på siden, mens flyvningen
        // er helt ny, så en travl testmaskine ikke kommer for sent
        await page.EvaluateAsync("() => stjaerKort.vis(null)");
        Assert.True(await page.EvaluateAsync<bool>("""
            () => {
              const kort = document.getElementById('kort'), p = stjaerKort.punkt('hallen');
              const tryk = q => { for (const navn of ['pointerdown', 'pointerup']) kort.dispatchEvent(new PointerEvent(navn, { pointerId: 7, isPrimary: true, bubbles: true, clientX: q.x, clientY: q.y })); };
              tryk(p);
              const flyver = stjaerKort.flyver();
              tryk({ x: innerWidth / 2, y: innerHeight / 2 }); tryk(p);
              return flyver;
            }
            """));
        await page.WaitForFunctionAsync("() => !stjaerKort.flyver()");
        Assert.False(await page.EvaluateAsync<bool>("() => stjaerKort.aabner()"));
        Assert.Contains("ind", await page.EvaluateAsync<string[]>("() => stjaerKort.lyde()"));
        Assert.EndsWith("/", page.Url);
        Assert.Empty(errors);
    }

    /// <summary>Slippes kortet i fart, glider det videre og falder til ro inden for øen. Trækkes det ud over kanten, fjedrer det tilbage.</summary>
    [Fact]
    public async Task Map_glides_after_a_flick_and_springs_back_from_the_edge()
    {
        var (context, page, errors) = await OpenAsync("iPad (gen 7) landscape", reducedMotion: false);
        await using var _ = context;
        await KlarAsync(page);
        await page.EvaluateAsync("() => stjaerKort.vis('by')");
        var size = page.ViewportSize!;
        float mx = size.Width / 2f, my = size.Height / 2f;

        var foer = await page.EvaluateAsync<float[]>("() => stjaerKort.udsnit()");
        // Svirpet laves inde på siden, så farten ikke afhænger af, hvor travlt testmaskinen har det
        var sluppet = await page.EvaluateAsync<float[]>(Svirp);
        Assert.True(await page.EvaluateAsync<bool>("() => stjaerKort.glider()"), "Kortet glider ikke videre");
        await page.WaitForFunctionAsync("() => !stjaerKort.glider()", null, new() { Timeout = 5000 });
        var efter = await page.EvaluateAsync<float[]>("() => stjaerKort.udsnit()");
        Assert.True(sluppet[0] > foer[0] && efter[0] > sluppet[0], $"Kortet gled ikke videre: {foer[0]} {sluppet[0]} {efter[0]}");
        Assert.EndsWith("/", page.Url);

        // Langt ud over kanten: mens fingeren holder, er kortet uden for øen, og når den slipper, kommer det tilbage
        await page.Mouse.MoveAsync(mx, my);
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync(mx + 1200, my + 900, new() { Steps = 4 });
        Assert.True(await page.EvaluateAsync<bool>("() => stjaerKort.udsnit()[0] < -1610 && stjaerKort.udsnit()[1] < -860"), "Kanten giver ikke efter");
        await page.Mouse.UpAsync();
        await page.WaitForFunctionAsync("() => !stjaerKort.flyver() && stjaerKort.udsnit()[0] >= -1610 && stjaerKort.udsnit()[1] >= -860", null, new() { Timeout = 5000 });
        Assert.Empty(errors);
    }

    /// <summary>Intet tryk er dødt: ringe i vandet, en delfin, der springer, og en figur, der svarer, i det samme fingeren rammer.</summary>
    [Fact]
    public async Task Taps_beside_the_games_get_an_answer_and_figures_react()
    {
        var (context, page, errors) = await OpenAsync("iPad (gen 7) landscape", reducedMotion: false);
        await using var _ = context;
        await KlarAsync(page);
        await page.EvaluateAsync("() => stjaerKort.vis('havn')");
        Assert.Equal("havn", await page.EvaluateAsync<string?>("() => stjaerKort.egn()"));

        // Ude i vandet
        var (vx, vy) = await PunktAsync(page, "stjaerKort.skaerm(24, 31)");
        await page.Touchscreen.TapAsync(vx, vy);
        Assert.Equal("plask", await page.EvaluateAsync<string>("() => stjaerKort.lyde().at(-1)"));
        await page.WaitForFunctionAsync("() => stjaerKort.svar() === 0");
        // En delfin
        var (dx, dy) = await PunktAsync(page, "stjaerKort.skaerm(30, 27)");
        await page.Touchscreen.TapAsync(dx, dy - 8);
        Assert.Equal("pip", await page.EvaluateAsync<string>("() => stjaerKort.lyde().at(-1)"));
        Assert.Equal("havn", await page.EvaluateAsync<string?>("() => stjaerKort.egn()"));

        // Bæveren går på stranden. Den svarer på finger nede, også fra hele øen, og trykket zoomer ikke ind
        await page.EvaluateAsync("() => stjaerKort.vis(null)");
        await page.WaitForFunctionAsync("() => stjaerKort.figurer().some(f => f.id === 'vbaever' && f.x > 0)");
        Assert.Equal(4, await page.EvaluateAsync<int>("() => stjaerKort.figurer().length"));
        var (bx, by) = await PunktAsync(page, "stjaerKort.figurer().find(f => f.id === 'vbaever')");
        await page.Mouse.MoveAsync(bx, by);
        await page.Mouse.DownAsync();
        Assert.Equal("boing", await page.EvaluateAsync<string>("() => stjaerKort.lyde().at(-1)"));
        await page.Mouse.UpAsync();
        Assert.Null(await page.EvaluateAsync<string?>("() => stjaerKort.egn()"));
        await page.WaitForFunctionAsync("() => !stjaerKort.figurer().some(f => f.svarer)");
        Assert.EndsWith("/", page.Url);
        Assert.Empty(errors);
    }

    /// <summary>Et spil åbner gennem en cirkel, der vokser ud fra ikonet. Efter ni sekunders stilhed gør et ikon mere ud af sig.</summary>
    [Fact]
    public async Task Game_opens_through_the_circle_and_an_icon_calls_louder_after_silence()
    {
        var (context, page, errors) = await OpenAsync("iPad (gen 7) landscape", reducedMotion: false);
        await using var _ = context;
        await KlarAsync(page);
        await page.EvaluateAsync("() => stjaerKort.seSted('hallen')");
        Assert.False(await page.EvaluateAsync<bool>("() => stjaerKort.ikoner().some(i => i.stor)"));
        await page.EvaluateAsync("() => stjaerKort.stille(10000)");
        await page.WaitForFunctionAsync("() => stjaerKort.ikoner().some(i => i.stor && i.gor)", null, new() { Timeout = 8000 });
        // Bagefter er der ro igen
        await page.WaitForFunctionAsync("() => !stjaerKort.ikoner().some(i => i.stor)");

        var (x, y) = await PunktAsync(page, "stjaerKort.punkt('hallen')");
        await page.Touchscreen.TapAsync(x, y);
        Assert.Equal("aabn", await page.EvaluateAsync<string>("() => stjaerKort.lyde().at(-1)"));
        // Mens spillet åbner, gør et tryk mere ingenting
        await page.Touchscreen.TapAsync(x + 200, y);
        await page.WaitForURLAsync("**/privatliv");
        await page.GoBackAsync();
        await KlarAsync(page);
        await page.WaitForFunctionAsync("() => !stjaerKort.aabner()");
        Assert.Equal("by", await page.EvaluateAsync<string?>("() => stjaerKort.egn()"));
        Assert.Empty(errors);
    }

    /// <summary>Kommer spillet ikke, fx uden net, trækker cirklen sig sammen igen efter fire sekunder, og kortet svarer igen.</summary>
    [Fact]
    public async Task Map_comes_back_when_the_game_never_opens()
    {
        var (context, page, errors) = await OpenAsync("iPad (gen 7) landscape", reducedMotion: false);
        await using var _ = context;
        await KlarAsync(page);
        await page.EvaluateAsync("() => stjaerKort.seSted('hallen')");
        // Et svar uden indhold: browseren bliver på kortet, som når spillet ikke kan hentes
        await page.RouteAsync("**/privatliv", r => r.FulfillAsync(new() { Status = 204 }));
        var (x, y) = await PunktAsync(page, "stjaerKort.punkt('hallen')");
        await page.Touchscreen.TapAsync(x, y);
        Assert.Equal("aabn", await page.EvaluateAsync<string>("() => stjaerKort.lyde().at(-1)"));
        await page.WaitForFunctionAsync("() => !stjaerKort.aabner()", null, new() { Timeout = 10000 });
        Assert.EndsWith("/", page.Url);
        await page.GetByTestId("kort-ud").TapAsync();
        Assert.Null(await page.EvaluateAsync<string?>("() => stjaerKort.egn()"));
    }

    /// <summary>Med "reducer bevægelse" er det nye slået fra: kortet glider ikke, intet ikon hopper af sig selv, og spillet åbner uden cirklen.</summary>
    [Fact]
    public async Task Reduced_motion_turns_the_new_motion_off()
    {
        var (context, page, errors) = await OpenAsync("iPad (gen 7) landscape", reducedMotion: true);
        await using var _ = context;
        await KlarAsync(page);
        await page.EvaluateAsync("() => stjaerKort.vis('by')");
        await page.EvaluateAsync<float[]>(Svirp);
        Assert.False(await page.EvaluateAsync<bool>("() => stjaerKort.glider()"));
        await page.EvaluateAsync("() => stjaerKort.stille(10000)");
        await page.WaitForTimeoutAsync(400);
        Assert.False(await page.EvaluateAsync<bool>("() => stjaerKort.ikoner().some(i => i.stor || i.gor)"));
        await TapAsync(page, "hallen");
        Assert.False(await page.EvaluateAsync<bool>("() => stjaerKort.aabner()"));
        await page.WaitForURLAsync("**/privatliv");
        Assert.Empty(errors);
    }

    [Fact]
    public async Task Cars_and_tractors_drive_on_the_roads()
    {
        var (context, page, errors) = await OpenAsync("iPad (gen 7) landscape", reducedMotion: false);
        await using var _ = context;

        await KlarAsync(page);
        var before = await page.EvaluateAsync<string>("() => stjaerKort.vogne()");
        Assert.True(before.Split('|').Length >= 8);
        await page.WaitForFunctionAsync("before => stjaerKort.vogne() !== before", before);

        Assert.Empty(errors);
    }

    [Fact]
    public async Task Zoomed_region_is_remembered_when_coming_back_from_a_game()
    {
        var (context, page, errors) = await OpenAsync("iPad (gen 7) landscape", reducedMotion: true);
        await using var _ = context;

        await KlarAsync(page);
        await TapAsync(page, "hallen");
        await page.WaitForURLAsync("**/privatliv");
        await page.GoBackAsync();
        await KlarAsync(page);
        Assert.Equal("by", await page.EvaluateAsync<string?>("() => stjaerKort.egn()"));
        // En almindelig indlæsning starter på oversigten.
        await page.GotoAsync(fx.BaseUrl + "/");
        await KlarAsync(page);
        Assert.Null(await page.EvaluateAsync<string?>("() => stjaerKort.egn()"));

        Assert.Empty(errors);
    }

    [Fact]
    public async Task Places_can_be_reached_with_the_keyboard()
    {
        var options = new BrowserNewContextOptions { ViewportSize = new() { Width = 1280, Height = 800 } };
        await using var context = await fx.Browser.NewContextAsync(options);
        var page = await context.NewPageAsync();
        await page.GotoAsync(fx.BaseUrl + "/");
        await KlarAsync(page);

        await page.Locator("#kort-steder [data-id=racerbanen]").FocusAsync();
        Assert.Equal("tivoli", await page.EvaluateAsync<string?>("() => stjaerKort.egn()"));
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-kort-boble", "racerbanen");
        await page.Locator("#kort-steder [data-id=hallen]").FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await page.WaitForURLAsync("**/privatliv");
    }

    [Theory]
    [MemberData(nameof(Devices))]
    public async Task Village_sounds_start_on_first_tap_and_the_menu_button_mutes_them(string device)
    {
        var (context, page, errors) = await OpenAsync(device, reducedMotion: true);
        await using var _ = context;
        var html = page.Locator("html");
        var lyd = page.GetByTestId("lyd");

        // Ingen lyd før første tryk (browsere tillader det ikke); første tryk starter den.
        await Assertions.Expect(html).ToHaveAttributeAsync("data-lyd", "venter");
        await page.GetByTestId("menu").TapAsync();
        await Assertions.Expect(html).ToHaveAttributeAsync("data-lyd", "spiller");
        await Assertions.Expect(lyd).ToHaveAttributeAsync("aria-pressed", "true");
        Assert.True(await page.EvaluateAsync<bool>("() => { const r = document.querySelector('[data-lyd-knap]').getBoundingClientRect(); return r.left >= 0 && r.right <= innerWidth && r.bottom <= innerHeight && r.height >= 44; }"));

        // Knappen slukker lyden uden at lukke menuen, og valget huskes efter genindlæsning.
        await lyd.TapAsync();
        await Assertions.Expect(html).ToHaveAttributeAsync("data-lyd", "fra");
        await Assertions.Expect(lyd).ToHaveAttributeAsync("aria-pressed", "false");
        await Assertions.Expect(lyd).ToContainTextAsync("Lyd er slukket");
        await page.ReloadAsync();
        await page.GetByTestId("menu").TapAsync();
        await Assertions.Expect(html).ToHaveAttributeAsync("data-lyd", "fra");

        // Og tænder den igen.
        await lyd.TapAsync();
        await Assertions.Expect(html).ToHaveAttributeAsync("data-lyd", "spiller");
        await Assertions.Expect(lyd).ToContainTextAsync("Lyd er tændt");

        // Kortets egne lyde er de ni, kortet kan bede om, og de kan tegnes til en fil (det gør appen).
        Assert.Equal(new[] { "ned", "ind", "ud", "aabn", "laast", "boing", "pip", "pling", "plask" }, await page.EvaluateAsync<string[]>("() => StjaerLandsby.kortlyde"));
        Assert.True(await page.EvaluateAsync<bool>("""
            async () => {
              for (const navn of StjaerLandsby.kortlyde) {
                const c = new OfflineAudioContext(1, 22050, 44100);
                StjaerLandsby.kortlyd(c, c.destination, 0, navn);
                const d = (await c.startRendering()).getChannelData(0);
                if (!d.some(v => Math.abs(v) > .01)) return false;
              }
              stjaerKortLyd('findes-ikke');
              return true;
            }
            """));

        Assert.Empty(errors);
    }

    [Fact]
    public async Task Without_javascript_the_games_are_ordinary_links()
    {
        var options = new BrowserNewContextOptions(fx.Playwright.Devices["iPhone 13"]) { JavaScriptEnabled = false };
        await using var context = await fx.Browser.NewContextAsync(options);
        var page = await context.NewPageAsync();
        await page.GotoAsync(fx.BaseUrl + "/");

        await page.GetByRole(AriaRole.Link, new() { Name = "Testspil" }).ClickAsync();
        await page.WaitForURLAsync("**/privatliv");
    }
}

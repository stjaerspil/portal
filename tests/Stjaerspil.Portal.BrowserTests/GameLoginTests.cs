using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Stjaerspil.Portal.BrowserTests;

/// <summary>
/// Fælles login: et spil på et andet subdomæne bruger portalens login og ser den valgte spiller.
/// Spillet er det rigtige testspil fra games/test (se <see cref="SubdomainFixture"/>).
/// </summary>
public partial class GameLoginTests(SubdomainFixture fx) : IClassFixture<SubdomainFixture>
{
    public static TheoryData<string, string> Devices => new()
    {
        { "iPhone 13", "42000001" },
        { "iPad (gen 7)", "42000002" },
    };

    [Theory]
    [MemberData(nameof(Devices))]
    public async Task Game_uses_portal_login_and_shows_chosen_player(string device, string phone)
    {
        await using var context = await fx.Browser.NewContextAsync(fx.Playwright.Devices[device]);
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        page.Console += (_, m) => { if (m.Type == "error") errors.Add(m.Text); };

        // 1. Ikke logget ind: spillet viser "Log ind".
        await page.GotoAsync(fx.GameUrl + "/");
        await Assertions.Expect(page.Locator("#status")).ToHaveTextAsync("Du er ikke logget ind.", new() { Timeout = 15_000 });
        await page.GetByRole(AriaRole.Button, new() { Name = "Log ind" }).ClickAsync();

        // 2. Login på portalen, ny voksen + et barn.
        await page.WaitForURLAsync(fx.PortalUrl + "/log-ind?**", new() { WaitUntil = WaitUntilState.Commit });
        await page.GetByLabel("Mobilnummer").FillAsync(phone);
        await page.GetByRole(AriaRole.Button, new() { Name = "Send kode" }).ClickAsync();
        await page.WaitForURLAsync("**/log-ind/kode", new() { WaitUntil = WaitUntilState.Commit });
        var code = CodeRegex().Match(fx.Sms.LastTo("+45" + phone)!.Text).Value;
        await page.GetByLabel("Kode fra SMS").FillAsync(code);
        await page.GetByRole(AriaRole.Button, new() { Name = "Log ind" }).ClickAsync();

        await page.WaitForURLAsync("**/profil/ny?**", new() { WaitUntil = WaitUntilState.Commit });
        await page.GetByLabel("Dit fornavn eller kaldenavn").FillAsync("Martin");
        await page.GetByRole(AriaRole.Radio, new() { Name = "Bjørn" }).CheckAsync();
        await page.GetByLabel("Mit navn må vises for andre spillere").CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Gem min profil" }).ClickAsync();

        await page.WaitForURLAsync("**/profil/barn?**", new() { WaitUntil = WaitUntilState.Commit });
        await page.GetByLabel("Barnets fornavn eller kaldenavn").FillAsync("Ida");
        await page.GetByRole(AriaRole.Radio, new() { Name = "Enhjørning" }).CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Gem barnet" }).ClickAsync();

        // 3. Vælg Ida, og så tilbage i spillet, som viser Ida's figur (navnet må ikke vises).
        await page.WaitForURLAsync("**/profil/vaelg?**", new() { WaitUntil = WaitUntilState.Commit });
        await page.GetByRole(AriaRole.Button, new() { Name = "Ida, Enhjørning" }).ClickAsync();
        await page.WaitForURLAsync(fx.GameUrl + "/", new() { WaitUntil = WaitUntilState.Commit });
        await Assertions.Expect(page.Locator("#status")).ToHaveTextAsync("Et barn spiller.");
        await Assertions.Expect(page.Locator("#avatar")).ToHaveTextAsync("🦄");
        await Assertions.Expect(page.Locator("#name")).ToHaveTextAsync("Enhjørning");

        // Gem en stjerne i portalens indholdslager: den venter på godkendelse og ses kun af Ida selv.
        await page.GetByRole(AriaRole.Button, new() { Name = "Gem stjernen" }).ClickAsync();
        await Assertions.Expect(page.Locator("#saved")).ToHaveTextAsync("Gemt! Den venter på godkendelse.");
        await Assertions.Expect(page.GetByTestId("star")).ToHaveCountAsync(1);
        await Assertions.Expect(page.GetByTestId("star")).ToContainTextAsync("Venter");
        await ScreenshotAsync(page, device, "spil-barn");

        // 4. Skift spiller fra spillet: til den voksne, og tilbage igen.
        await page.GetByRole(AriaRole.Button, new() { Name = "Skift spiller" }).ClickAsync();
        await page.WaitForURLAsync("**/profil/vaelg?**", new() { WaitUntil = WaitUntilState.Commit });
        await Assertions.Expect(page.GetByRole(AriaRole.Link, new() { Name = "Tilbage til spillet" })).ToBeVisibleAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Martin, Bjørn, voksen" }).ClickAsync();
        await page.WaitForURLAsync(fx.GameUrl + "/", new() { WaitUntil = WaitUntilState.Commit });
        await Assertions.Expect(page.Locator("#name")).ToHaveTextAsync("Martin");
        await Assertions.Expect(page.Locator("#status")).ToHaveTextAsync("Den voksne spiller.");

        Assert.Empty(errors);
    }

    private static async Task ScreenshotAsync(IPage page, string device, string name)
    {
        var dir = Environment.GetEnvironmentVariable("SCREENSHOT_DIR");
        if (string.IsNullOrEmpty(dir)) return;
        Directory.CreateDirectory(dir);
        await page.ScreenshotAsync(new() { Path = Path.Combine(dir, $"{name}-{device.Replace(' ', '-').Replace("(", "").Replace(")", "")}.png"), FullPage = true });
    }

    [GeneratedRegex("[0-9]{6}")]
    private static partial Regex CodeRegex();
}

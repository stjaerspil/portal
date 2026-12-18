using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Stjaerspil.Portal.BrowserTests;

/// <summary>Login-flowet i en rigtig browser i telefon- og iPad-størrelse. Ingen rigtige SMS'er.</summary>
public partial class LoginFlowTests(BrowserFixture fx) : IClassFixture<BrowserFixture>
{
    public static TheoryData<string, string> Devices => new()
    {
        { "iPhone 13", "41000001" },
        { "iPad (gen 7)", "41000002" },
    };

    [Theory]
    [MemberData(nameof(Devices))]
    public async Task Adult_can_sign_up_with_sms_code_create_profile_and_log_out(string device, string phone)
    {
        await using var context = await fx.Browser.NewContextAsync(fx.Playwright.Devices[device]);
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        // ERR_NETWORK_CHANGED kommer fra CI-maskinen, når Docker ændrer netværket under testen (som i AlleSpilTests).
        // Figurbyggeren henter mange små billeder, så den rammes oftere. Svar med fejlkode fanges stadig af Response nedenfor.
        page.Console += (_, m) => { if (m.Type == "error" && !m.Text.Contains("ERR_NETWORK_CHANGED")) errors.Add(m.Text); };
        page.Response += (_, r) => { if (r.Status >= 400) errors.Add($"{r.Status} {r.Url}"); };

        await page.GotoAsync(fx.BaseUrl + "/");
        await Assertions.Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Stjær Spillet" })).ToBeVisibleAsync();
        await page.GetByTestId("menu").ClickAsync();
        await page.GetByRole(AriaRole.Link, new() { Name = "Log ind" }).ClickAsync();

        await Assertions.Expect(page.GetByTestId("consent")).ToContainTextAsync("Bed en voksen om hjælp");
        await page.GetByLabel("Mobilnummer").FillAsync(phone);
        await page.GetByRole(AriaRole.Button, new() { Name = "Send kode" }).ClickAsync();

        await page.WaitForURLAsync("**/log-ind/kode", new() { WaitUntil = WaitUntilState.Commit });
        var code = CodeRegex().Match(fx.Sms.LastTo("+45" + phone)!.Text).Value;
        await page.GetByLabel("Kode fra SMS").FillAsync(code);
        await page.GetByRole(AriaRole.Button, new() { Name = "Log ind" }).ClickAsync();

        await page.WaitForURLAsync("**/profil/ny", new() { WaitUntil = WaitUntilState.Commit });
        await Assertions.Expect(page.GetByTestId("who-for")).ToContainTextAsync("den voksne");
        await page.GetByLabel("Dit fornavn eller kaldenavn").FillAsync("Martin");
        await page.GetByRole(AriaRole.Radio, new() { Name = "Bjørn" }).CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Gem min profil" }).ClickAsync();

        // Tilføj et barn og vælg det som spiller.
        await page.WaitForURLAsync("**/profil/barn?foerste=1", new() { WaitUntil = WaitUntilState.Commit });
        await page.GetByLabel("Barnets fornavn eller kaldenavn").FillAsync("Ida");
        await page.GetByRole(AriaRole.Radio, new() { Name = "Enhjørning" }).CheckAsync();
        await ScreenshotAsync(page, device, "tilfoej-barn");
        await page.GetByRole(AriaRole.Button, new() { Name = "Gem barnet" }).ClickAsync();

        await page.WaitForURLAsync("**/profil/vaelg", new() { WaitUntil = WaitUntilState.Commit });
        await AssertNoHorizontalScrollAsync(page);
        await ScreenshotAsync(page, device, "hvem-spiller");
        await page.GetByTestId("player").Filter(new() { HasText = "Ida" }).ClickAsync();

        await page.WaitForURLAsync(fx.BaseUrl + "/", new() { WaitUntil = WaitUntilState.Commit });
        await AssertNoHorizontalScrollAsync(page);
        await ScreenshotAsync(page, device, "forside-logget-ind");
        // Knapperne ligger i menuen øverst til højre.
        await page.GetByTestId("menu").ClickAsync();
        await Assertions.Expect(page.GetByTestId("active-profile")).ToContainTextAsync("Ida");
        await Assertions.Expect(page.GetByRole(AriaRole.Link, new() { Name = "Skift spiller" })).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByRole(AriaRole.Link, new() { Name = "Om.." })).ToBeVisibleAsync();
        await AssertNoHorizontalScrollAsync(page);
        await ScreenshotAsync(page, device, "forside-menu");

        // Min side: slet Ida med kode fra SMS.
        // Ida spiller, så Min side kræver først skift til den voksne + voksen-spørgsmål.
        await page.GetByRole(AriaRole.Link, new() { Name = "Min side" }).ClickAsync();
        await page.WaitForURLAsync("**/profil/vaelg?tilbage=%2Fmin-side", new() { WaitUntil = WaitUntilState.Commit });
        await page.GetByRole(AriaRole.Button, new() { Name = "Martin, Bjørn, voksen" }).ClickAsync();
        await page.WaitForURLAsync("**/profil/voksen?**", new() { WaitUntil = WaitUntilState.Commit });
        var question = (await page.Locator("label[for=answer]").TextContentAsync())!;
        await page.GetByLabel(question).FillAsync("1");
        await page.GetByRole(AriaRole.Button, new() { Name = "Fortsæt" }).ClickAsync();
        await Assertions.Expect(page.GetByTestId("error")).ToHaveTextAsync("Forkert svar. Prøv igen.");
        question = (await page.Locator("label[for=answer]").TextContentAsync())!;
        var n = Regex.Matches(question, "[0-9]+").Select(m => int.Parse(m.Value)).ToArray();
        await page.GetByLabel(question).FillAsync((n[0] * n[1]).ToString());
        await page.GetByRole(AriaRole.Button, new() { Name = "Fortsæt" }).ClickAsync();
        await page.WaitForURLAsync("**/min-side", new() { WaitUntil = WaitUntilState.Commit });
        await Assertions.Expect(page.GetByTestId("profile-row")).ToHaveCountAsync(2);
        await AssertNoHorizontalScrollAsync(page);
        await ScreenshotAsync(page, device, "min-side");
        await page.GetByRole(AriaRole.Link, new() { Name = "Slet Ida" }).ClickAsync();
        await Assertions.Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Slet Ida?" })).ToBeVisibleAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Send kode" }).ClickAsync();
        await page.WaitForURLAsync("**/slet/kode", new() { WaitUntil = WaitUntilState.Commit });
        var deleteCode = CodeRegex().Match(fx.Sms.LastTo("+45" + phone)!.Text).Value;
        await page.GetByLabel("Kode fra SMS").FillAsync(deleteCode);
        await page.GetByRole(AriaRole.Button, new() { Name = "Slet profilen" }).ClickAsync();
        await Assertions.Expect(page.GetByTestId("notice")).ToHaveTextAsync("Profilen er slettet.");
        await Assertions.Expect(page.GetByTestId("profile-row")).ToHaveCountAsync(1);
        await page.GetByRole(AriaRole.Link, new() { Name = "Til forsiden" }).ClickAsync();

        await page.GetByTestId("menu").ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Log ud" }).ClickAsync();
        await page.GetByTestId("menu").ClickAsync();
        await Assertions.Expect(page.GetByRole(AriaRole.Link, new() { Name = "Log ind" })).ToBeVisibleAsync();
        Assert.Empty(errors);
    }

    [Theory]
    [MemberData(nameof(Devices))]
    public async Task Login_pages_fit_the_screen_and_have_big_touch_targets(string device, string _)
    {
        await using var context = await fx.Browser.NewContextAsync(fx.Playwright.Devices[device]);
        var page = await context.NewPageAsync();
        await page.GotoAsync(fx.BaseUrl + "/log-ind");

        await AssertNoHorizontalScrollAsync(page);
        var box = await page.GetByRole(AriaRole.Button, new() { Name = "Send kode" }).BoundingBoxAsync();
        Assert.NotNull(box);
        Assert.True(box.Height >= 48, $"Knappen er kun {box.Height}px høj");
        // Den fælles top som i spillene: tilbage-pil til venstre, menu til højre.
        await Assertions.Expect(page.GetByRole(AriaRole.Link, new() { Name = "Tilbage", Exact = true })).ToBeVisibleAsync();
        await page.GetByTestId("menu").ClickAsync();
        await Assertions.Expect(page.GetByRole(AriaRole.Link, new() { Name = "Om.." })).ToBeVisibleAsync();
        await AssertNoHorizontalScrollAsync(page);
        await ScreenshotAsync(page, device, "log-ind");
    }

    [Fact]
    public async Task Wrong_code_shows_danish_error()
    {
        await using var context = await fx.Browser.NewContextAsync(fx.Playwright.Devices["iPhone 13"]);
        var page = await context.NewPageAsync();
        await page.GotoAsync(fx.BaseUrl + "/log-ind");
        await page.GetByLabel("Mobilnummer").FillAsync("41000003");
        await page.GetByRole(AriaRole.Button, new() { Name = "Send kode" }).ClickAsync();
        await page.WaitForURLAsync("**/log-ind/kode", new() { WaitUntil = WaitUntilState.Commit });

        var code = CodeRegex().Match(fx.Sms.LastTo("+4541000003")!.Text).Value;
        await page.GetByLabel("Kode fra SMS").FillAsync(code == "000000" ? "111111" : "000000");
        await page.GetByRole(AriaRole.Button, new() { Name = "Log ind" }).ClickAsync();
        await Assertions.Expect(page.GetByTestId("error")).ToContainTextAsync("Forkert kode. Du har 4 forsøg tilbage.");
    }

    private static async Task AssertNoHorizontalScrollAsync(IPage page)
    {
        var overflow = await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > window.innerWidth");
        Assert.False(overflow, "Siden kan scrolles vandret");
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

using System.Text.Json;
using Stjaerspil.Portal.Application.Play;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Api;

/// <summary>
/// Vinduer og hilsner: /api/v1/vindue og /api/v1/hilsner. Et vindue er den aktive profils offentlige udgave i det
/// kaldende spil (fx gården), synligt uden godkendelse, når den voksne tillader det på profilen. En hilsen er en fast
/// kode fra spillet til en andens vindue (fx "hjerte" eller "vand:mark-3"), aldrig fri tekst.
/// </summary>
public static class ShowcaseApi
{
    public static void MapShowcaseApi(this RouteGroupBuilder api)
    {
        var showcase = api.MapGroup("/vindue");
        showcase.MapGet("", ListAsync);
        showcase.MapGet("/mit", GetMineAsync);
        showcase.MapPut("", SaveAsync);
        showcase.MapDelete("", DeleteAsync);
        showcase.MapGet("/{id:guid}", GetAsync);
        showcase.MapGet("/{id:guid}/billede", GetPreviewAsync);
        showcase.MapPost("/{id:guid}/hilsen", SendGreetingAsync);
        api.MapGet("/hilsner", ReceivedGreetingsAsync);
    }

    private static IResult NotFound() => ContentApi.Error(StatusCodes.Status404NotFound, "Findes ikke.");

    private static async Task<IResult> ListAsync(HttpContext http, CurrentUser user, ShowcaseService service, CancellationToken ct)
    {
        if (ContentApi.Game(http) is not { } game) return ContentApi.NoGame();
        var items = await service.ListAsync(game, await ContentApi.ViewerAsync(user, ct), ct);
        return Results.Ok(new { items = items.Select(i => ShowcaseDto.From(i, http)) });
    }

    private static async Task<IResult> GetMineAsync(HttpContext http, CurrentUser user, ShowcaseService service, CancellationToken ct)
    {
        if (ContentApi.Game(http) is not { } game) return ContentApi.NoGame();
        if (await ContentApi.ViewerAsync(user, ct) is not { } viewer) return ContentApi.NotLoggedIn();
        return await service.GetMineAsync(game, viewer, ct) is { } mine ? Results.Ok(ShowcaseDto.From(mine, http)) : NotFound();
    }

    private static async Task<IResult> GetAsync(HttpContext http, Guid id, CurrentUser user, ShowcaseService service, CancellationToken ct)
    {
        if (ContentApi.Game(http) is not { } game) return ContentApi.NoGame();
        return await service.GetAsync(game, id, await ContentApi.ViewerAsync(user, ct), ct) is { } item
            ? Results.Ok(ShowcaseDto.From(item, http))
            : NotFound();
    }

    /// <summary>Billedet kan bruges direkte i &lt;img src&gt;, så her kræves intet spilnavn (synlighed tjekkes stadig).</summary>
    private static async Task<IResult> GetPreviewAsync(Guid id, CurrentUser user, ShowcaseService service, CancellationToken ct) =>
        await service.GetPreviewAsync(id, await ContentApi.ViewerAsync(user, ct), ct) is { } p
            ? Results.Bytes(p.Bytes, p.ContentType)
            : NotFound();

    private static async Task<IResult> SaveAsync(HttpContext http, ShowcaseInput input, CurrentUser user, ShowcaseService service, CancellationToken ct)
    {
        if (ContentApi.Game(http) is not { } game) return ContentApi.NoGame();
        if (await ContentApi.ViewerAsync(user, ct) is not { } viewer) return ContentApi.NotLoggedIn();
        var result = await service.SaveAsync(game, viewer, input, ct);
        return result.Status switch
        {
            ShowcaseStatus.Saved => Results.Ok(ShowcaseDto.From(result.Item!, http)),
            ShowcaseStatus.TooMany => ContentApi.Error(StatusCodes.Status429TooManyRequests, result.Error!),
            ShowcaseStatus.Gone => ContentApi.NotLoggedIn(),
            _ => ContentApi.Error(StatusCodes.Status400BadRequest, result.Error ?? "Ugyldige data."),
        };
    }

    private static async Task<IResult> DeleteAsync(HttpContext http, CurrentUser user, ShowcaseService service, CancellationToken ct)
    {
        if (ContentApi.Game(http) is not { } game) return ContentApi.NoGame();
        if (await ContentApi.ViewerAsync(user, ct) is not { } viewer) return ContentApi.NotLoggedIn();
        return await service.DeleteMineAsync(game, viewer, ct) ? Results.NoContent() : NotFound();
    }

    private static async Task<IResult> SendGreetingAsync(HttpContext http, Guid id, GreetingInput input, CurrentUser user, ShowcaseService service, CancellationToken ct)
    {
        if (ContentApi.Game(http) is not { } game) return ContentApi.NoGame();
        if (await ContentApi.ViewerAsync(user, ct) is not { } viewer) return ContentApi.NotLoggedIn();
        return await service.SendGreetingAsync(game, id, viewer, input.Code, ct) switch
        {
            GreetingStatus.Sent => Results.NoContent(),
            GreetingStatus.Invalid => ContentApi.Error(StatusCodes.Status400BadRequest,
                "code skal være små bogstaver, tal og bindestreg, evt. delt med kolon (højst 32 tegn), fx \"hjerte\" eller \"vand:mark-3\"."),
            GreetingStatus.Own => ContentApi.Error(StatusCodes.Status400BadRequest, "Man kan ikke sende en hilsen til sig selv."),
            GreetingStatus.AlreadyToday => ContentApi.Error(StatusCodes.Status429TooManyRequests, "Du har allerede sendt en hilsen her i dag."),
            GreetingStatus.TooMany => ContentApi.Error(StatusCodes.Status429TooManyRequests, "Du har sendt mange hilsner i dag. Prøv igen i morgen."),
            _ => NotFound(),
        };
    }

    private static async Task<IResult> ReceivedGreetingsAsync(HttpContext http, Guid? efter, CurrentUser user, ShowcaseService service, CancellationToken ct)
    {
        if (ContentApi.Game(http) is not { } game) return ContentApi.NoGame();
        if (await ContentApi.ViewerAsync(user, ct) is not { } viewer) return ContentApi.NotLoggedIn();
        var items = await service.ReceivedGreetingsAsync(game, viewer, efter, ct);
        return Results.Ok(new { items = items.Select(GreetingDto.Of) });
    }
}

/// <summary>Et vindue som spillet ser det. "data" er præcis den JSON spillet sendte (kun med, når ét vindue hentes).</summary>
/// <param name="Id">Vinduets eget id (ikke profil-id).</param>
/// <param name="Visible">Kan andre se det? Kun interessant for ens eget ("mine").</param>
public sealed record ShowcaseDto(
    Guid Id, bool Mine, CreatorDto Creator, DateTimeOffset UpdatedAt, string? PreviewUrl, bool Visible, JsonElement? Data)
{
    public static ShowcaseDto From(ShowcaseView v, HttpContext http)
    {
        var portal = $"{http.Request.Scheme}://{http.Request.Host}";
        JsonElement? data = null;
        if (v.Data is not null)
        {
            using var doc = JsonDocument.Parse(v.Data);
            data = doc.RootElement.Clone();
        }
        return new(v.Id, v.Mine, CreatorDto.From(v.Creator), v.UpdatedAt,
            // Billedet skifter ved hver gemning: tidsstemplet i adressen får <img> til at hente det nye.
            v.HasPreview ? $"{portal}/api/v1/vindue/{v.Id}/billede?v={v.UpdatedAt.ToUnixTimeSeconds()}" : null,
            v.Visible, data);
    }
}

public sealed record GreetingInput(string? Code);

/// <param name="Id">Send det sidste id med som ?efter= næste gang, så kommer kun nyere hilsner.</param>
/// <param name="FromShowcaseId">Afsenderens eget vindue i spillet, hvis det kan besøges.</param>
public sealed record GreetingDto(Guid Id, string Code, CreatorDto From, Guid? FromShowcaseId, DateTimeOffset CreatedAt)
{
    public static GreetingDto Of(GreetingView g) => new(g.Id, g.Code, CreatorDto.From(g.From), g.FromShowcaseId, g.CreatedAt);
}

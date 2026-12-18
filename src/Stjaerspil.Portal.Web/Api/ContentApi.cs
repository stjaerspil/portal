using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Stjaerspil.Portal.Application.Content;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Domain.Content;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Api;

/// <summary>
/// Indholdslageret for spillene: /api/v1/indhold. Spillet afgøres af headeren X-Stjaer-Spil (spil på
/// /spil/&lt;navn&gt;/, sat af /sdk/stjaer.js) eller af Origin (gamle subdomæner), så hvert spil har sit eget indhold.
/// </summary>
public static class ContentApi
{
    /// <summary>
    /// Data (1 MB) + billede som base64 (200 KB * 4/3) + lidt luft. Sættes på endpointet og gælder forud for
    /// Kestrels generelle loft i Program.cs (som er lavere).
    /// </summary>
    public const long MaxBodyBytes = 1536 * 1024;

    public static void MapContentApi(this RouteGroupBuilder api)
    {
        var content = api.MapGroup("/indhold");
        content.MapGet("", ListAsync);
        content.MapGet("/{id:guid}", GetAsync);
        content.MapGet("/{id:guid}/billede", GetPreviewAsync);
        content.MapPost("", CreateAsync).WithMetadata(new RequestSizeLimitAttribute(MaxBodyBytes));
        content.MapPut("/{id:guid}", UpdateAsync).WithMetadata(new RequestSizeLimitAttribute(MaxBodyBytes));
        content.MapDelete("/{id:guid}", DeleteAsync);
    }

    internal static IResult Error(int status, string message) => Results.Json(new { fejl = message }, statusCode: status);

    internal static string? Game(HttpContext http) =>
        http.RequestServices.GetRequiredService<GameOrigins>().GameName(
            http.Request.Headers.Origin.ToString(),
            http.Request.Headers.TryGetValue(GameOrigins.GameHeader, out var name) ? name.ToString() : null,
            $"{http.Request.Scheme}://{http.Request.Host}");

    internal static IResult NoGame() => Error(StatusCodes.Status400BadRequest,
        "Kaldet skal komme fra et spil på /spil/<navn>/. Brug /sdk/stjaer.js, eller send headeren X-Stjaer-Spil.");
    internal static IResult NotLoggedIn() => Error(StatusCodes.Status401Unauthorized, "Log ind og vælg en spiller først.");

    internal static async Task<Viewer?> ViewerAsync(CurrentUser user, CancellationToken ct) =>
        user.AccountId is { } accountId && await user.GetActiveProfileAsync(ct) is { } profile
            ? new Viewer(accountId, profile.Id, user.IsAdmin && profile.IsOwner)
            : null;

    private static async Task<IResult> ListAsync(HttpContext http, string? type, CurrentUser user, ContentService service, CancellationToken ct)
    {
        if (Game(http) is not { } game) return NoGame();
        if (type is not null && !ContentItem.IsValidKey(type, ContentItem.MaxTypeLength))
            return Error(StatusCodes.Status400BadRequest, "Ugyldig type.");
        var items = await service.ListAsync(game, type, await ViewerAsync(user, ct), ct);
        return Results.Ok(new { items = items.Select(i => ContentDto.From(i, http)) });
    }

    private static async Task<IResult> GetAsync(HttpContext http, Guid id, CurrentUser user, ContentService service, CancellationToken ct)
    {
        if (Game(http) is not { } game) return NoGame();
        var item = await service.GetAsync(game, id, await ViewerAsync(user, ct), ct);
        return item is null ? Error(StatusCodes.Status404NotFound, "Findes ikke.") : Results.Ok(ContentDto.From(item, http));
    }

    /// <summary>Billedet kan bruges direkte i &lt;img src&gt;, så her kræves ingen Origin (synlighed tjekkes stadig).</summary>
    private static async Task<IResult> GetPreviewAsync(Guid id, CurrentUser user, ContentService service, CancellationToken ct)
    {
        var preview = await service.GetPreviewAsync(id, await ViewerAsync(user, ct), ct);
        return preview is { } p ? Results.Bytes(p.Bytes, p.ContentType) : Error(StatusCodes.Status404NotFound, "Findes ikke.");
    }

    private static async Task<IResult> CreateAsync(HttpContext http, ContentInput input, CurrentUser user, ContentService service, CancellationToken ct)
    {
        if (Game(http) is not { } game) return NoGame();
        if (await ViewerAsync(user, ct) is not { } viewer) return NotLoggedIn();
        var result = await service.CreateAsync(game, viewer, input, ct);
        return result.Status switch
        {
            SaveStatus.Saved => Results.Json(ContentDto.From(result.Item!, http), statusCode: StatusCodes.Status201Created),
            SaveStatus.TooMany => Error(StatusCodes.Status429TooManyRequests, result.Error!),
            _ => Error(StatusCodes.Status400BadRequest, result.Error ?? "Ugyldigt indhold."),
        };
    }

    private static async Task<IResult> UpdateAsync(HttpContext http, Guid id, ContentInput input, CurrentUser user, ContentService service, CancellationToken ct)
    {
        if (Game(http) is not { } game) return NoGame();
        if (await ViewerAsync(user, ct) is not { } viewer) return NotLoggedIn();
        var result = await service.UpdateAsync(game, id, viewer, input, ct);
        return result.Status switch
        {
            SaveStatus.Saved => Results.Ok(ContentDto.From(result.Item!, http)),
            SaveStatus.NotFound => Error(StatusCodes.Status404NotFound, "Findes ikke, eller er ikke dit."),
            _ => Error(StatusCodes.Status400BadRequest, result.Error ?? "Ugyldigt indhold."),
        };
    }

    private static async Task<IResult> DeleteAsync(HttpContext http, Guid id, CurrentUser user, ContentService service, CancellationToken ct)
    {
        if (Game(http) is not { } game) return NoGame();
        if (await ViewerAsync(user, ct) is not { } viewer) return NotLoggedIn();
        return await service.DeleteOwnAsync(game, id, viewer, ct)
            ? Results.NoContent()
            : Error(StatusCodes.Status404NotFound, "Findes ikke, eller er ikke dit.");
    }
}

/// <summary>Indhold som spillet ser det. "data" er præcis den JSON spillet sendte.</summary>
public sealed record ContentDto(
    Guid Id, string Type, string Title, string Status, bool Mine, CreatorDto? Creator,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, string? PreviewUrl, JsonElement? Data, string? ReviewNote)
{
    public static ContentDto From(ContentView v, HttpContext http)
    {
        var portal = $"{http.Request.Scheme}://{http.Request.Host}";
        JsonElement? data = null;
        if (v.Data is not null)
        {
            using var doc = JsonDocument.Parse(v.Data);
            data = doc.RootElement.Clone();
        }
        CreatorDto? creator = v.Creator is { } c ? CreatorDto.From(c) : null;
        return new(v.Id, v.Type, v.Title, v.Status.ToString().ToLowerInvariant(), v.Mine, creator, v.CreatedAt, v.UpdatedAt,
            v.HasPreview ? $"{portal}/api/v1/indhold/{v.Id}/billede" : null, data, v.ReviewNote);
    }
}

/// <summary>
/// Hvem lavede det: figur, og navn kun hvis det må vises. Null hvis kontoen er slettet.
/// Ingen profil-id, så spil ikke kan følge et barns ting på tværs af spil.
/// </summary>
public sealed record CreatorDto(string Avatar, string AvatarEmoji, string? Name, string Figur)
{
    public static CreatorDto From(Creator c) => new(Avatars.Get(c.Avatar).Key, Avatars.Get(c.Avatar).Emoji, c.Name, Avatars.Url(c.Avatar));
}

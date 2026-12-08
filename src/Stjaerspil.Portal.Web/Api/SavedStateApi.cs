using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Stjaerspil.Portal.Application.Play;
using Stjaerspil.Portal.Domain.Content;
using Stjaerspil.Portal.Domain.Play;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Api;

/// <summary>
/// Privat gemt spiltilstand: /api/v1/gemt. Den aktive profils egne data i det kaldende spil, under et navn spillet vælger.
/// Kræver login. Ingen godkendelse, ingen SMS, og ingen andre kan læse den.
/// </summary>
public static class SavedStateApi
{
    /// <summary>Data (1 MB) + lidt luft til JSON-indpakningen.</summary>
    public const long MaxBodyBytes = SavedState.MaxDataBytes + 16 * 1024;

    public static void MapSavedStateApi(this RouteGroupBuilder api)
    {
        var saved = api.MapGroup("/gemt");
        saved.MapGet("", ListAsync);
        saved.MapGet("/{name}", GetAsync);
        saved.MapPut("/{name}", SaveAsync).WithMetadata(new RequestSizeLimitAttribute(MaxBodyBytes));
        saved.MapDelete("/{name}", DeleteAsync);
    }

    private static IResult BadName() => ContentApi.Error(StatusCodes.Status400BadRequest,
        $"navnet skal være små bogstaver, tal og bindestreg (højst {SavedState.MaxNameLength} tegn).");

    private static bool ValidName(string name) => ContentItem.IsValidKey(name, SavedState.MaxNameLength);

    private static async Task<IResult> ListAsync(HttpContext http, CurrentUser user, SavedStateService service, CancellationToken ct)
    {
        if (ContentApi.Game(http) is not { } game) return ContentApi.NoGame();
        if (await ContentApi.ViewerAsync(user, ct) is not { } viewer) return ContentApi.NotLoggedIn();
        var items = await service.ListAsync(game, viewer.ProfileId, ct);
        return Results.Ok(new { items = items.Select(SavedStateInfoDto.From) });
    }

    private static async Task<IResult> GetAsync(HttpContext http, string name, CurrentUser user, SavedStateService service, CancellationToken ct)
    {
        if (ContentApi.Game(http) is not { } game) return ContentApi.NoGame();
        if (await ContentApi.ViewerAsync(user, ct) is not { } viewer) return ContentApi.NotLoggedIn();
        if (!ValidName(name)) return BadName();
        if (await service.GetAsync(game, viewer.ProfileId, name, ct) is not { } state)
            return ContentApi.Error(StatusCodes.Status404NotFound, "Findes ikke.");
        using var doc = JsonDocument.Parse(state.Data);
        return Results.Ok(new SavedStateDto(state.Name, state.Version, state.UpdatedAt, doc.RootElement.Clone()));
    }

    private static async Task<IResult> SaveAsync(HttpContext http, string name, SavedStateInput input, CurrentUser user, SavedStateService service, CancellationToken ct)
    {
        if (ContentApi.Game(http) is not { } game) return ContentApi.NoGame();
        if (await ContentApi.ViewerAsync(user, ct) is not { } viewer) return ContentApi.NotLoggedIn();
        if (!ValidName(name)) return BadName();
        if (input.Version is < 0) return ContentApi.Error(StatusCodes.Status400BadRequest, "version skal være 0 eller højere.");
        var result = await service.SaveAsync(game, viewer.ProfileId, name, input.Data, input.Version, ct);
        return result.Status switch
        {
            SavedStateStatus.Saved => Results.Ok(SavedStateInfoDto.From(result.Info!)),
            SavedStateStatus.Conflict => Results.Json(new
            {
                fejl = "Der er gemt fra en anden enhed i mellemtiden. Hent den nyeste først.",
                current = result.Info is null ? null : SavedStateInfoDto.From(result.Info),
            }, statusCode: StatusCodes.Status409Conflict),
            SavedStateStatus.TooMany => ContentApi.Error(StatusCodes.Status409Conflict, result.Error!),
            SavedStateStatus.Gone => ContentApi.NotLoggedIn(),
            _ => ContentApi.Error(StatusCodes.Status400BadRequest, result.Error ?? "Ugyldige data."),
        };
    }

    private static async Task<IResult> DeleteAsync(HttpContext http, string name, CurrentUser user, SavedStateService service, CancellationToken ct)
    {
        if (ContentApi.Game(http) is not { } game) return ContentApi.NoGame();
        if (await ContentApi.ViewerAsync(user, ct) is not { } viewer) return ContentApi.NotLoggedIn();
        if (!ValidName(name)) return BadName();
        return await service.DeleteAsync(game, viewer.ProfileId, name, ct)
            ? Results.NoContent()
            : ContentApi.Error(StatusCodes.Status404NotFound, "Findes ikke.");
    }
}

/// <param name="Data">Vilkårlig JSON, som kun spillet forstår.</param>
/// <param name="Version">Valgfri: den version spillet sidst hentede (0 = "findes ikke endnu"). Passer den ikke, svares 409.</param>
public sealed record SavedStateInput(JsonElement? Data, long? Version);

public sealed record SavedStateInfoDto(string Name, long Version, DateTimeOffset UpdatedAt, int Bytes)
{
    public static SavedStateInfoDto From(SavedStateInfo i) => new(i.Name, i.Version, i.UpdatedAt, i.Bytes);
}

public sealed record SavedStateDto(string Name, long Version, DateTimeOffset UpdatedAt, JsonElement Data);

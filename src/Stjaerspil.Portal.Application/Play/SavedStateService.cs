using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Stjaerspil.Portal.Application.Abstractions;
using Stjaerspil.Portal.Domain.Play;

namespace Stjaerspil.Portal.Application.Play;

public sealed record SavedStateInfo(string Name, long Version, DateTimeOffset UpdatedAt, int Bytes);

public sealed record SavedStateView(string Name, long Version, DateTimeOffset UpdatedAt, string Data);

public enum SavedStateStatus { Saved, Invalid, Conflict, TooMany, Gone }

/// <param name="Info">Den gemte udgave. Ved <see cref="SavedStateStatus.Conflict"/>: den udgave der ligger i portalen nu.</param>
public sealed record SavedStateResult(SavedStateStatus Status, SavedStateInfo? Info = null, string? Error = null);

/// <summary>
/// Privat gemt spiltilstand pr. profil og spil (fx gården eller "mine kort"), så den følger barnet til en anden enhed.
/// Kun profilen selv kan læse og skrive den. Ingen godkendelse og ingen SMS.
/// </summary>
public sealed class SavedStateService(IPortalDbContext db, TimeProvider clock)
{
    public async Task<IReadOnlyList<SavedStateInfo>> ListAsync(string game, Guid profileId, CancellationToken ct) =>
        await db.SavedStates.Where(s => s.ProfileId == profileId && s.Game == game)
            .OrderBy(s => s.Name)
            .Select(s => new SavedStateInfo(s.Name, s.Version, s.UpdatedAt, s.Data.Length))
            .ToListAsync(ct);

    public Task<SavedStateView?> GetAsync(string game, Guid profileId, string name, CancellationToken ct) =>
        db.SavedStates.Where(s => s.ProfileId == profileId && s.Game == game && s.Name == name)
            .Select(s => new SavedStateView(s.Name, s.Version, s.UpdatedAt, s.Data))
            .FirstOrDefaultAsync(ct);

    /// <summary>
    /// Gemmer (opretter eller overskriver). Med <paramref name="expectedVersion"/> gemmes kun, hvis portalens udgave
    /// stadig har den version (0 = "findes ikke endnu"); ellers <see cref="SavedStateStatus.Conflict"/>.
    /// </summary>
    public async Task<SavedStateResult> SaveAsync(
        string game, Guid profileId, string name, JsonElement? data, long? expectedVersion, CancellationToken ct)
    {
        if (data is not { } json || json.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            return new(SavedStateStatus.Invalid, Error: "data mangler.");
        var raw = json.GetRawText();
        if (System.Text.Encoding.UTF8.GetByteCount(raw) > SavedState.MaxDataBytes)
            return new(SavedStateStatus.Invalid, Error: $"data må højst fylde {SavedState.MaxDataBytes / 1024} KB.");

        return await ProfileLock.RunAsync(db, profileId, new SavedStateResult(SavedStateStatus.Gone), async () =>
        {
            var now = clock.GetUtcNow();
            var state = await db.SavedStates.FirstOrDefaultAsync(s => s.ProfileId == profileId && s.Game == game && s.Name == name, ct);
            if (expectedVersion is { } expected && expected != (state?.Version ?? 0))
                return new SavedStateResult(SavedStateStatus.Conflict, state is null ? null : Info(state));

            if (state is null)
            {
                if (await db.SavedStates.CountAsync(s => s.ProfileId == profileId && s.Game == game, ct) >= SavedState.MaxPerProfilePerGame)
                    return new SavedStateResult(SavedStateStatus.TooMany,
                        Error: $"Der kan højst gemmes {SavedState.MaxPerProfilePerGame} ting pr. spiller i et spil. Slet en først.");
                state = new SavedState(game, profileId, name, raw, now);
                db.SavedStates.Add(state);
            }
            else
            {
                state.Change(raw, now);
            }
            await db.SaveChangesAsync(ct);
            return new SavedStateResult(SavedStateStatus.Saved, Info(state));
        }, ct);
    }

    public async Task<bool> DeleteAsync(string game, Guid profileId, string name, CancellationToken ct) =>
        await db.SavedStates.Where(s => s.ProfileId == profileId && s.Game == game && s.Name == name)
            .ExecuteDeleteAsync(ct) > 0;

    private static SavedStateInfo Info(SavedState s) => new(s.Name, s.Version, s.UpdatedAt, s.Data.Length);
}

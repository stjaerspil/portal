using Stjaerspil.Portal.Domain.Content;

namespace Stjaerspil.Portal.Domain.Play;

/// <summary>
/// En profils offentlige "vindue" i ét spil, fx gården som andre børn kan besøge. Højst ét pr. profil pr. spil.
/// Vises uden godkendelse, fordi det kun består af spillets egne ting (ingen titel, ingen fri tekst).
/// Den voksne styrer synligheden på profilen (<see cref="Accounts.Profile.ShowcaseVisible"/>), og admin kan skjule det.
/// </summary>
public sealed class Showcase
{
    public const int MaxDataBytes = 256 * 1024;

    /// <summary>Højst så mange gemninger pr. dansk døgn (mod endeløse omskrivninger).</summary>
    public const int MaxUpdatesPerDay = 60;

    private Showcase() { }

    public Showcase(string game, Guid profileId, DateTimeOffset now)
    {
        if (!ContentItem.IsValidKey(game, ContentItem.MaxGameLength)) throw new ArgumentException("Ugyldigt spil.", nameof(game));
        Id = Guid.CreateVersion7(now);
        Game = game;
        ProfileId = profileId;
        CreatedAt = now;
        UpdatedAt = now;
    }

    /// <summary>Vinduets eget id. Det er det andre spillere ser, aldrig profil-id'et.</summary>
    public Guid Id { get; private set; }

    public string Game { get; private set; } = "";
    public Guid ProfileId { get; private set; }
    public string Data { get; private set; } = "";
    public string? PreviewType { get; private set; }
    public byte[]? Preview { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Sat når admin har skjult vinduet. Ejeren ser det stadig selv.</summary>
    public DateTimeOffset? HiddenAt { get; private set; }

    public DateOnly UpdatesDay { get; private set; }
    public int UpdatesToday { get; private set; }

    /// <summary>Ny udgave. Falsk hvis døgnets loft er nået (intet ændres).</summary>
    public bool TryChange(string data, ContentPreview? preview, DateTimeOffset now)
    {
        if (string.IsNullOrEmpty(data) || System.Text.Encoding.UTF8.GetByteCount(data) > MaxDataBytes)
            throw new ArgumentException("Data er for store.", nameof(data));
        if (preview is not null && preview.Bytes.Length > ContentItem.MaxPreviewBytes)
            throw new ArgumentException("Billedet er for stort.", nameof(preview));

        var today = DanishDay.Of(now);
        if (UpdatesDay != today)
        {
            UpdatesDay = today;
            UpdatesToday = 0;
        }
        if (UpdatesToday >= MaxUpdatesPerDay) return false;

        UpdatesToday++;
        Data = data;
        PreviewType = preview?.ContentType;
        Preview = preview?.Bytes;
        UpdatedAt = now;
        return true;
    }

    public void Hide(DateTimeOffset now) => HiddenAt ??= now;
    public void Unhide() => HiddenAt = null;
}

using System.Text.RegularExpressions;

namespace Stjaerspil.Portal.Domain.Content;

/// <summary>
/// Noget et barn (eller den voksne) har lavet i et spil, fx en bane. Portalen ser data som uigennemsigtig JSON;
/// kun spillet forstår den. Andre kan kun se det, når en admin har godkendt det.
/// </summary>
public sealed partial class ContentItem
{
    public const int MaxTitleLength = 60;
    public const int MaxTypeLength = 32;
    public const int MaxGameLength = 63;
    public const int MaxDataBytes = 1024 * 1024;
    public const int MaxPreviewBytes = 200 * 1024;
    public const int MaxNoteLength = 200;

    private ContentItem() { }

    public ContentItem(string game, string type, Guid profileId, Guid accountId, string title, string data,
        ContentPreview? preview, DateTimeOffset now)
    {
        if (!IsValidKey(game, MaxGameLength)) throw new ArgumentException("Ugyldigt spil.", nameof(game));
        if (!IsValidKey(type, MaxTypeLength)) throw new ArgumentException("Ugyldig type.", nameof(type));
        Id = Guid.CreateVersion7(now);
        Game = game;
        Type = type;
        ProfileId = profileId;
        AccountId = accountId;
        CreatedAt = now;
        Change(title, data, preview, now);
    }

    public Guid Id { get; private set; }

    /// <summary>Spillets navn = subdomænet, fx "bane" for bane.stjaerspillet.dk.</summary>
    public string Game { get; private set; } = "";

    /// <summary>Spillets egen type, fx "bane" eller "tegning".</summary>
    public string Type { get; private set; } = "";

    /// <summary>Profilen der lavede det. Null når kontoen er slettet (godkendt indhold bliver liggende uden navn).</summary>
    public Guid? ProfileId { get; private set; }

    /// <summary>Kontoen (den voksne), så forælderen kan se og trække børnenes ting tilbage.</summary>
    public Guid? AccountId { get; private set; }

    public string Title { get; private set; } = "";
    public string Data { get; private set; } = "";
    public string? PreviewType { get; private set; }
    public byte[]? Preview { get; private set; }

    public ContentStatus Status { get; private set; } = ContentStatus.Pending;
    public string? ReviewNote { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }

    /// <summary>
    /// Skaberens navn som admin så det ved godkendelsen (kun hvis navnet måtte vises). Andre spillere ser kun dette,
    /// så et senere omdøbt navn ikke når ud til børnene uden godkendelse.
    /// </summary>
    public string? ApprovedCreatorName { get; private set; }

    /// <summary>Ny udgave fra skaberen: skal godkendes igen.</summary>
    public void Change(string title, string data, ContentPreview? preview, DateTimeOffset now)
    {
        var t = (title ?? "").Trim();
        if (t.Length is 0 or > MaxTitleLength || t.Any(char.IsControl))
            throw new ArgumentException($"Titlen skal være 1-{MaxTitleLength} tegn.", nameof(title));
        if (string.IsNullOrEmpty(data) || System.Text.Encoding.UTF8.GetByteCount(data) > MaxDataBytes)
            throw new ArgumentException("Data er for store.", nameof(data));
        if (preview is not null && preview.Bytes.Length > MaxPreviewBytes)
            throw new ArgumentException("Billedet er for stort.", nameof(preview));

        Title = t;
        Data = data;
        PreviewType = preview?.ContentType;
        Preview = preview?.Bytes;
        UpdatedAt = now;
        Status = ContentStatus.Pending;
        ReviewNote = null;
        ReviewedAt = null;
        ApprovedCreatorName = null;
    }

    public void Approve(DateTimeOffset now, string? shownCreatorName = null)
    {
        Review(ContentStatus.Approved, null, now);
        ApprovedCreatorName = string.IsNullOrWhiteSpace(shownCreatorName) ? null : shownCreatorName.Trim();
    }
    public void Reject(string? note, DateTimeOffset now) => Review(ContentStatus.Rejected, note, now);
    public void Hide(string? note, DateTimeOffset now) => Review(ContentStatus.Hidden, note, now);

    private void Review(ContentStatus status, string? note, DateTimeOffset now)
    {
        Status = status;
        ReviewNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim()[..Math.Min(note.Trim().Length, MaxNoteLength)];
        ReviewedAt = now;
    }

    /// <summary>Spil- og typenavne: små bogstaver, tal og bindestreg.</summary>
    public static bool IsValidKey(string? value, int maxLength) =>
        value is not null && value.Length <= maxLength && Key().IsMatch(value);

    [GeneratedRegex("^[a-z0-9](?:[a-z0-9-]*[a-z0-9])?$")]
    private static partial Regex Key();
}

public enum ContentStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
    Hidden = 3,
}

/// <summary>Et lille billede (PNG, JPEG eller WebP), som spillet sender med, så admin og andre kan se hvad det er.</summary>
public sealed record ContentPreview(string ContentType, byte[] Bytes)
{
    /// <summary>Læser "data:image/png;base64,..." og tjekker at bytes faktisk er det billedformat.</summary>
    public static bool TryParseDataUrl(string? dataUrl, out ContentPreview? preview)
    {
        preview = null;
        if (string.IsNullOrEmpty(dataUrl)) return false;
        var comma = dataUrl.IndexOf(',');
        if (comma < 0) return false;
        var header = dataUrl[..comma].ToLowerInvariant();
        var type = header switch
        {
            "data:image/png;base64" => "image/png",
            "data:image/jpeg;base64" => "image/jpeg",
            "data:image/webp;base64" => "image/webp",
            _ => null,
        };
        if (type is null) return false;

        var payload = dataUrl.AsSpan(comma + 1);
        if (payload.Length > (ContentItem.MaxPreviewBytes + 2) / 3 * 4 + 4) return false;
        var bytes = new byte[payload.Length * 3 / 4 + 3];
        if (!Convert.TryFromBase64Chars(payload, bytes, out var written)) return false;
        bytes = bytes[..written];
        if (written == 0 || written > ContentItem.MaxPreviewBytes || !HasMagic(type, bytes)) return false;

        preview = new ContentPreview(type, bytes);
        return true;
    }

    private static bool HasMagic(string type, byte[] b) => type switch
    {
        "image/png" => b.Length > 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47,
        "image/jpeg" => b.Length > 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF,
        "image/webp" => b.Length > 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F'
                        && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P',
        _ => false,
    };
}

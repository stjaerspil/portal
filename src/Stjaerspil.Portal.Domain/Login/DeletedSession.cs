namespace Stjaerspil.Portal.Domain.Login;

/// <summary>
/// Et login, der gjaldt, da kontoen blev slettet. Så kan appen få at vide, at børnenes spil også skal slettes på enheden, og
/// forveksler det aldrig med et login, der er udløbet, logget ud eller spærret. Kun loginets tilfældige nummer og dets frist:
/// hverken konto, mobilnummer, navn eller enhed. Slettes ved fristen, for derefter kan login-cookien ikke bruges til at spørge.
/// </summary>
public sealed class DeletedSession
{
    private DeletedSession() { }

    /// <summary>Samme nummer som <see cref="LoginSession.Id"/>.</summary>
    public Guid Id { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
}

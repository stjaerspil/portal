# Portalen: regler for arbejdet

Fælles login, profiler, bykort, "Alle spil" og det API, spillene bruger. Se [README.md](README.md) for opbygning og miljøvariabler,
[docs/portal-api-for-spil.md](docs/portal-api-for-spil.md) for API'et og [tools/kort/README.md](tools/kort/README.md) for kortet.

## Vaulten: slå op, og skriv ned

`stjaerspil/vault` er fælles hukommelse: beslutninger og hvorfor, faldgruber, et kort over hvert spil og portalen. Den er privat.
Find den her: `$STJAER_VAULT`, `../vault` eller `~/GIT/StjaerSpillet`. Ellers: `git clone https://github.com/stjaerspil/vault.git ../vault`.

- **Før en ny funktion eller et nyt spil:** `git pull --ff-only` i vaulten, læs dens `index.md`, og åbn de noter, opgaven rører.
- **Når du har lært noget, eller noget er besluttet:** skriv det ind efter vaultens `AGENTS.md`. Der pushes direkte til vaultens `main`
  med `tools/vault.py`, uden PR og uden at spørge. Er en note forkert, så ret den med det samme.
- Kan du ikke få fat i den (fx fordi repoet ikke er valgt i en cloud-session), så arbejd videre, og skriv i dit svar, hvad der skulle have været noteret.

## Regler

- **Repoet er offentligt.** Ingen rigtige telefonnumre, nøgler, navne eller oplysninger om børn i kode, tests, docs eller PR'er.
- Merge til `main` udgiver live. Tjek `https://stjaerspillet.dk/health` bagefter.
- Kun gratis og open source pakker. Licenstjekket skal være grønt.
- Spillene kører videre i børnenes browser i en ældre udgave: tilføj til API'et frem for at ændre eller fjerne.
- Intet et barn har skrevet, må vises for andre uden godkendelse. Det, der vises uden, må ikke have fri tekst.
- Nye slags personlige data kræver sletning sammen med barn og konto, en frist i `RetentionService` og en linje i `Content/privatliv.md`.
- `docs/acceptkrav.md` er historik. Er den uenig med koden, gælder koden.

## Kommandoer

```bash
dotnet run --project src/Stjaerspil.Portal.Web   # kræver PostgreSQL, se README; SMS'er ses på /dev/sms
dotnet test                                      # integrationstests kræver Docker, browsertests Chromium og WebKit
dotnet run tools/license-check.cs
```

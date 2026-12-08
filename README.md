# Stjær Spillet – portal

Portal med fælles login (SMS) og fælles indhold til børnespil på `*.stjaerspillet.dk`.
Kører på https://stjaerspillet.dk (`stjaerspil.dk` omdirigeres hertil).

## Struktur (clean architecture)

| Projekt | Ansvar |
|---|---|
| `src/Stjaerspil.Portal.Domain` | Entiteter og regler uden afhængigheder |
| `src/Stjaerspil.Portal.Application` | Use cases og interfaces (fx SMS-gateway) |
| `src/Stjaerspil.Portal.Infrastructure` | EF Core/PostgreSQL, eksterne tjenester |
| `src/Stjaerspil.Portal.Web` | Minimal API + Razor Pages, ingen npm/byggetrin |
| `tests/…UnitTests` | Unit tests |
| `tests/…IntegrationTests` | API-tests mod rigtig PostgreSQL (Testcontainers, kræver Docker) |

## Kør lokalt

```bash
docker run -d --name portal-db -e POSTGRES_USER=portal -e POSTGRES_PASSWORD=portal -e POSTGRES_DB=portal -p 5432:5432 postgres:18-alpine
dotnet run --project src/Stjaerspil.Portal.Web
```

Migrations køres automatisk ved opstart. Ny migration:

```bash
dotnet tool restore
dotnet ef migrations add <Navn> -p src/Stjaerspil.Portal.Infrastructure -s src/Stjaerspil.Portal.Infrastructure -o Persistence/Migrations
```

## Test og licenstjek

```bash
dotnet test                         # browsertests kræver Chromium: pwsh tests/Stjaerspil.Portal.BrowserTests/bin/Debug/net10.0/playwright.ps1 install chromium
dotnet run tools/license-check.cs   # efter restore; afviser pakker der ikke er gratis/open source
```

## Konfiguration (miljøvariabler i Coolify)

| Variabel | Formål |
|---|---|
| `ConnectionStrings__Portal` eller `DATABASE_URL` | PostgreSQL-forbindelse (Npgsql-format eller `postgres://`-URL, fx Coolifys interne URL) |
| `Portal__CanonicalHost` | Kanonisk værtsnavn (standard `stjaerspillet.dk`) |
| `Portal__RedirectHosts__0..n` | Værter der omdirigeres dertil (standard www.stjaerspillet.dk, stjaerspil.dk, www.stjaerspil.dk) |
| `Portal__CookieDomain` | Cookie-domæne for login (standard `.stjaerspillet.dk`) |
| `Portal__GameDomain` | Spil ligger på `https://<navn>.<GameDomain>` (standard `stjaerspillet.dk`). Kun dem må kalde spil-API'et |
| `FrontPage__Games__0..n__Place` / `__Name` / `__Url` | Spil på forsidens kort. `Place` er et af: `skolen`, `boernehaven`, `hallen`, `tavernaen`, `soeen`, `kirken`, `brugsen`, `bakkegaarden`, `legepladsen`, `borgen`. `Url` er `https://<navn>.stjaerspillet.dk/…` eller en lokal sti |
| `Content__AdminNoticeInterval` | Højst én admin-SMS om ventende indhold pr. interval (standard `01:00:00`) |
| `Content__MaxNewPerProfilePerDay` | Højst så mange nye ting pr. spiller pr. døgn (standard 30) |
| `Play__MaxGreetingsPerShowcasePerDay` | Højst så mange hilsner fra én spiller til ét vindue pr. døgn (standard 1) |
| `Sms__Provider` | `Fake` (standard, sender intet) eller `Inmobile` |
| `Inmobile__ApiKey` | Inmobile API-nøgle (kun i Coolify) |
| `Login__AdminPhones__0..n` | Mobilnumre med admin-rolle |
| `Login__MaxSmsPerDay` | Samlet SMS-loft pr. døgn (standard 200; admin-numre er undtaget) |
| `Login__MaxSmsPerPhonePerDay` | Højst så mange kode-SMS pr. nummer pr. døgn (standard 10, admin undtaget) |

Hemmeligheder ligger kun i Coolify, aldrig i repoet.

## Lokal login uden rigtige SMS'er

Lokalt (`Development`) bruges en falsk SMS-gateway. De "sendte" SMS'er kan ses på `/dev/sms`.

## Endpoints

- `/` forside med kort over Stjær (`wwwroot/js/kort.js`, `wwwroot/css/kort.css`)
- `/health` sundhed inkl. database (Coolify healthcheck)
- `/health/live` processen kører
- `/api/v1/mig` hvem spiller (til spillene, CORS for `https://*.stjaerspillet.dk`)
- `/api/v1/indhold` indholdslager for spillene (gem, hent, ret, slet; godkendelse)
- `/sdk/stjaer.js` lille JavaScript-hjælper til spillene
- `/min-side` den voksnes side: spillere, det de har lavet, sletning
- `/admin` godkendelseskø, brugere (spær) og SMS-forbrug (kun admin, når den voksne selv spiller)

## Spil

Se [docs/spil-guide.md](docs/spil-guide.md): Sådan kobler du et nyt spil på portalen. Testspillet ligger i `games/test`.

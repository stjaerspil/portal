# Acceptkrav

## PR 1: Skelet, CI, licenstjek, Dockerfile, database og live forside

- [x] Solution i .NET 10 med lagene Domain, Application, Infrastructure og Web (Razor Pages; minimal API-endpoints til spil kommer i PR 3).
- [x] CI på GitHub Actions: restore, licenstjek, build, unit- og integrationstests, migrations-tjek og Docker build.
- [x] Licenstjek afviser enhver NuGet-pakke (også transitive) uden en tilladt open source-licens.
- [x] Kun gratis/open source pakker og billeder (mcr.microsoft.com/dotnet, postgres).
- [x] EF Core med PostgreSQL; migrations køres automatisk ved opstart.
- [x] `/health` svarer `Healthy`, når databasen svarer; Coolify bruger den som healthcheck.
- [x] Forsiden viser overskriften "Stjær Spillet" på dansk (`lang="da"`), læsbar på telefon og iPad.
- [x] `www.stjaerspillet.dk`, `stjaerspil.dk` og `www.stjaerspil.dk` omdirigeres permanent til `stjaerspillet.dk` med sti bevaret (i appen; Cloudflare gør det også for stjaerspil.dk). Spil-subdomæner omdirigeres ikke.
- [x] Danske fejlsider (404 og 500).
- [x] Migrations venter på databasen ved opstart (genforsøg), i stedet for at crashe.
- [x] Basale sikkerhedsheadere (CSP, nosniff, X-Frame-Options, HSTS i produktion).
- [x] Ingen hemmeligheder i repoet; forbindelsesstreng kommer fra miljøvariabel.
- [ ] Kører live på https://stjaerspillet.dk via Coolify med gyldigt certifikat; `stjaerspil.dk` omdirigerer dertil.

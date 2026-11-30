# Sådan kobler du et nyt spil på portalen

Spillene er små, statiske web-apps på hver sit subdomæne, fx `https://bane.stjaerspillet.dk`.
Portalen (`https://stjaerspillet.dk`) står for login, profiler og (senere) gemte baner og godkendelse.
Spillet har ingen database, ingen login og ingen hemmeligheder.

## 1. Opret spillet

1. Lav en mappe i repoet, fx `games/bane/`, med `index.html`, JavaScript og CSS. Brug `games/test` som skabelon
   (den har en `Dockerfile` med nginx og en `nginx.conf` med sikkerheds-headers).
2. Opret en app i Coolify (samme projekt og environment som portalen):
   - Kilde: GitHub-repoet, branch `main`, base directory `/games/bane`, build pack Dockerfile, port `8080`.
   - Domæne: `https://bane.stjaerspillet.dk`. DNS har allerede `*.stjaerspillet.dk`, og Coolify laver certifikatet.
3. Spillets navn skal være ét ord med små bogstaver, tal og bindestreg. `www` er reserveret.
4. Sæt spillet på forsidens kort ved at give portalen tre miljøvariabler i Coolify og genstarte den (ingen kodeændring):
   - `FrontPage__Games__0__Place=hallen` (et af `skolen`, `boernehaven`, `hallen`, `tavernaen`, `soeen`, `kirken`, `brugsen`, `bakkegaarden`, `legepladsen`, `borgen`)
   - `FrontPage__Games__0__Name=Banespillet`
   - `FrontPage__Games__0__Url=https://bane.stjaerspillet.dk/`

   Næste spil bruger `__1__`, så `__2__` osv. Der kan være ét spil pr. sted.

## 2. Hvem spiller?

Indlæs hjælperen fra portalen og spørg, hvem der spiller:

```html
<script src="https://stjaerspillet.dk/sdk/stjaer.js"></script>
<script src="app.js"></script>
```

```js
const mig = await Stjaer.mig();
if (!mig.loggedIn) {
  // Vis en "Log ind"-knap. Efter login kommer brugeren tilbage til denne side.
  loginKnap.onclick = () => Stjaer.logInd();
} else if (mig.player) {
  vis(mig.player.avatarEmoji, mig.player.name ?? mig.player.avatarName);
}
skiftKnap.onclick = () => Stjaer.skiftSpiller(); // vælg et andet barn, og tilbage igen
```

Svaret fra `GET https://stjaerspillet.dk/api/v1/mig` (med `credentials: "include"`):

```json
{
  "loggedIn": true,
  "player": {
    "id": "0193f0d2-…",
    "avatar": "unicorn",
    "avatarEmoji": "🦄",
    "avatarName": "Enhjørning",
    "name": null,
    "isAdult": false
  },
  "roles": [],
  "links": {
    "portal": "https://stjaerspillet.dk",
    "login": "https://stjaerspillet.dk/log-ind",
    "choosePlayer": "https://stjaerspillet.dk/profil/vaelg"
  }
}
```

- `player` er `null`, hvis ingen er logget ind, eller den voksne ikke har lavet sin profil endnu.
- `player.id` er fast for profilen. Brug den, når spillet skal huske noget om spilleren.
- `name` er kun med, hvis den voksne har sagt ja til, at navnet må vises. Ellers er den `null`: vis figuren.
- `roles` er fx `["admin"]`, men kun når den voksne selv spiller (ikke når et barn bruger forælderens enhed).
- Spillet får aldrig mobilnummeret.

Links til portalen tager `?tilbage=<adresse i spillet>`. Portalen sender kun tilbage til `https://<navn>.stjaerspillet.dk`.

## 3. Gem ting (baner, tegninger …)

Portalen gemmer det spillerne laver. Spillet bestemmer selv formatet: `data` er bare JSON.
Alt nyt (og alt der rettes) skal godkendes af en admin, før andre kan se det. Admin får en SMS.

```js
// Gem: type er spillets eget ord (små bogstaver, tal, bindestreg). Billedet er valgfrit (PNG/JPEG/WebP, højst 200 KB).
const ny = await Stjaer.gem("bane", "Min første bane", { felter: [...] }, canvas.toDataURL("image/png"));
// ny.status === "pending"

// Hent: godkendte baner fra alle + spillerens egne (også dem der venter eller er afvist).
const { items } = await Stjaer.hent("bane");
// items[i] = { id, type, title, status, mine, creator: { avatar, avatarEmoji, name|null } | null, previewUrl, ... }

const bane = await Stjaer.hentEn(items[0].id);   // med bane.data
await Stjaer.ret(bane.id, "Ny titel", nyData, nytBillede);   // kun egne; skal godkendes igen
await Stjaer.slet(bane.id);                                    // kun egne
```

- `data` må højst fylde 1 MB (hele requesten højst 1,5 MB). Højst 30 nye ting pr. spiller pr. døgn.
- Hvert spil ser kun sit eget indhold (spillet afgøres af subdomænet).
- `status`: `pending` (venter), `approved` (godkendt), `rejected` (ikke godkendt), `hidden` (skjult af admin).
- `creator` er `null`, hvis kontoen er slettet: godkendte ting bliver liggende uden navn.
- `creator.name` på andres ting er navnet, som admin så ved godkendelsen (kun hvis det må vises). Omdøber spilleren sig, ser andre det gamle navn, indtil tingen godkendes igen.
- `previewUrl` kan bruges direkte i `<img src>`. Tilføj `https://stjaerspillet.dk` til `img-src` i spillets CSP.
- Fejl kommer som `{ "fejl": "…" }` på dansk; `Stjaer`-hjælperen kaster en `Error` med den tekst.
- Den voksne kan se og trække børnenes ting tilbage på Min side.

## 4. Regler for spillet

- Brug figuren (`avatarEmoji`) frem for tekst. Børnene på 7–8 år kan ikke nødvendigvis læse.
- Store knapper (mindst 48 px høje), ingen vandret scroll på telefon og iPad.
- Tillad portalen i spillets Content-Security-Policy: `script-src 'self' https://stjaerspillet.dk; connect-src https://stjaerspillet.dk; img-src 'self' data: https://stjaerspillet.dk`.
- Spillet må ikke logge cookies eller request-headers. Login-cookien gælder hele `.stjaerspillet.dk` og sendes derfor også til spillets server.
  nginx-opsætningen i `games/test` har `access_log off`.
- Ingen tredjeparts-scripts, trackere eller annoncer. Alt skal være gratis og open source.

## 5. Afprøv

Åbn `https://test.stjaerspillet.dk`: den viser, hvem der spiller, har knapperne "Log ind" og "Skift spiller",
og kan gemme en tilfældig stjerne i indholdslageret.
Lokalt testes hele flowet automatisk i `tests/Stjaerspil.Portal.BrowserTests/GameLoginTests.cs`
(portal og spil på to subdomæner, telefon og iPad).

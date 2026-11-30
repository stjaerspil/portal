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

## 3. Regler for spillet

- Brug figuren (`avatarEmoji`) frem for tekst. Børnene på 7–8 år kan ikke nødvendigvis læse.
- Store knapper (mindst 48 px høje), ingen vandret scroll på telefon og iPad.
- Tillad portalen i spillets Content-Security-Policy: `script-src 'self' https://stjaerspillet.dk; connect-src https://stjaerspillet.dk`.
- Spillet må ikke logge cookies eller request-headers. Login-cookien gælder hele `.stjaerspillet.dk` og sendes derfor også til spillets server.
  nginx-opsætningen i `games/test` har `access_log off`.
- Ingen tredjeparts-scripts, trackere eller annoncer. Alt skal være gratis og open source.

## 4. Afprøv

Åbn `https://test.stjaerspillet.dk`: den viser, hvem der spiller, og har knapperne "Log ind" og "Skift spiller".
Lokalt testes hele flowet automatisk i `tests/Stjaerspil.Portal.BrowserTests/GameLoginTests.cs`
(portal og spil på to subdomæner, telefon og iPad).

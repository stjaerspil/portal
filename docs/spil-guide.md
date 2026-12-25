# Sådan kobler du et nyt spil på portalen

Spillene er små, statiske web-apps på portalens eget domæne under hver sin sti, fx `https://stjaerspillet.dk/spil/bane/`.
Portalen (`https://stjaerspillet.dk`) står for login, profiler, gemte baner og godkendelse.
Spillet har ingen database, ingen login og ingen hemmeligheder.

Alt ligger på ét domæne, fordi en installeret app på iPad viser en browserbjælke, så snart man forlader domænet
(også til et subdomæne). Reglerne, som alle spil skal følge, står i `docs/spil-regler.md` i `stjaerspil/mini-games`.

## 1. Opret spillet

1. Små spil: lav en mappe i `stjaerspil/mini-games` (se `docs/nyt-spil.md` dér). Den er live på `/spil/<mappe>/`, når den er merget.
2. Større spil i eget repo: opret en app i Coolify (samme projekt og environment som portalen) med domænet
   `https://stjaerspillet.dk/spil/<navn>`. Coolify sender stien til appen og fjerner præfikset, så appen serverer spillet fra `/`.
3. Spillets navn skal være ét ord med små bogstaver, tal og bindestreg. Det bruges også som navn i indholdslageret.
4. Sæt spillet på forsidens kort ved at give portalen tre miljøvariabler i Coolify og genstarte den (ingen kodeændring):
   - `FrontPage__Games__0__Place=hallen` (et af `skolen`, `boernehaven`, `hallen`, `tavernaen`, `soeen`, `kirken`, `brugsen`, `bakkegaarden`, `legepladsen`, `borgen`, `gamleskole`, `bondegaarden`, `spejderhytten`, `baalhytten`, `engsoeen`)
   - `FrontPage__Games__0__Name=Banespillet`
   - `FrontPage__Games__0__Url=/spil/bane/` (en sti med skråstreg til sidst, ikke en fuld adresse)

   Næste spil bruger `__1__`, så `__2__` osv. Der kan være ét spil pr. sted.

## 2. Hvem spiller?

Indlæs hjælperen fra portalen og spørg, hvem der spiller:

```html
<script src="/sdk/stjaer.js"></script>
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

Svaret fra `GET /api/v1/mig`:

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

Links til portalen tager `?tilbage=<sti i spillet>`, fx `/spil/bane/?id=3`. Portalen sender kun tilbage til stier på sit eget domæne.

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
- Hvert spil har sit eget indhold. Spillet afgøres af stien (`/spil/<navn>/`), som `Stjaer` sender i headeren `X-Stjaer-Spil`.
- `status`: `pending` (venter), `approved` (godkendt), `rejected` (ikke godkendt), `hidden` (skjult af admin).
- `creator` er `null`, hvis kontoen er slettet: godkendte ting bliver liggende uden navn.
- `creator.name` på andres ting er navnet, som admin så ved godkendelsen (kun hvis det må vises). Omdøber spilleren sig, ser andre det gamle navn, indtil tingen godkendes igen.
- `previewUrl` kan bruges direkte i `<img src>`.
- Fejl kommer som `{ "fejl": "…" }` på dansk; `Stjaer`-hjælperen kaster en `Error` med den tekst.
- Den voksne kan se og trække børnenes ting tilbage på Min side.

## 3b. Gemt spil, vinduer og hilsner

- **Gemt spil** (`Stjaer.hentGemt/gemGemt`): spillerens egen, private tilstand, som følger profilen til en anden enhed. Ingen godkendelse.
- **Vindue** (`Stjaer.gemVindue/hentVinduer`): det spilleren viser frem for andre, fx sin gård. Synligt uden godkendelse,
  så der må ikke være fri tekst i det. Den voksne kan slå synligheden fra på Min side, og admin kan skjule et vindue.
- **Hilsner** (`Stjaer.sendHilsen/hentHilsner`): en fast kode til en andens vindue, fx `hjerte` eller `vand:mark-3`. Én pr. vindue pr. dag.

Se `docs/portal-api-for-spil.md` for felter, grænser og eksempler.

## 4. Regler for spillet

- Brug figuren (`avatarEmoji`) frem for tekst. Børnene på 7–8 år kan ikke nødvendigvis læse.
- Store knapper (mindst 48 px høje), ingen vandret scroll på telefon og iPad.
- Spillets Content-Security-Policy behøver kun `'self'`: `script-src 'self'; connect-src 'self'; img-src 'self' data:`.
- Relative stier til egne filer, præfikset `stjaer:<spil>:` på alt i `localStorage`, intet eget manifest og ingen service worker
  (se `docs/spil-regler.md` i mini-games).
- Spillet må ikke logge cookies eller request-headers. Login-cookien gælder hele domænet og sendes derfor også til spillets server.
  nginx-opsætningen i `games/test` har `access_log off`.
- Ingen tredjeparts-scripts, trackere eller annoncer. Alt skal være gratis og open source.

## 5. Afprøv

Åbn et af spillene, fx `https://stjaerspillet.dk/spil/mini/klokkeringeren/`: topbjælken viser, hvem der spiller, og har "Log ind" eller "Skift spiller".
Testspillet (kilden i `games/test`) ligger på `/spil/test/` og bruges af `tests/Stjaerspil.Portal.BrowserTests/GameLoginTests.cs`
til at afprøve login, skift spiller og indholdslageret. Subdomæner (`<navn>.stjaerspillet.dk`) er ikke længere understøttet (17/12-2026):
portalen har ingen CORS, og "tilbage" efter login er altid en sti.

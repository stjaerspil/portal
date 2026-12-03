# Portalens API for spil (til AI-kodeagenter)

Denne fil beskriver præcist, hvad portalen `https://stjaerspillet.dk` tilbyder et spil i dag.
Den er skrevet til en AI-agent, der bygger et spil. Alle spil ligger på portalens eget domæne under hver sin sti,
fx Borgvogterne på `https://stjaerspillet.dk/spil/borg/`. Reglerne for det (relative stier, præfiks på `localStorage`,
intet manifest, ingen service worker) står i `docs/spil-regler.md` i `stjaerspil/mini-games` og gælder alle spil.
Alt herunder findes i koden (`src/Stjaerspil.Portal.Web/Api/GameApi.cs`, `ContentApi.cs`, `wwwroot/sdk/stjaer.js`),
medmindre det står under "Findes IKKE endnu".

## Kort overblik

| Behov | Findes? | Hvordan |
| --- | --- | --- |
| Hvem spiller (profil-id, figur, evt. navn) | Ja | `GET /api/v1/mig` / `Stjaer.mig()` |
| Log ind / skift spiller | Ja | Redirect til portalen: `Stjaer.logInd()`, `Stjaer.skiftSpiller()` |
| Gem, hent, ret og slet baner (eller andet spillerskabt indhold) | Ja | `/api/v1/indhold` / `Stjaer.gem/hent/hentEn/ret/slet` |
| Forhåndsbillede til en bane | Ja | `preview` som data-URL, hentes via `previewUrl` |
| Godkendelseskø (admin godkender før andre ser det) | Ja | Automatisk. Spillet kan ikke omgå den |
| Score, highscore, point, trofæer | **Nej** | Ikke implementeret. Se "Findes IKKE endnu" |
| Privat gemt spiltilstand (savegame, fremskridt) | **Nej** | Ikke implementeret. Brug `localStorage` |
| Log ud fra spillet | **Nej** | Kun på portalen |

Grundregler:

- Spillet er statisk: ingen egen database, intet eget login, ingen hemmeligheder eller API-nøgler.
- Alle kald går fra browseren til `/api/v1/...` på samme domæne som spillet (same-origin). Brug `Stjaer` (SDK'en).
- Spillets navn er stien: `https://stjaerspillet.dk/spil/borg/` er spillet `borg`. SDK'en sender navnet i headeren
  `X-Stjaer-Spil`, og portalen holder hvert spils indhold for sig. Kalder du API'et uden om SDK'en, skal du selv sende headeren.
- Navnet er det samme som det gamle subdomæne (`borg.stjaerspillet.dk` blev til `/spil/borg/`), så gemt indhold følger med.
- JSON-felter er camelCase. Tider er ISO 8601 i UTC. Id'er er GUID'er.
- Svar har `Cache-Control: no-store`.

## SDK'en

Portalen serverer en lille hjælper. Der er ingen npm-pakke og intet build-trin.

```html
<script src="/sdk/stjaer.js"></script>
<script src="game.js"></script>
```

Den lægger `window.Stjaer` på siden. Portalens adresse udledes af scriptets egen `src`, og spillets navn af sidens sti.

| Funktion | HTTP-kald | Returnerer |
| --- | --- | --- |
| `Stjaer.mig()` | `GET /mig` | `Promise<Mig>` |
| `Stjaer.logInd()` | redirect til `/log-ind?tilbage=<nuværende side>` | intet (siden forlades) |
| `Stjaer.skiftSpiller()` | redirect til `/profil/vaelg?tilbage=<nuværende side>` | intet (siden forlades) |
| `Stjaer.hent(type?)` | `GET /indhold[?type=...]` | `Promise<{ items: Indhold[] }>` uden `data` |
| `Stjaer.hentEn(id)` | `GET /indhold/{id}` | `Promise<Indhold>` med `data` |
| `Stjaer.gem(type, title, data, preview?)` | `POST /indhold` | `Promise<Indhold>` (status `pending`) |
| `Stjaer.ret(id, title, data, preview?)` | `PUT /indhold/{id}` | `Promise<Indhold>` (status `pending` igen) |
| `Stjaer.slet(id)` | `DELETE /indhold/{id}` | `Promise<null>` |
| `Stjaer.api(path, options)` | vilkårligt kald under `/api/v1` | `Promise<any>` |
| `Stjaer.portal` | | `"https://stjaerspillet.dk"` |
| `Stjaer.spil` | | spillets navn ud fra stien, fx `"borg"` på `/spil/borg/` (ellers `null`) |

Ved fejl (HTTP-status uden for 2xx) afviser promiset med en `Error`, hvor `message` er portalens danske
fejltekst (feltet `fejl`), og `error.status` er HTTP-statuskoden. Netværksfejl giver browserens egen `TypeError`.

I `stjaerspil/mini-games` findes desuden `shared/stjaer-ui.js` (topbjælke med hjem, lyd og figur/log ind) og
`shared/stjaer-lyd.js` (lyde). De er kun UI og lyd oven på `Stjaer`; de tilføjer ingen API-funktioner.

## Login og session

- Login sker kun på portalen med SMS-kode til en voksens mobilnummer. Spillet ser aldrig nummeret eller koden.
- Portalen sætter cookien `stj_login` (HttpOnly, Secure, SameSite=Lax, 180 dage).
  Den gælder portalen og alle spil på domænet. Spillet kan ikke læse den fra JavaScript, og skal ikke.
- Den valgte spiller (profil) ligger i cookien `stj_profil` på samme domæne og huskes også 180 dage.
  Er der ikke valgt nogen, bruges den voksnes egen profil.
- En konto er én voksen med egen profil og 0 eller flere børneprofiler. Indhold ejes af profilen.
- SMS-login er åbent for alle danske mobilnumre. Spillet skal stadig virke fuldt ud uden login.

Sådan sender du spilleren til login og tilbage igen:

```js
Stjaer.logInd();        // /log-ind?tilbage=/spil/borg/...
Stjaer.skiftSpiller();  // /profil/vaelg?tilbage=/spil/borg/...
```

`tilbage` skal være en sti på domænet, fx `/spil/borg/?bane=3` (højst 1000 tegn, ikke en fuld adresse), ellers ignoreres den.
Siden genindlæses, når spilleren kommer tilbage, så gem igangværende arbejde i `localStorage` før redirect.

## Hvem spiller: `GET /api/v1/mig`

Kræver ikke login. Svarer altid 200.

```js
const mig = await Stjaer.mig();
```

```json
{
  "loggedIn": true,
  "player": {
    "id": "0193f0d2-7c1e-7a55-9d0a-3f0e8b6c2a11",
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

| Tilstand | `loggedIn` | `player` |
| --- | --- | --- |
| Ikke logget ind | `false` | `null` |
| Logget ind, men ingen profil oprettet endnu (eller den valgte profil er slettet) | `true` | `null` |
| Logget ind med aktiv profil | `true` | objekt |

- `player.id`: profilens faste id. Brug det som nøgle, når spillet husker noget lokalt om spilleren.
- `player.avatar`: en af `fox`, `bear`, `cat`, `dog`, `rabbit`, `frog`, `owl`, `lion`, `panda`, `unicorn`, `dragon`, `robot`.
  `avatarEmoji` og `avatarName` (dansk) følger med, så spillet ikke behøver en tabel.
- `player.name`: fornavnet, men kun hvis den voksne har tilladt, at navnet vises. Ellers `null`. Vis så figuren.
- `player.isAdult`: `true` når det er den voksnes egen profil.
- `roles`: `["admin"]` kun når en admin spiller som sin egen voksenprofil. Ellers tom.

Typisk opstart:

```js
const mig = await Stjaer.mig().catch(() => ({ loggedIn: false, player: null, roles: [] }));
if (mig.player) {
  visSpiller(mig.player.avatarEmoji, mig.player.name ?? mig.player.avatarName);
} else {
  // Spillet skal kunne spilles uden login. Vis en log ind-knap med et ikon, ikke kun tekst.
  loginKnap.onclick = () => (mig.loggedIn ? Stjaer.skiftSpiller() : Stjaer.logInd());
}
```

## Indholdslageret: `/api/v1/indhold`

Her gemmer spillet det, spillerne laver, og som andre skal kunne se: typisk baner.
Portalen forstår ikke indholdet. `data` er spillets egen JSON og kommer uændret tilbage.

### Objektet `Indhold`

```json
{
  "id": "0193f0d2-9a44-7b10-8c3e-52a1d0f7e6b9",
  "type": "bane",
  "title": "Min første borg",
  "status": "pending",
  "mine": true,
  "creator": { "avatar": "fox", "avatarEmoji": "🦊", "name": null },
  "createdAt": "2026-11-30T19:20:11.123+00:00",
  "updatedAt": "2026-11-30T19:20:11.123+00:00",
  "previewUrl": "https://stjaerspillet.dk/api/v1/indhold/0193f0d2-9a44-7b10-8c3e-52a1d0f7e6b9/billede",
  "data": { "version": 1, "felter": [] },
  "reviewNote": null
}
```

- `status`: `pending` (venter på admin), `approved` (alle kan se det), `rejected` (afvist), `hidden` (skjult af admin).
- `mine`: `true` hvis den aktive profil har lavet det.
- `creator`: figur og evt. navn. Der er bevidst intet profil-id. `null` hvis skaberens konto er slettet
  (godkendt indhold bliver liggende uden skaber). På andres indhold er `name` det navn, admin så ved godkendelsen.
- `previewUrl`: `null` hvis der ikke er noget billede.
- `data`: kun med i svar på ét element (`hentEn`, `gem`, `ret`). I lister er den `null`.
- `reviewNote`: admins korte besked ved afvisning. Kun synlig for skaberen selv.

### Synlighed (håndhæves af portalen)

| Hvem spørger | Ser |
| --- | --- |
| Ikke logget ind | Kun `approved` |
| Logget ind spiller | `approved` fra alle + alt den aktive profil selv har lavet, uanset status |
| Admin (som voksenprofil) | Alt |

Søskende på samme konto ser ikke hinandens ventende ting i spillet. Den voksne kan se og slette børnenes ting på Min side på portalen.

### Hent liste: `GET /api/v1/indhold?type=bane`

Kræver ikke login. `type` er valgfri. Giver højst de 100 nyeste, nyeste først. Der er ingen paginering,
søgning eller sortering. Listen indeholder ikke `data`.

En admin, der spiller som sin egen voksenprofil, får også andres ventende, afviste og skjulte ting i listen
(til fx en prøv-knap før godkendelse) og kan hente `data` for dem. Også her gælder loftet på de 100 nyeste,
så er der flere end 100 for spillet og typen, kommer de ældste ikke med.

```js
const { items } = await Stjaer.hent("bane");
const andres = items.filter(b => !b.mine);                       // alle godkendte fra andre
const mineVentende = items.filter(b => b.mine && b.status === "pending");
```

### Hent én: `GET /api/v1/indhold/{id}`

Kræver ikke login for godkendt indhold. Giver 404, hvis den ikke findes, ikke er synlig, eller hører til et andet spil.

```js
const bane = await Stjaer.hentEn(id);
startBane(bane.data);
```

### Hent billede: `GET /api/v1/indhold/{id}/billede`

Svarer med selve billedet (PNG, JPEG eller WebP). Kræver ingen `Origin`, så `previewUrl` kan sættes direkte i `<img src>`.
Synligheden tjekkes stadig, og cookien sendes med, så spillerens egne ventende billeder også vises.

### Gem ny: `POST /api/v1/indhold`

Kræver login og en aktiv profil. Svarer 201 med det gemte element. Status er altid `pending`, og admin får en SMS.

```js
const ny = await Stjaer.gem(
  "bane",                          // type: spillets eget ord
  "Min første borg",               // title
  { version: 1, felter: [...] },   // data: vilkårlig JSON
  canvas.toDataURL("image/webp", 0.8)  // preview: valgfri
);
```

Body som rå HTTP:

```json
{ "type": "bane", "title": "Min første borg", "data": { "version": 1 }, "preview": "data:image/png;base64,iVBORw0..." }
```

Grænser og validering:

| Felt | Regel |
| --- | --- |
| `type` | Påkrævet. Små bogstaver, tal og bindestreg (`^[a-z0-9]([a-z0-9-]*[a-z0-9])?$`), højst 32 tegn |
| `title` | Påkrævet. 1 til 60 tegn efter trim, ingen kontroltegn |
| `data` | Påkrævet, må ikke være `null`. Højst 1 MB (1.048.576 bytes) som UTF-8 JSON-tekst (ellers 400) |
| `preview` | Valgfri. Data-URL med base64: `image/png`, `image/jpeg` eller `image/webp`. Højst 200 KB afkodet. Indholdet tjekkes |
| Hele requesten | Højst 1,5 MB (1.572.864 bytes), også for `PUT` (ellers 413) |
| Antal | Højst 30 nye pr. profil pr. døgn (ellers 429). Tælles over de seneste 24 timer og på tværs af alle spil og typer |

Der er intet loft over, hvor mange ting der må vente på godkendelse.

### Ret: `PUT /api/v1/indhold/{id}`

Kun eget indhold (samme profil, samme spil). Body er `{ title, data, preview }`. `type` kan ikke ændres.

```js
await Stjaer.ret(bane.id, "Ny titel", nyData, nytBillede);
```

Vigtigt:

- Enhver rettelse sætter status tilbage til `pending`. En godkendt bane forsvinder altså for andre, indtil admin har godkendt den igen.
- Hele elementet erstattes. Sender du ikke `preview`, fjernes det gamle billede.
- Rettelser har også et døgnloft (60 pr. profil). Overskrides det, svarer portalen 400 med en dansk tekst (ikke 429).
- Gem derfor ikke automatisk ved hver ændring. Gem kun, når spilleren trykker "færdig".

### Slet: `DELETE /api/v1/indhold/{id}`

Kun eget indhold. Svarer 204. `Stjaer.slet(id)` giver `null`.

## Fejl og statuskoder

Fejl fra API'et er JSON: `{ "fejl": "dansk tekst" }`. Teksten er skrevet til brugeren, men børnene kan ikke læse, så vis også et ikon.

| Status | Hvornår | Body |
| --- | --- | --- |
| 400 | `/indhold` kaldt uden gyldig spil-`Origin` (fx åbnet direkte i browseren, eller fra `localhost`) | `{ fejl }` |
| 400 | Ugyldig `type`, `title`, `data` eller `preview`; eller døgnloftet for rettelser er nået | `{ fejl }` |
| 401 | `POST`, `PUT` eller `DELETE` uden login eller uden aktiv profil | `{ fejl: "Log ind og vælg en spiller først." }` |
| 403 | Skrivende kald fra ukendt `Origin`, eller body der ikke er `application/json` | tom |
| 404 | Findes ikke, er ikke synligt, hører til et andet spil, eller er ikke dit (ved ret/slet) | `{ fejl }` |
| 413 | Request over 1,5 MB | ikke nødvendigvis JSON |
| 429 | Over 30 nye pr. profil pr. døgn | `{ fejl }` |

Læsekald (`GET`) giver aldrig 401. Uden login får man bare det offentlige udsnit.

```js
try {
  await Stjaer.gem("bane", titel, data, billede);
} catch (e) {
  if (e.status === 401) Stjaer.logInd();          // husk at gemme kladden i localStorage først
  else if (e.status === 429) visIkon("prøv-i-morgen");
  else visFejl(e.message);
}
```

## Samme domæne og sikkerhed

- Spillet og portalen har samme origin (`https://stjaerspillet.dk`). Der er derfor ingen CORS og ingen preflight.
- `GET`-kald har ingen `Origin`-header; portalen kender spillet på headeren `X-Stjaer-Spil` (små bogstaver, tal og bindestreg).
  Uden headeren svarer indholdslageret `400`.
- Skrivende kald (`POST`, `PUT`, `DELETE`) skal komme fra portalens egen origin og have `Content-Type: application/json`,
  ellers `403`. Det sker af sig selv fra et spil på domænet.
- Spillets Content-Security-Policy behøver kun `'self'`:
  `default-src 'self'; script-src 'self'; connect-src 'self'; style-src 'self'; img-src 'self' data:`.
- Der er ingen isolation mellem spil på samme domæne: de deler `localStorage` og kan kalde API'et som spilleren.
  Derfor ligger der kun vores egne spil på domænet, og alt i browserens lager skal have spillets præfiks
  (`stjaer:<spil>:...`, se `docs/spil-regler.md` i mini-games).
- Login-cookien sendes også til spillets egen server (samme domæne). Spillets server må ikke logge cookies eller request-headers.
- Lokal udvikling: uden portalen findes `/sdk/stjaer.js` ikke, og `window.Stjaer` mangler. Byg spillet, så det virker
  uden (ingen spiller, intet gemt indhold), eller kør portalen lokalt og servér spillet under `/spil/<navn>/` på samme vært.
- Gamle subdomæner (`https://<navn>.stjaerspillet.dk`) virker indtil videre stadig med CORS og `credentials: "include"`,
  hvor spillet kendes på `Origin`. De udfases; nye spil må ikke bruge dem.

## Findes IKKE endnu

Disse ting har portalen ingen endpoints til i dag. Kald dem ikke, og opfind ikke adresser til dem.

- **Score, highscore og ranglister.** Ingen endpoints, ingen tabeller.
- **Point og trofæer på tværs af spil.** Planlagt som en senere fælles funktion i portalen, men ikke designet eller bygget.
- **Privat gemt spiltilstand** (fremskridt, oplåste baner, indstillinger pr. spiller). Ikke bygget.
- **Bedømmelse, likes eller antal spilninger** på baner. Ikke bygget.
- **Paginering, søgning og sortering** i indholdslisten. Kun de 100 nyeste.
- **Log ud via API.** Sker kun på portalen.
- **Server til server-kald, API-nøgler og webhooks.** Findes ikke. Alt går gennem spillerens browser.

Hvad spillet gør i stedet, indtil det findes:

```js
// Score og fremskridt: gem lokalt på enheden, pr. profil.
const noegle = `stjaer:borg:${mig.player?.id ?? "gaest"}:fremskridt`;   // altid præfikset stjaer:<spil>:
localStorage.setItem(noegle, JSON.stringify({ bedsteScore: 1200, klaredeBaner: ["a", "b"] }));
```

Brug ikke indholdslageret til score eller fremskridt. Hvert `gem` og `ret` lander i admins godkendelseskø,
udløser en SMS til admin og tæller i døgnloftet. Saml i stedet score-koden bag én lille funktion i spillet,
så den kan skiftes til et portal-endpoint, når det kommer.

## Tjekliste for et nyt spil

1. Spillet ligger på `https://stjaerspillet.dk/spil/<navn>/`, indlæser `/sdk/stjaer.js` og følger `docs/spil-regler.md` i mini-games.
2. Kald `Stjaer.mig()` ved start, og tål at den fejler eller giver `player: null`.
3. Spillet kan spilles uden login. Login kræves kun for at gemme baner.
4. Giv `data` et `version`-felt, så formatet kan ændres senere. Hold `data` under 1 MB og billedet under 200 KB.
5. Vis spillerens egne baner med status (venter, godkendt, afvist) som ikoner, og andres godkendte baner med skaberens figur.
6. Gem kladder i `localStorage`, og send først til portalen, når spilleren er færdig.
7. Vis figur og ikoner frem for tekst. Spillerne er 7 til 8 år og kan ikke nødvendigvis læse.

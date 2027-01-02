# Portalens API for spil (til AI-kodeagenter)

Denne fil beskriver præcist, hvad portalen `https://stjaerspillet.dk` tilbyder et spil i dag.
Den er skrevet til en AI-agent, der bygger et spil. Alle spil ligger på portalens eget domæne under hver sin sti,
fx Tog på `https://stjaerspillet.dk/spil/tog/`. Reglerne for det (relative stier, præfiks på `localStorage`,
intet manifest, ingen service worker) står i `docs/game-rules.md` i `stjaerspil/games` og gælder alle spil.
Alt herunder findes i koden (`src/Stjaerspil.Portal.Web/Api/GameApi.cs`, `StatedPlayer.cs`, `PlayerApi.cs`, `ContentApi.cs`, `SavedStateApi.cs`, `ShowcaseApi.cs`,
`wwwroot/sdk/stjaer.js`),
medmindre det står under "Findes IKKE endnu".

## Kort overblik

| Behov | Findes? | Hvordan |
| --- | --- | --- |
| Hvem spiller (profil-id, figur, evt. navn) | Ja | `GET /api/v1/mig` / `Stjaer.mig()` |
| Log ind / skift spiller | Ja | Redirect til portalen: `Stjaer.logInd()`, `Stjaer.skiftSpiller()` |
| Gem, hent, ret og slet baner (eller andet spillerskabt indhold) | Ja | `/api/v1/indhold` / `Stjaer.gem/hent/hentEn/ret/slet` |
| Forhåndsbillede til en bane | Ja | `preview` som data-URL, hentes via `previewUrl` |
| Godkendelseskø (admin godkender før andre ser det) | Ja | Automatisk. Spillet kan ikke omgå den |
| Rangliste: hver spillers bedste point i spillet eller pr. bane (top 100) | Ja | `/api/v1/leaderboard` / `Stjaer.sendPoint/hentRangliste` |
| Statistik: hver spillet runde, også uden login | Ja | `POST /api/v1/rounds` / `Stjaer.sendRunde` |
| Statistik fra appen til iPad og iPhone | Ja | `POST /api/v1/app/visits` og `/api/v1/app/rounds` |
| Statistik: hvor mange der åbner spillet, og hvor længe | Ja | Sker af sig selv, når SDK'en er indlæst (`POST /api/v1/visits`) |
| Stjerner på tværs af spil (siden "Mine stjerner") | Ja | `POST /api/v1/stars` / `Stjaer.sendStjerner`. Appen henter dem med `GET /api/v1/stars` |
| Privat gemt spiltilstand (savegame, fremskridt), som følger profilen til en anden enhed | Ja | `/api/v1/gemt` / `Stjaer.hentGemt/gemGemt/sletGemt/gemtListe` |
| Offentligt "vindue" pr. profil (fx en gård, andre kan besøge), uden godkendelse | Ja | `/api/v1/vindue` / `Stjaer.gemVindue/hentVinduer/hentVindue/mitVindue/sletVindue` |
| Hilsner mellem spillere (faste koder, ingen tekst) | Ja | `/api/v1/vindue/{id}/hilsen`, `/api/v1/hilsner` / `Stjaer.sendHilsen/hentHilsner` |
| Et kald siger selv, hvilken spiller det gælder | Ja | headeren `X-Stjaer-Spiller` |
| Kontoens spillere (til appens "Hvem spiller?") | Ja | `GET /api/v1/players` |
| Log ud på denne enhed (til appens "Log ud") | Ja | `DELETE /api/v1/session` |
| Log ud fra et spil på hjemmesiden | **Nej** | Kun på portalen |

Grundregler:

- Spillet er statisk: ingen egen database, intet eget login, ingen hemmeligheder eller API-nøgler.
- Alle kald går fra browseren til `/api/v1/...` på samme domæne som spillet (same-origin). Brug `Stjaer` (SDK'en).
- Spillets navn er stien: `https://stjaerspillet.dk/spil/tog/` er spillet `tog`. SDK'en sender navnet i headeren
  `X-Stjaer-Spil`, og portalen holder hvert spils indhold for sig. Kalder du API'et uden om SDK'en, skal du selv sende headeren.
- Hedder adressen noget andet end spillet, står navnet i siden: `<meta name="stjaer-spil" content="orm">` før SDK'en på
  `/spil/ormen/`. Navnet ændres aldrig, for gemte data, delte baner og top 100 hører til det.
- Navnet er det samme som det gamle subdomæne (`tog.stjaerspillet.dk` blev til `/spil/tog/`), så gemt indhold følger med.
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
| `Stjaer.gemtListe()` | `GET /gemt` | `Promise<{ items: GemtInfo[] }>` |
| `Stjaer.hentGemt(navn, spiller?)` | `GET /gemt/{navn}` | `Promise<Gemt \| null>` (`null` hvis intet er gemt) |
| `Stjaer.gemGemt(navn, data, version?, spiller?)` | `PUT /gemt/{navn}` | `Promise<GemtInfo>` |
| `Stjaer.sletGemt(navn)` | `DELETE /gemt/{navn}` | `Promise<null>` |
| `Stjaer.hentVinduer()` | `GET /vindue` | `Promise<{ items: Vindue[] }>` uden `data` |
| `Stjaer.hentVindue(id)` | `GET /vindue/{id}` | `Promise<Vindue>` med `data` |
| `Stjaer.mitVindue()` | `GET /vindue/mit` | `Promise<Vindue \| null>` med `data` |
| `Stjaer.gemVindue(data, preview?, spiller?)` | `PUT /vindue` | `Promise<Vindue>` |
| `Stjaer.sletVindue()` | `DELETE /vindue` | `Promise<null>` |
| `Stjaer.sendHilsen(vindueId, kode, spiller?)` | `POST /vindue/{id}/hilsen` | `Promise<null>` |
| `Stjaer.hentHilsner(efterId?, spiller?)` | `GET /hilsner[?efter=...]` | `Promise<{ items: Hilsen[] }>` |
| `Stjaer.api(path, options)` | vilkårligt kald under `/api/v1` | `Promise<any>` |
| `Stjaer.portal` | | `"https://stjaerspillet.dk"` |
| `Stjaer.spil` | | spillets faste navn: `<meta name="stjaer-spil" content="orm">` i siden, ellers ud fra stien, fx `"tog"` på `/spil/tog/` (ellers `null`) |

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
Stjaer.logInd();        // /log-ind?tilbage=/spil/tog/...
Stjaer.skiftSpiller();  // /profil/vaelg?tilbage=/spil/tog/...
```

`tilbage` skal være en sti på domænet, fx `/spil/tog/?bane=3` (højst 1000 tegn, ikke en fuld adresse), ellers ignoreres den.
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
    "isAdult": false,
    "figur": "/figur/unicorn-7-1-7-6.svg",
    "showcaseVisible": true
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
- `player.figur`: barnets tegnede figur som SVG på samme oprindelse som spillene (`<img src="/figur/....svg">`). Vis den i stedet for emoji.
  Adressen ændrer sig, når figuren ændres, og billedet må caches for altid. Figuren bygges af dyr, farve, hovedpynt, ting og baggrund
  (tegnekoden ligger i `tools/figur/`).
- `player.avatar`: figurens dyr, en af `fox`, `bear`, `cat`, `dog`, `rabbit`, `frog`, `owl`, `lion`, `panda`, `unicorn`, `dragon`, `robot`,
  `cow`, `pig`, `horse`, `penguin`, `dino`, `squirrel`, `seal`, `tiger`. `avatarEmoji` og `avatarName` (dansk) følger med for ældre spil.
- `player.name`: fornavnet, men kun hvis den voksne har tilladt, at navnet vises. Ellers `null`. Vis så figuren.
- `player.isAdult`: `true` når det er den voksnes egen profil.
- `player.showcaseVisible`: `false`, når den voksne har slået fra, at andre må se det, spilleren bygger. Send så ikke noget vindue
  (`gemVindue`). Portalen tager stadig imod det, men viser det ikke for andre.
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

## Sig selv, hvilken spiller kaldet gælder: `X-Stjaer-Spiller`

Uden headeren gælder kaldet den spiller, der er valgt på enheden (cookien `stj_profil`). Med den gælder kaldet præcis den spiller,
du skriver. Så kan et barns ting ikke havne hos en søskende, hvis der skiftes spiller, mens kaldet er på vej.

```js
const mig = await Stjaer.mig();
await Stjaer.gemGemt("gaard", data, version, mig.player.id);
```

`hentGemt`, `gemGemt`, `gemVindue`, `sendHilsen` og `hentHilsner` tager id'et som sidste felt. Brug id'et på den, tingene hører til, og spørg ikke
igen lige før kaldet. I andre kald sættes headeren selv: `Stjaer.api(path, { headers: { "X-Stjaer-Spiller": id } })`.

- Værdien er spillerens id fra `/mig` eller `/players`. Den gælder kun det ene kald og ændrer ikke, hvem der er valgt på enheden.
- Den virker på `/mig`, `/indhold`, `/gemt`, `/vindue`, `/hilsner`, `/leaderboard`, `/stars` og `/rounds`. `/visits` gemmer ingen spiller, men
  afviser også en forkert. Portalens sider, `/players`, `/session` og `/developer` ser ikke på den.
- Portalen tjekker ved hvert kald, at spilleren hører til kontoen. Er den slettet eller en andens, er svaret `403` med
  `{ "fejl": "...", "kode": "ukendt-spiller" }`, og intet gemmes. Portalen falder aldrig tilbage til en anden spiller. Hent `/players` igen.
- En tom eller ugyldig værdi giver `400`.
- Uden login giver headeren ingen adgang. Svaret er det samme som uden den.
- **Den giver aldrig admin.** `roles` er tom, også når det er den voksnes egen profil. `isAdult` siger kun, hvis profil det er.
  Den åbner heller ikke Min side. Vil et barn vælge den voksnes profil, skal appen selv have en voksen-spærre foran, for API'et stiller intet
  regnestykke.
- `<img src>` kan ikke sende headeren. Billeder, som kun spilleren selv må se, hentes med `fetch`.

## Kontoens spillere: `GET /api/v1/players`

Til appens egen "Hvem spiller?". Kræver login, ellers `401`. Spil på hjemmesiden skal bruge `Stjaer.skiftSpiller()`.

```json
{
  "items": [
    { "id": "0193f0d2-7c1e-7a55-9d0a-3f0e8b6c2a11", "name": "Voksen", "figur": "/figur/owl-0-0-0-0.svg", "isAdult": true },
    { "id": "0193f0d2-9a44-7b10-8c3e-52a1d0f7e6b9", "name": "Barn", "figur": "/figur/fox-2-1-0-5.svg", "isAdult": false }
  ]
}
```

- Den voksne står først, og så børnene i den rækkefølge, de er oprettet. Er der ingen spillere endnu, er listen tom.
- `name` er med, også når det ikke må vises for andre. **Brug det kun til valget.** I spillet gælder `player.name` fra `/mig`.
- Der er aldrig fødselsår, mobilnummer eller indstillinger i svaret.
- **Er hele kontoen slettet**, er svaret stadig `401`, men med `{ "fejl": "...", "kode": "konto-slettet" }`. Det er det samme hver gang, til loginet
  alligevel var udløbet. Kun dette svar må få appen til at slette børnenes spil på enheden. Et `401` uden koden er et login, der er udløbet, logget ud
  eller spærret, og så slettes intet.

## Log ud på denne enhed: `DELETE /api/v1/session`

Til appens "Log ud". Spil på hjemmesiden skal ikke kalde den.

- Afslutter kun det login, kaldet kommer med. Andre enheder er stadig logget ind.
- Kræver portalens `Origin` som andre skrivende kald, ellers `403`. Kræver ingen krop og ingen spiller.
- Svaret er `204` og sletter login-cookien. Det er det samme, når loginet allerede er væk, så appen må gerne prøve igen.
- Uden net skal appen stadig glemme loginet hos sig selv.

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
  "creator": { "avatar": "fox", "avatarEmoji": "🦊", "name": null, "figur": "/figur/fox-2-1-0-5.svg" },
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

## Gemt spiltilstand: `/api/v1/gemt`

Privat tilstand for den aktive profil i det kaldende spil: fremskridt, gården, "mine kort". Den følger profilen til en
anden enhed. Ingen andre kan læse den, den skal ikke godkendes, og admin får ingen SMS. Alle kald kræver login (ellers 401).

- `navn` vælger spillet selv: små bogstaver, tal og bindestreg, højst 32 tegn (fx `gaard`, `kort-3`). Højst 20 navne pr. profil pr. spil.
- `data` er vilkårlig JSON, højst 1 MB. Giv den et `version`-felt i spillets eget format.
- Slettes sammen med profilen eller kontoen.

```ts
type GemtInfo = { name: string; version: number; updatedAt: string; bytes: number };
type Gemt = { name: string; version: number; updatedAt: string; data: any };
```

| Kald | Svar |
| --- | --- |
| `GET /api/v1/gemt` | 200 `{ items: GemtInfo[] }`, sorteret efter navn |
| `GET /api/v1/gemt/{navn}` | 200 `Gemt`, eller 404 hvis intet er gemt under navnet |
| `PUT /api/v1/gemt/{navn}` med `{ data, version? }` | 200 `GemtInfo`. Opretter eller overskriver |
| `DELETE /api/v1/gemt/{navn}` | 204, eller 404 |

**To enheder:** portalens `version` tæller 1 op ved hver gemning. Sender spillet den `version`, det sidst hentede, med i
`PUT` (0 hvis intet fandtes), gemmes der kun, hvis portalen stadig har den version. Ellers svares 409 med
`{ fejl, current: GemtInfo }`, og spillet henter den nyeste og afgør selv, hvad der gælder. Uden `version` vinder sidste gemning.

```js
let gemt = await Stjaer.hentGemt("gaard");            // null første gang
const gaard = gemt ? gemt.data : nyGaard();
try {
  const info = await Stjaer.gemGemt("gaard", gaard, gemt ? gemt.version : 0);
  gemt = { ...info, data: gaard };
} catch (e) {
  if (e.status === 409) gemt = await Stjaer.hentGemt("gaard");   // en anden enhed har gemt: brug den nyeste
  else if (e.status === 401) { /* ikke logget ind: bliv i localStorage */ }
}
```

Gem ikke ved hver lille ændring. Saml ændringerne og gem fx hvert halve minut og når spillet forlades.

## Vinduer: `/api/v1/vindue`

Et vindue er den aktive profils offentlige udgave i det kaldende spil, fx gården som andre børn kan besøge.
Højst ét pr. profil pr. spil. Det er synligt for alle i spillet med det samme, uden godkendelse, og derfor gælder:

- Vinduet har ingen titel og ingen fri tekst. `data` må kun indeholde spillets egne ting (id'er, tal, koordinater).
  Spillet skal tjekke `data` ved indlæsning og må aldrig vise tekst fra et andet barns vindue.
- Den voksne kan på Min side (ret spiller) slå fra, at andre må se det, profilen bygger. Det er slået til fra start.
  Admin kan skjule et vindue. I begge tilfælde ser ejeren stadig sit eget, med `visible: false`.
- Andre ser kun figuren. `creator.name` er kun sat, hvis navnet må vises, og admin tidligere har godkendt netop det navn
  på noget indhold (ejeren selv ser altid sit eget navn).
- `id` er vinduets eget id, aldrig profil-id'et.
- `data` højst 256 KB, `preview` som i indholdslageret (PNG/JPEG/WebP, højst 200 KB). Højst 60 gemninger pr. dansk døgn (ellers 429).

```ts
type Vindue = {
  id: string;
  mine: boolean;
  creator: { avatar: string; avatarEmoji: string; name: string | null; figur: string };
  updatedAt: string;
  previewUrl: string | null;   // kan bruges direkte i <img src>; skifter når vinduet gemmes
  visible: boolean;            // kan andre se det? (kun interessant for ens eget)
  data: any | null;            // kun med, når ét vindue hentes
};
```

| Kald | Login | Svar |
| --- | --- | --- |
| `GET /api/v1/vindue` | nej | 200 `{ items: Vindue[] }`: synlige vinduer i spillet + ens eget, senest gemte først, højst 200, uden `data` |
| `GET /api/v1/vindue/{id}` | nej | 200 `Vindue` med `data`, eller 404 (findes ikke, er skjult eller hører til et andet spil) |
| `GET /api/v1/vindue/mit` | ja | 200 `Vindue` med `data`, eller 404 hvis profilen ikke har et |
| `GET /api/v1/vindue/{id}/billede` | nej | billedet, eller 404 |
| `PUT /api/v1/vindue` med `{ data, preview? }` | ja | 200 `Vindue`. Opretter eller overskriver (billedet erstattes også) |
| `DELETE /api/v1/vindue` | ja | 204. Fjerner ens eget vindue og hilsnerne til det |

Vinduet er et udsnit af den private tilstand: læg kun det i, som andre skal se (bygninger, marker, pynt), ikke mønter og lager.

## Hilsner: `/api/v1/vindue/{id}/hilsen` og `/api/v1/hilsner`

En hilsen er en fast kode fra én spiller til en andens vindue. Der er ingen fri tekst og ingen chat.

- `code`: små bogstaver, tal og bindestreg, evt. delt med kolon i art og mål, højst 32 tegn: `hjerte`, `blomst`, `vand:mark-3`.
  Delen før første kolon er hilsenens art (`vand`). Spillet bestemmer selv koderne og skal ignorere koder, det ikke kender.
- Højst én hilsen pr. afsender pr. vindue pr. dansk døgn (ellers 429), aldrig til sig selv (400), og kun til synlige vinduer (404).
- Modtageren ser afsenderens figur (navn efter samme regel som på vinduer) og `fromShowcaseId`: afsenderens eget vindue
  i spillet, hvis det kan besøges, så man kan gå på genbesøg.
- Hilsner slettes efter 14 dage, og når vinduet eller afsenderen slettes.

```ts
type Hilsen = {
  id: string;
  code: string;
  from: { avatar: string; avatarEmoji: string; name: string | null };
  fromShowcaseId: string | null;
  createdAt: string;
};
```

| Kald | Svar |
| --- | --- |
| `POST /api/v1/vindue/{id}/hilsen` med `{ code }` | 204. Kræver login |
| `GET /api/v1/hilsner[?efter={id}]` | 200 `{ items: Hilsen[] }`: hilsner til ens eget vindue i spillet, ældste først, højst 200. Kræver login |

**Siden sidst:** portalen husker ikke, hvad spillet har set. Gem `id` på den sidste hilsen, spillet har behandlet, i den
private tilstand (`/gemt`), og send den som `?efter=`. Så kommer kun nyere hilsner, også på en anden enhed, og en hilsen
(fx en vandet mark) bliver hverken tabt eller talt to gange. Er der 200 i svaret, så kald igen med det sidste id.

```js
const { items } = await Stjaer.hentHilsner(gaard.sidsteHilsen);
for (const h of items) {
  if (h.code === "hjerte") visHjerte(h.from.avatarEmoji);
  else if (h.code.startsWith("vand:")) goerMarkFaerdig(h.code.slice(5));   // tjek at marken findes
  gaard.sidsteHilsen = h.id;
}
```

**Hjælp og vejbod senere:** arten gemmes for sig, og loftet pr. vindue pr. døgn er en indstilling i portalen
(`Play__MaxGreetingsPerShowcasePerDay`, 1 i dag; der kan aldrig sendes to af samme art til samme vindue samme dag).
En vejbod kan derfor bygges sådan: ejeren lægger sine tilbud i vinduets `data`, en besøgende sender fx `bod:plads-2`,
og ejerens spil flytter varen, når hilsenen hentes. Det kræver kun, at loftet hæves, ikke nye endpoints.
Skal to besøgende ikke kunne tage samme vare, mangler portalen en "første vinder"-regel pr. kode; den er ikke bygget.

## Rangliste: `/api/v1/leaderboard`

Nye endpoints får engelske, generiske navne, så alle spil kan bruge dem. `/api/v1/rangliste` virker stadig som ældre navn.

Hver profils bedste point i det kaldende spil (fx Hullet), pr. bane. Kun et tal pr. profil pr. spil pr. bane: portalen gemmer
kun den bedste runde, så en dårlig runde aldrig tager pladsen fra en god. Ingen fri tekst og ingen godkendelse.

- `level` er banen (helt tal 0-999). Udeladt er det 0: én liste for hele spillet. Hver bane har sin egen top 100.
- Andre ser kun figuren, og navnet kun hvis admin tidligere har godkendt netop det navn på noget indhold (som vinduerne).
- Har den voksne slået fra, at andre må se, hvad profilen laver (samme valg som vinduerne), står profilen kun på sin egen liste.
- `points` er et helt tal fra 0 til 100.000.000. Ved lige mange point står den, der kom først, øverst.
- Slettes sammen med profilen eller kontoen.

```ts
type Plads = { rank: number; mine: boolean; creator: { avatar: string; avatarEmoji: string; name: string | null; figur: string };
               points: number; achievedAt: string };
```

| Kald | Login | Svar |
| --- | --- | --- |
| `GET /api/v1/leaderboard?level=2` | nej | 200 `{ items: Plads[], mine: Plads \| null }`: top 100, og ens egen plads (også uden for top 100) |
| `POST /api/v1/leaderboard` med `{ points, level? }` | ja | 200 `{ best, newBest, rank }`: bedste point, om runden slog den, og pladsen nu |

```js
const { best, newBest, rank } = await Stjaer.sendPoint(1234, 2);   // bane 2
const { items, mine } = await Stjaer.hentRangliste(2);
```

## Stjerner: `POST /api/v1/stars`

Barnets stjerner i spillet lagt sammen. De vises på `/mine-stjerner` sammen med barnets bedste plads på spillets ranglister, og summen for alle spil
står øverst. Kræver login.

- Body: `{ stars }`, et helt tal fra 0 til 10.000: hele summen og ikke kun de nye. Svar: 200 `{ stars }` med det tal, portalen husker.
- Portalen beholder det højeste tal, så et barn aldrig mister stjerner.
- Tæl noget, der har en ende (baner, pokaler, opgaver). Bronze, sølv og guld er 1, 2 og 3. Mønter og point hører ikke til her.
- Andre kan ikke se tallet. Det slettes sammen med profilen.

```js
await Stjaer.sendStjerner(37);
```

### Hent dem: `GET /api/v1/stars`

Til appens egen "Mine stjerner". Kun den valgte spillers egne tal (eller den i `X-Stjaer-Spiller`). Kræver login, ellers `401`. `X-Stjaer-Spil` er
ikke nødvendig.

```json
{ "items": [{ "game": "hole", "rank": 1, "stars": 12 }, { "game": "hovedbrud", "rank": null, "stars": 30 }] }
```

- `game` er spillets faste navn. `rank` er den bedste plads på en af spillets ranglister. `rank` eller `stars` er `null`, når der ingen er.
- Spil uden plads og uden stjerner er ikke med. Har barnet ingen, er `items` tom.
- Spil, der ikke er på hjemmesidens kort, er også med. Appen viser selv kun dem, der kan åbnes dér.

## Spillede runder: `POST /api/v1/rounds`

Hver færdig runde, også uden login, så vi kan se, hvor meget et spil bruges, og hvor svære banerne er (statistik under
`/admin/runder`: runder, enheder, spillere, median, 90 %-grænse og pokaler pr. spil og bane de seneste 30 dage).

- Body: `{ level, points, trophy?, device? }`. `trophy` er små bogstaver/tal (højst 16 tegn, fx `"bronze"`), `device` et
  tilfældigt id, SDK'et laver første gang og gemmer i localStorage `stjaer:enhed` (fælles for alle spil på enheden).
- Svar: 204. 400 ved ugyldige tal. 429 hvis samme enhed sender igen i samme spil inden for 5 sekunder, eller over 200
  runder fra samme IP på 10 minutter (tælles kun i hukommelsen).
- Med login gemmes profilen også. Ingen IP-adresse, cookies eller headers gemmes. Runderne slettes efter 12 måneder;
  slettes profilen, bliver runden uden profil.

```js
await Stjaer.sendRunde({ level: 2, points: 1234, trophy: "bronze" });
```

## Besøg: `POST /api/v1/visits`

SDK'en kalder selv, når spillet åbnes, derefter ca. hvert minut, og når spillet lukkes eller lægges væk. **Spillet skal ikke
gøre noget** ud over at indlæse SDK'en. Tallene står under `/admin/statistik`: spilletid, starter og enheder pr. spil og dag.

- Body: `{ visit, device?, seconds }`. `visit` er et tilfældigt id pr. åbning, `device` er enhedens id (`stjaer:enhed`), og
  `seconds` er tiden, spillet har været fremme på skærmen indtil nu (højst 43200). Tiden kan kun vokse.
- Svar: 204. 400 ved ugyldige tal. 429 over 2000 meldinger fra samme IP på 10 minutter (tælles kun i hukommelsen).
- Kontoen og profilen gemmes aldrig, kun om der var logget ind, da besøget begyndte. Ingen IP-adresse. Slettes efter 12 måneder.

## Statistik fra appen: `POST /api/v1/app/visits` og `POST /api/v1/app/rounds`

Kun til appen til iPad og iPhone. Spil på hjemmesiden bruger SDK'en som før. Admin viser tallene samlet og for hver platform.

- Besøg: `{ visit, platform, seconds, age }`. Runde: `{ round, platform, level?, points, trophy?, age }`. `platform` er `"ipad"` eller `"iphone"`.
- `age` er, hvor mange sekunder siden besøget begyndte, eller runden sluttede, højst 30 dage. Så kan tallene sendes senere med det rigtige
  tidspunkt, også når enhedens ur går forkert.
- `visit` og `round` er tilfældige id'er. Det samme må sendes igen og tæller kun én gang; et besøgs tid kan kun vokse.
- **Send kaldene uden login.** Er der et, læses det ikke. Konto, spiller, enhed og IP-adresse gemmes aldrig, og en runde siger ikke, hvilket besøg den hører til.
- Svar: 204. 400 ved ugyldige tal: smid dem væk. 404: portalen er for gammel, så gem dem. 429 over 2000 kald fra samme IP på 10 minutter.
- Slettes efter 12 måneder som de andre.

## Hvem tæller med i statistikken

Statistikken skal kun vise, hvad børnene spiller. SDK'en sender hverken besøg eller runder fra:

- automatiske browsere (`navigator.webdriver`) og søgerobotter
- en browser, der er meldt fra. Åbn et spil med `?tael=nej`, fx på en voksens egen telefon eller i en browser, en agent styrer. Det
  gælder alle spil i den browser, til et spil åbnes med `?tael=ja`. Brug det ikke på en enhed, børn også spiller på
- en fane i developer mode (se portalens README). Her afviser `sendPoint` også med status 401 i spil under udvikling, så de ikke
  får en rangliste, før de er udgivet. Spillet skal ikke gøre noget

`sendRunde` svarer som ellers, så spillet ikke prøver igen. Resten af API'et virker som før.

## Fejl og statuskoder

Fejl fra API'et er JSON: `{ "fejl": "dansk tekst" }`. Teksten er skrevet til brugeren, men børnene kan ikke læse, så vis også et ikon.

| Status | Hvornår | Body |
| --- | --- | --- |
| 400 | `/indhold` kaldt uden gyldigt spilnavn i `X-Stjaer-Spil` (fx åbnet direkte i browseren) | `{ fejl }` |
| 400 | Ugyldig `type`, `title`, `data` eller `preview`; eller døgnloftet for rettelser er nået | `{ fejl }` |
| 401 | `POST`, `PUT` eller `DELETE` uden login eller uden aktiv profil | `{ fejl: "Log ind og vælg en spiller først." }` |
| 403 | Skrivende kald med en anden `Origin` end portalens, eller body der ikke er `application/json` | tom |
| 400 | `X-Stjaer-Spiller` er tom eller ikke et id | `{ fejl }` |
| 403 | `X-Stjaer-Spiller` er slettet eller hører ikke til kontoen | `{ fejl, kode: "ukendt-spiller" }` |
| 404 | Findes ikke, er ikke synligt, hører til et andet spil, eller er ikke dit (ved ret/slet) | `{ fejl }` |
| 413 | Request over 1,5 MB | ikke nødvendigvis JSON |
| 429 | Over 30 nye pr. profil pr. døgn | `{ fejl }` |
| 401 | Ethvert kald til `/gemt`, `/vindue/mit` og `/hilsner` uden login, samt `PUT`/`DELETE /vindue` og `POST .../hilsen` | `{ fejl }` |
| 409 | `PUT /gemt/{navn}` med en `version`, der ikke længere passer, eller over 20 navne i spillet | `{ fejl, current? }` |
| 429 | Vindue gemt over 60 gange i døgnet, eller hilsen allerede sendt til det vindue i dag | `{ fejl }` |

Læsekald (`GET`) til indholdslageret og vinduer giver aldrig 401. Uden login får man bare det offentlige udsnit.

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
  (`stjaer:<spil>:...`, se `docs/game-rules.md` i `stjaerspil/games`).
- Login-cookien sendes også til spillets egen server (samme domæne). Spillets server må ikke logge cookies eller request-headers.
- Lokal udvikling: uden portalen findes `/sdk/stjaer.js` ikke, og `window.Stjaer` mangler. Byg spillet, så det virker
  uden (ingen spiller, intet gemt indhold), eller kør portalen lokalt og servér spillet under `/spil/<navn>/` på samme vært.
- Gamle subdomæner (`https://<navn>.stjaerspillet.dk`) virker ikke længere (fjernet 17/12-2026): ingen CORS, og "tilbage" er altid en sti.

## Findes IKKE endnu

Disse ting har portalen ingen endpoints til i dag. Kald dem ikke, og opfind ikke adresser til dem.

- **Bedømmelse, likes eller antal spilninger** på baner. Ikke bygget.
- **Paginering, søgning og sortering** i indholdslisten. Kun de 100 nyeste.
- **Log ud via API.** Sker kun på portalen.
- **Server til server-kald, API-nøgler og webhooks.** Findes ikke. Alt går gennem spillerens browser.

Hvad spillet gør i stedet, indtil det findes:

```js
// Fremskridt (fx pokaler): gem i den private tilstand, når spilleren er logget ind, ellers lokalt pr. profil.
const noegle = `stjaer:borg:${mig.player?.id ?? "gaest"}:fremskridt`;   // altid præfikset stjaer:<spil>:
localStorage.setItem(noegle, JSON.stringify({ bedsteScore: 1200, klaredeBaner: ["a", "b"] }));
if (mig.player) await Stjaer.gemGemt("fremskridt", { bedsteScore: 1200, klaredeBaner: ["a", "b"] });
```

Brug ikke indholdslageret til score eller fremskridt. Hvert `gem` og `ret` lander i admins godkendelseskø,
udløser en SMS til admin og tæller i døgnloftet. Saml i stedet score-koden bag én lille funktion i spillet,
så den kan skiftes til et portal-endpoint, når det kommer.

## Tjekliste for et nyt spil

1. Spillet ligger på `https://stjaerspillet.dk/spil/<navn>/`, indlæser `/sdk/stjaer.js` og følger `docs/game-rules.md` i `stjaerspil/games`.
2. Kald `Stjaer.mig()` ved start, og tål at den fejler eller giver `player: null`.
3. Spillet kan spilles uden login. Login kræves kun for at gemme i portalen (baner, gemt tilstand, vindue, hilsner).
4. Giv `data` et `version`-felt, så formatet kan ændres senere. Hold `data` under 1 MB og billedet under 200 KB.
5. Vis spillerens egne baner med status (venter, godkendt, afvist) som ikoner, og andres godkendte baner med skaberens figur.
6. Gem kladder i `localStorage`, og send først til portalen, når spilleren er færdig.
7. Vis figur og ikoner frem for tekst. Spillerne er 7 til 8 år og kan ikke nødvendigvis læse.

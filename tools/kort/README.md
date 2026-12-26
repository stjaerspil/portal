# Kortets tegneværktøj

Forsidens kort tegnes på forhånd her og ikke i browseren. Portalen har intet byggetrin: resultatet ligger i repoet.

    NODE_PATH=$(npm root -g) node tools/kort/tegn.mjs

Kræver Node og Playwright med Chromium (kun på udviklerens maskine; intet af det kommer med i portalen). Skriver

- `src/Stjaerspil.Portal.Web/wwwroot/kort/ark-N-{lille,mellem,stor}.webp`: billedark med alle ting i tre størrelser
- `src/Stjaerspil.Portal.Web/wwwroot/kort/{ikon,laast}-<sted>-*.webp` og `baever-*.webp`: et lille ark for hvert spils ikon, det åbne og det låste for sig
- `src/Stjaerspil.Portal.Web/wwwroot/js/kort-data.js`: hvor hver ting står, hvor den ligger i arkene, og hvad der lever på den

Kør det, hver gang noget her eller `wwwroot/js/verden.js` er ændret, og læg de nye filer med i samme commit.

| Fil | Indhold |
| --- | --- |
| `wwwroot/js/verden.js` | Øens form, egne, veje, bane og stederne (`STEDER`). Fælles for browseren og værktøjet. |
| `motor.js`, `former.js` | Tegnefunktioner: kasser, tage, runde ting, hegn, dyr og andet småt. |
| `byen.js` | De rigtige bygninger i Stjær (fra det gamle kort). |
| `bjerge.js`, `tivoli.js`, `egne.js`, `resten.js` | Fantasistederne og alt det løse rundt på kortet (`PYNT`). |
| `ting.js` | Huse, træer, bjerge, køretøjer og andre figurer, og listen over alle ting. |
| `ikoner.js` | Spillenes ikoner: motiv, bevægelse og plads på kortet. |
| `ark.js`, `tegn.mjs` | Måler tingene, skiller det levende fra, pakker arkene og skriver filerne. |

Et nyt sted: tilføj det i `STEDER` i `verden.js` og i `FrontPageGames.Places`, giv det en tegner (`slags`) i en af filerne her, og kør værktøjet.
Noget levende er et element med klassen `roeg`, `spin`, `blink`, `tw`, `hop`, `vip` eller `vaj`; `kort.js` bevæger det.

## Et nyt spilikon

Et ikon viser, hvad man laver i spillet, så et barn forstår det uden tekst. Det hører til et sted på kortet og bruges, når stedet har et spil.
Har stedet intet ikon, står der en gul knap over huset, og et tryk åbner spillet som før.

1. `MOTIV` i `ikoner.js`: tegningen på 240 x 240 med bunden ved y = 214. Første element er skyggen (`sk`). Den hvide kant kommer af sig selv.
2. `BEVAEGELSE`: hver `K('navn', '3-5', [x, y], ned, gor)` er de elementer, der flytter sig, det punkt, de drejer om, stillingen med en finger nede og
   animationen på ca. ét sekund. Den skal slutte, hvor den begyndte. Brug kun `translate`, `rotate`, `scale`, `skewY` og `opacity`.
3. `PLADS`: stedets id, motivet og hvor ikonets bund-midte står. Hold ca. 6 fliser til det næste, så fingeren ikke rammer forkert.

`wwwroot/js/ikoner.js` tegner dem. Et link i `#spil` med `data-laast` viser den låste udgave: grå bag et hegn, og den kan ikke åbnes.

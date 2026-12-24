# Kortets tegneværktøj

Forsidens kort tegnes på forhånd her og ikke i browseren. Portalen har intet byggetrin: resultatet ligger i repoet.

    NODE_PATH=$(npm root -g) node tools/kort/tegn.mjs

Kræver Node og Playwright med Chromium (kun på udviklerens maskine; intet af det kommer med i portalen). Skriver

- `src/Stjaerspil.Portal.Web/wwwroot/kort/ark-N-{lille,mellem,stor}.webp`: billedark med alle ting i tre størrelser
- `src/Stjaerspil.Portal.Web/wwwroot/js/kort-data.js`: hvor hver ting står, hvor den ligger i arkene, og hvad der lever på den

Kør det, hver gang noget her eller `wwwroot/js/verden.js` er ændret, og læg de nye filer med i samme commit.

| Fil | Indhold |
| --- | --- |
| `wwwroot/js/verden.js` | Øens form, egne, veje, bane og stederne (`STEDER`). Fælles for browseren og værktøjet. |
| `motor.js`, `former.js` | Tegnefunktioner: kasser, tage, runde ting, hegn, dyr og andet småt. |
| `byen.js` | De rigtige bygninger i Stjær (fra det gamle kort). |
| `bjerge.js`, `tivoli.js`, `egne.js`, `resten.js` | Fantasistederne og alt det løse rundt på kortet (`PYNT`). |
| `ting.js` | Huse, træer, bjerge, køretøjer og andre figurer, og listen over alle ting. |
| `ark.js`, `tegn.mjs` | Måler tingene, skiller det levende fra, pakker arkene og skriver filerne. |

Et nyt sted: tilføj det i `STEDER` i `verden.js` og i `FrontPageGames.Places`, giv det en tegner (`slags`) i en af filerne her, og kør værktøjet.
Noget levende er et element med klassen `roeg`, `spin`, `blink`, `tw`, `hop`, `vip` eller `vaj`; `kort.js` bevæger det.

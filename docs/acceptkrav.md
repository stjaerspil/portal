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

## PR 3: Konti, profiler og SMS-login

- [x] Konto = ét dansk mobilnummer (+45, 8 cifre). Gemmes normaliseret; logges kun maskeret (`+45 ******09`).
- [x] Pinkode: 6 cifre, gyldig 5 minutter, højst 5 forsøg, engangs, kun gemt som HMAC med salt.
- [x] Samme svar uanset om nummeret har en konto (også for spærrede konti, som ikke får SMS).
- [x] Loft: 3 SMS pr. nummer pr. time, 10 pr. IP pr. døgn, samlet dagsloft (200), plus generel grænse pr. IP på login-siderne.
- [x] SMS bag `ISmsGateway`. Falsk udgave er standard (test og lokalt); Inmobile kun når `Sms__Provider=Inmobile`.
- [x] SMS-login er åbent for alle danske mobilnumre (indstillingen `Login__SmsOnlyToAdmins` er fjernet).
- [x] SMS'en slutter med `@stjaerspillet.dk #kode`, så iPhone/Android kan udfylde koden selv.
- [x] Login holder 6 måneder pr. enhed: cookie `stj_login` er HttpOnly, Secure, SameSite=Lax på `.stjaerspillet.dk`.
- [x] Hver forespørgsel tjekker sessionen i databasen: log ud, spærring og udløb virker med det samme.
- [x] Nøgler til cookies gemmes i databasen, så login overlever en ny udrulning.
- [x] Første login: opret egen profil med fornavn, figur (fast sæt), valgfrit fødselsår og "navnet må vises".
- [x] Samtykketekst på login-siden og særskilt, frivilligt flueben for opdateringer.
- [x] Admin-rolle gives til numre i `Login__AdminPhones__N`.
- [x] Privatlivsside renderet fra Markdown (udkast med pladsholdere).
- [x] Parallelle forespørgsler kan ikke snyde lofterne: forsøg tælles atomart i databasen, koden bruges atomart én gang, og SMS-lofterne tjekkes under en databaselås.
- [x] Højst 10 forkerte koder pr. nummer pr. døgn på tværs af koder; derefter ingen nye koder.
- [x] Når der ikke sendes SMS (spærret konto, kun-admin-tilstand), gemmes en kode der ikke kan gættes; svaret er det samme.
- [x] Admin-rollen tjekkes mod den aktuelle konfiguration ved hver forespørgsel.
- [x] IPv6 samles pr. /64 i lofter; X-Forwarded-For kun fra private netværk (Traefik).
- [x] Oprydning: koder efter 1 døgn, SMS-log efter 90 dage, gamle sessioner efter 30 dage.
- [x] Rigtig SMS-gateway nægtes i Development.
- [x] Browsertest af hele login-flowet i iPhone- og iPad-størrelse med falsk SMS.

## PR 4: Tydelige profiler for voksen og børn

- [x] Første profil er tydeligt den voksnes egen ("Din egen profil", "Dit fornavn eller kaldenavn").
- [x] Ny side "Tilføj et barn" med "Barnets fornavn eller kaldenavn", "Barnets figur", "Barnets navn må vises"; kan springes over.
- [x] "Hvem spiller?": vælg profil på enheden uden nyt login (huskes 6 måneder). Kun egne profiler kan vælges.
- [x] Højst 10 børneprofiler pr. konto.

## PR 5: Fælles login på spil-subdomæner og spil-API

- [x] `GET /api/v1/mig` svarer med den aktive spiller: profil-id, figur, navn kun hvis det må vises, voksen/barn. Aldrig mobilnummer.
- [x] Roller (admin) kun når den voksne selv spiller.
- [x] CORS med cookies kun for `https://<navn>.stjaerspillet.dk` (ikke http, ikke andre porte, ikke www, ikke fremmede domæner). Svar caches aldrig.
- [x] "Tilbage til spillet": `?tilbage=` på log ind, ny profil, tilføj barn og vælg spiller. Kun lokale stier og spil-adresser accepteres.
- [x] Lille hjælper `https://stjaerspillet.dk/sdk/stjaer.js` (`mig`, `logInd`, `skiftSpiller`).
- [x] Testspil i `games/test` til `https://test.stjaerspillet.dk`.
- [x] Browsertest: spil på andet subdomæne → login → voksen + barn → vælg barn → tilbage i spillet med barnets figur → skift spiller (iPhone og iPad).
- [x] Guide: `docs/spil-guide.md`.

## PR 6: Min side og sletning med SMS-kode

- [x] `/min-side` (kun logget ind): spillere med figur, voksen/barn, fødselsår, om navnet er skjult; mobilnummer kun skjult (+45 ******NN).
- [x] Ret en profil (`/profil/ret/{id}`) med "barnets"/"din" tekster. Kun kontoens egne profiler.
- [x] Nyheds-SMS til/fra.
- [x] Slet et barn eller hele kontoen kræver en kode sendt på SMS til den voksnes nummer (samme regler: 6 cifre, 5 min, 5 forsøg, lofter). Den voksnes egen profil slettes kun med kontoen.
- [x] Slettekoder og loginkoder kan ikke bruges i stedet for hinanden, og en kode virker kun for den konto, den blev sendt til.
- [x] Sletning af konto fjerner med det samme mobilnummer, profiler, logins (alle enheder), koder og SMS-log for nummeret.

## PR 7: Indholdslager og godkendelseskø

- [x] `POST /api/v1/indhold` gemmer uigennemsigtig JSON (højst 1 MB; hele requesten højst 1,5 MB) + valgfrit billede (PNG/JPEG/WebP, højst 200 KB, tjekket på indhold) med status "venter".
- [x] Synlighed: godkendt for alle i samme spil, eget indhold uanset status, admin (når den voksne selv spiller) ser alt. Spil kan ikke se hinandens indhold.
- [x] Navnet på skaberen vises kun, hvis det må vises.
- [x] Kun skaberen kan rette (→ skal godkendes igen) eller slette fra spillet. Ingen loft over ventende ting; 30 nye pr. spiller pr. døgn mod misbrug.
- [x] Ændringer kræver Origin fra et spil og JSON (ingen formular-POST).
- [x] Admin får SMS, når der er noget der venter, højst én pr. time, og den tæller med i SMS-loftet.
- [x] Min side viser alt, som kontoens spillere har lavet, med status, og den voksne kan trække det tilbage/slette.
- [x] Sletning af konto/barn: godkendt indhold bliver liggende uden skaber, resten slettes.
- [x] Testspillet kan gemme og vise stjerner (browsertest på iPhone og iPad).

## PR 8: Admin-side

- [x] `/admin`, `/admin/brugere`, `/admin/sms` og `/admin/indhold/{id}` kræver admin-rollen (nummer i `Login:AdminPhones`) og at den voksnes egen profil er aktiv. Andre sendes væk; et barn på admins telefon sendes til "Hvem spiller?". Admin-knap på forsiden kun for admin.
- [x] Godkendelseskø, ældste først, med billede, skaber (figur + navn), spil/type, tid (dansk) og størrelse. Godkend eller afvis med valgfri note.
- [x] Godkendelse afvises, hvis skaberen har rettet indholdet, efter admin så det (rækken låses under tjekket).
- [x] Senest godkendte kan skjules igen.
- [x] Data (JSON) kan ses pænt formateret og HTML-kodet.
- [x] Brugere: senest aktive eller søg på mobilnummer, vist skjult (+45 ******NN), profiler, antal ting. Spær (logger ud på alle enheder med det samme, og login afvises) og ophæv. En admin kan ikke spærres.
- [x] SMS-forbrug seneste døgn mod loftet og 30 dage, fordelt på slags og status. Ingen mobilnumre.
- [x] Browsertest: barn gemmer stjerne i spillet → admin godkender på telefon og iPad → spillet viser den godkendt.

## PR 11: Forsidens kort over Stjær

- [x] Forsiden er et isometrisk kort over Stjær, der fylder hele skærmen, tegnet som SVG i browseren (ingen npm, intet byggetrin, ingen eksterne filer).
- [x] Overskriften "Stjær Spillet" står i en bue over kortet og er stadig sidens `h1`.
- [x] Ni steder kan trykkes: Skolen, Børnehaven, Hallen, Tavernaen (med blinkende lyskæde), Søen, Kirken, Brugsen, Bakkegården og Legepladsen. De vrikker og hopper ved tryk.
- [x] Vesterbro/Østerbro og Stjærvej er med, og biler og traktorer kører frem og tilbage på dem.
- [x] Spillene styres af konfiguration (`FrontPage__Games__N__Place/Name/Url`): et nyt spil kan sættes på et sted uden kodeændring. Steder med et spil har et hoppende mærke og åbner spillet ved tryk.
- [x] Kun lokale stier og adresser på spil-subdomænerne accepteres; ukendte steder, tomme navne og fremmede adresser springes over (og logges).
- [x] Menuen øverst til højre (burger-knap med den aktive spillers avatar) samler: spiller, Skift spiller, Min side, Admin (kun admin), Om.. (siden `/privatliv`) og Log ud. Ikke logget ind: Log ind og Om.. Der er ingen knapper i bunden.
- [x] Login og de øvrige undersider (kode, profiler, Hvem spiller?, Min side, sletning, Om..) har forsidens stil: himmelblå baggrund med bølger, overskrift med blå kant, hvide kort og en lille ø i bunden. Øverst er den fælles top som i spillene: rund tilbage-pil til venstre og menuen til højre.
- [x] Landsbylyde på forsiden: fugle og en gang imellem hund, kat, and, dyt eller kirkeklokke (5-12 sekunder imellem, ingen konstant baggrundsstøj). Lavet i browseren (Web Audio, ingen lydfiler). Starter ved første tryk. "Lyd er tændt/slukket" i menuen slår lyden til og fra og huskes på enheden.
- [x] Virker med den stramme CSP (ingen inline scripts eller style-attributter), med tastatur og skærmlæser (stederne er knapper/links med navn), og uden JavaScript vises spillene som almindelige links.
- [x] Respekterer "reducer bevægelse": ingen vrikken, blink eller kørsel.
- [x] Smal skærm: kortet kan trækkes til siden. Siden kan ikke rulle.
- [x] Browsertest i iPhone- og iPad-størrelse (stående og liggende): alle steder, tryk på sted uden og med spil, køretøjer kører, ingen konsolfejl.
## PR 9: Sikkerhedsgennemgang og finpudsning

- [x] Voksen-sider (Min side, ret/tilføj/slet profiler, sletning, admin) kræver den voksnes egen profil. Et barn sendes til "Hvem spiller?".
- [x] Skift fra et barn til den voksne kræver et voksen-spørgsmål (regnestykke, svaret ligger krypteret og gælder 5 min). Børn på 7-8 kan ikke læse/regne det.
- [x] Andre spillere ser kun skaberens navn, som det var, da admin godkendte (og kun hvis det stadig må vises). Omdøbning når ikke ud til andre uden ny godkendelse. Admin-køen viser, om navnet vises for andre.
- [x] Forkerte koder låser kun nummeret fra samme IP (en fremmed kan ikke låse ejeren ude). Højst 10 sendte login-SMS pr. nummer pr. døgn (mod SMS-bombning; admin undtaget) og højst 30 forkerte koder pr. nummer fra alle IP'er.
- [x] Admin-numre er undtaget det samlede SMS-loft, så admin altid kan logge ind.
- [x] "Log ud på alle enheder" på Min side.
- [x] HSTS med includeSubDomains (portal og testspil). Højst 1 MB pr. forespørgsel (gem i indholdslageret: 1,5 MB).
- [x] Et barn, der vælger sig selv fra "Hvem spiller?", sendes til forsiden eller spillet (aldrig tilbage til en voksen-side). "Tilføj et barn" vises kun for den voksne.
- [x] Admin godkender det navn, der stod i køen: er det ændret siden, afvises godkendelsen. Allerede godkendt indhold får skaberens navn med (migration).

## PR 12: Borgen på kortet

- [x] En mini-borg (en tredjedel så stor som husene, så den ikke forveksles med byens bygninger) med fire tårne, port og flag står øverst på kortet bag Børnehaven og Skolen (mellem træerne). Stedet hedder `borgen` og kan trykkes som de andre.
- [x] Med `FrontPage__Games__N__Place=borgen` får borgen det hoppende mærke og åbner spillet (Borgvogterne på `https://borg.stjaerspillet.dk/`).
- [x] Browsertest på telefon og iPad: ti steder, og borgen kan rammes med et tryk.

## PR: Bakkegården tegnet efter fotos

- [x] Bakkegården på kortet ligner den rigtige gård (Martins fotos 4/12-2026): L-formet i røde mursten med murskifter og sort sokkel, lyst falstag med false.
- [x] Hovedlængen har tre hvide trapezkviste, et højt glasparti over hovedindgangen med mørk beklædning og dobbeltdør, små buede staldvinduer og en dør. Gavlen mod øst har buede vinduer, et højt buet vindue og et rundt vindue.
- [x] Sidelængen er lavere, har buede vinduer, døre og én kvist.
- [x] Gården har græs med kampesten og bede, flisesti langs murene og asfalt med to parkerede biler.
- [x] Stedet fylder og trykkes som før (samme plads, størrelse og mærke). Ingen konsolfejl.

## PR: Brugsen tegnet efter fotos

- [x] Brugsen på kortet ligner den rigtige butik (Martins fotos 4/12-2026): murstenshus i to etager med rødt tegltag, halvvalm mod øst, skorsten og hvide vinduer.
- [x] Foran en lav butiksfront med fladt tag, store glaspartier i hvide rammer, rød bund, betonsokkel, indgang og et rødt skilt ved hjørnet (uden tekst).
- [x] Til højre en lidt tilbagetrukket, lav murstenstilbygning med fladt tag.
- [x] På butiksfrontens tag: den lille togbane med grøn kasse, tog, malet snebakke med grantræer og tunnelbue.
- [x] Ingen biler, indkøbsvogne eller andet midlertidigt. Stedet trykkes som før. Ingen konsolfejl.

## PR: Gemt spiltilstand, vinduer og hilsner (til Bondegården og Tog)

A. Gemt spiltilstand (`/api/v1/gemt`)

- [x] `PUT /api/v1/gemt/{navn}` gemmer uigennemsigtig JSON (højst 1 MB) for den aktive profil i det kaldende spil; `GET` henter den igen uændret, `DELETE` sletter, og `GET /api/v1/gemt` lister navnene.
- [x] Kun profilen selv kan læse og skrive den: en anden spiller, et andet barn på samme konto og et andet spil får 404. Uden login 401.
- [x] Ingen godkendelse og ingen admin-SMS. Følger profilen til en anden enhed.
- [x] Med `version` overskriver en enhed ikke en nyere gemning fra en anden enhed (409 med den nuværende version). Uden `version` vinder sidste gemning.
- [x] Højst 20 navne pr. profil pr. spil. Samtidige første gemninger giver hverken fejl eller dubletter.

B. Vinduer (`/api/v1/vindue`)

- [x] `PUT /api/v1/vindue` opretter eller overskriver profilens ene vindue i spillet (JSON højst 256 KB + valgfrit billede), synligt for alle i samme spil uden godkendelse og uden login.
- [x] Listen har ikke `data` og ikke profil-id; ét vindue hentes med `data`. Spil kan ikke se hinandens vinduer.
- [x] Den voksne styrer synligheden pr. spiller fra profilen på Min side ("Det, barnet bygger i spillene, må ses af andre spillere"), slået til fra start, også når et barn oprettes.
- [x] Admin kan skjule et vindue og vise det igen på `/admin/vinduer`. En ny gemning ophæver ikke det.
- [x] Er vinduet skjult (af den voksne eller admin), ser andre det ikke (liste, enkelt, billede, hilsen giver 404), men ejeren ser og gemmer stadig sit eget med `visible: false`.
- [x] Navnet vises kun for andre, hvis det må vises, og admin har godkendt netop det navn på noget indhold.
- [x] Højst 60 gemninger pr. dansk døgn (429), og loftet nulstilles næste dag.

C. Hilsner (`/api/v1/vindue/{id}/hilsen`, `/api/v1/hilsner`)

- [x] En hilsen er kun en fast kode (små bogstaver, tal, bindestreg, kolon mellem art og mål; højst 32 tegn). Fri tekst afvises.
- [x] Højst én hilsen pr. afsender pr. vindue pr. dansk døgn (429), aldrig til sig selv, kun fra en indlogget spiller og kun til et synligt vindue i samme spil.
- [x] Ejeren henter sine hilsner ældste først med afsenderens figur og afsenderens eget vindue (til genbesøg); `?efter=<id>` giver kun de nyere.
- [x] Hilsner forsvinder efter 14 dage. Arten gemmes for sig, og loftet pr. døgn er en indstilling, så hjælp via fx en vejbod kan komme til uden nye tabeller.

Fælles

- [x] Sletning af konto eller barn fjerner gemt tilstand, vinduer og hilsner (sendte og modtagne).
- [x] Ændringer kræver portalens Origin og JSON som resten af spil-API'et.
- [x] SDK'en har `hentGemt/gemGemt/sletGemt/gemtListe`, `gemVindue/hentVinduer/hentVindue/mitVindue/sletVindue` og `sendHilsen/hentHilsner`. Privatlivsteksten nævner de nye data.

## Rangliste til spillene (16/12-2026, Hullet)

- [x] `GET /api/v1/rangliste`: top 100 i det kaldende spil (hver profils bedste point) og ens egen plads, også uden for top 100. Kræver ikke login.
- [x] `POST /api/v1/rangliste` med `{ points }` (helt tal 0-100.000.000): gemmer kun, hvis runden slår profilens bedste. Svarer `{ best, newBest, rank }`. Kræver login.
- [x] Ved lige mange point står den, der kom først, øverst.
- [x] Andre ser kun figuren, og navnet kun hvis admin har godkendt netop det navn (som vinduerne). Intet profil-id i svaret.
- [x] Har den voksne slået fra, at andre må se profilens byggeri, står den kun på sin egen liste.
- [x] Slettes med profilen og kontoen. SDK: `Stjaer.sendPoint(point)` og `Stjaer.hentRangliste()`.

## Runder og ranglister pr. bane (17/12-2026, Hullet)

- [x] Engelske, generiske endpoints: `/api/v1/leaderboard` (samme som `/api/v1/rangliste`, som stadig virker) og `/api/v1/rounds`.
- [x] Ranglisten har `level` (0-999, udeladt 0): hver bane har sin egen top 100 og egen plads.
- [x] `POST /api/v1/rounds` med `{ level, points, trophy?, device? }` gemmer hver runde, også uden login. Svarer 204.
- [x] Samme enhed i samme spil højst én runde pr. 5 sekunder (429). Højst 200 runder pr. IP pr. 10 minutter (i hukommelsen).
- [x] Ingen IP, cookies eller headers gemmes. Runder slettes efter 12 måneder; slettes profilen, bliver runden uden profil.
- [x] `/admin/runder`: runder, enheder, spillere, median, 90 %-grænse og pokaler pr. spil og bane de seneste 30 dage.
- [x] SDK: `Stjaer.sendPoint(point, level)`, `Stjaer.hentRangliste(level)`, `Stjaer.sendRunde({ level, points, trophy })`.
- [x] Privatlivsteksten nævner ranglister og spillede runder.

## Figurbyggeren (18/12-2026)

- [x] Barnets figur bygges af fem lag: dyr (20), farve (8), hovedpynt (12), ting (8) og baggrund (8): 122.880 figurer. Kun dyr og en robot.
- [x] Delene tegnes af `tools/figur/figur.mjs` (kopieret fra DJ Stjær) og skrives til `Web/Figurer/figur-dele.json` med `node tools/figur/skriv.mjs`.
- [x] Nøglen `<dyr>-<farve>-<hovedpynt>-<ting>-<baggrund>` (fx `fox-2-1-0-5`) gemmes på profilen. Gamle nøgler (`fox`) er stadig gyldige.
- [x] `GET /figur/<nøgle>.svg` tegner figuren, caches et år; gamle nøgler sendes videre til den fulde nøgle, ukendte giver 404.
- [x] Portalen tegner præcis som tegnekoden (enhedstest mod faste eksempler).
- [x] /profil/barn, /profil/ny og Ret: stor figur, terning og fem rækker billedknapper (72 punkter), uden tekst for barnet; virker uden JavaScript.
- [x] Figuren vises på profilvalg, Min side, menuen, slet-siden og i admin.
- [x] `/api/v1/mig` og `creator` har `figur`; `avatar` er stadig dyrets nøgle, så ældre spil virker uændret.

## Nyt kort over Stjær med egne og zoom (24/12-2026)

Afløser kortet fra PR 11 (SVG tegnet i browseren). Martins ønsker og afgørelser 24/12-2026: plads til mange flere spil, de nuværende
bygninger plus fantasisteder, levende, hurtigt at vise, mange små detaljer; et tryk zoomer ind på en egn (uden egn-ikoner).

- [x] Øen har byen i midten og fem egne udenom: Bjergene, Tivoli, Havnen, Stationen og Landet. 39 steder (før 16); alle de gamle er med.
- [x] Først ses hele øen. Et tryk zoomer ind på egnen og starter ikke et spil. Inde på egnen åbner et tryk på et sted spillet.
      Knappen nederst til venstre (84 punkter) zoomer ud. Kortet kan trækkes med fingeren.
- [x] Kommer man tilbage fra et spil med browserens tilbage, ses den egn, man kom fra. En almindelig indlæsning viser hele øen.
- [x] Alle 39 steder kan rammes med en finger på telefon og iPad (browsertest trykker på et udvalg; `tools/kort` er prøvet på alle).
- [x] Stederne er rigtige links og knapper i en skjult liste (`#kort-steder`), så tastatur og skærmlæser kan bruge kortet.
- [x] Levende: skyer med skygge, biler og traktorer på de to veje, damptog, racerbiler, rutsjebanevogne, sejlbåd, fly, luftballon,
      røg, flag, pariserhjul, mølle, dyr, hval og meget mere. Med «reducer bevægelse» står alt stille.
- [x] Tingene er tegnet på forhånd af `tools/kort` til billedark i tre størrelser (`wwwroot/kort/`); de små hentes først (ca. 230 KB).
      Grunden tegnes med det samme, så øen ses, før billederne er hentet. Arkene har fingeraftryk i adressen og gemmes for altid.
- [x] Det, der står stille, tegnes én gang i et lag for sig; kun det levende tegnes i hvert billede. På en langsom maskine 30 billeder i sekundet.
- [x] Ingen inline scripts eller styles (CSP), intet hentes udefra, ingen nye pakker i portalen. Uden JavaScript er spillene almindelige links.
- [x] `FrontPageGames.Places` passer med `STEDER` i `verden.js` (enhedstest). De gamle steders id er uændrede, så opsætningen virker videre.
- [ ] Prøvet på en rigtig iPad og telefon (kun prøvet i efterlignet iPad og telefon; farten er ikke målt på en rigtig enhed).

/* Verden bag forsidens kort: øens form, egnene, vejene og stederne.
   Bruges af kortet i browseren (kort.js) og af tegneværktøjet (tools/kort), så de altid er enige. Ingen afhængigheder. */
(function (g) {
'use strict';
/* ---------- Isometri: i går mod øst, j mod syd, z opad. Én flise er 1 x 1. ---------- */
const T = 40, C = .866;
const P = (i, j, z = 0) => [(i - j - 2) * C * T, (i + j + 2) * .5 * T - z * T];
const tilIso = (x, y) => { const d = x / (C * T) + 2, s = y / (.5 * T) - 2; return [(s + d) / 2, (s - d) / 2]; };

/* ---------- Øen: en rund klump om byens midte og to små øer ---------- */
const MIDT = [5, 3];
const HOLME = [[34.5, 10.5, 1.7], [21, 33.5, 2.7]];   // fyrtårnets skær og palmeøen: [i, j, radius]
const KANT = { i0: -27, i1: 38, j0: -29, j1: 36 };    // alt land ligger inden for disse fliser
const land = (a, b) => {
  const x = a + .5 - MIDT[0], y = b + .5 - MIDT[1], v = Math.atan2(y, x);
  const r = 28.6 + 1.2 * Math.sin(v * 3 + 1) + .8 * Math.sin(v * 5 + 2.3) + .5 * Math.sin(v * 9);
  return Math.hypot(x, y) < r || HOLME.some(([ci, cj, cr]) => Math.hypot(a + .5 - ci, b + .5 - cj) < cr);
};
const paaLand = (i, j) => land(Math.floor(i), Math.floor(j));

/* ---------- Egnene. Byen i midten er det rigtige Stjær; resten er fantasi. ---------- */
const BY = { i0: -8, i1: 18, j0: -10, j1: 16 };
const egn = (i, j) => {
  if (i >= BY.i0 && i < BY.i1 && j >= BY.j0 && j < BY.j1) return 'by';
  if ((i < BY.i0 && j < 2) || (j < BY.j0 && i < 6)) return 'bjerg';
  if ((j < BY.j0 && i >= 6) || (i >= BY.i1 && j < 4)) return 'tivoli';
  if ((i >= BY.i1 && j >= 4) || (j >= BY.j1 && i >= 10)) return 'havn';
  if (j >= BY.j1 && i >= BY.i0) return 'station';
  return 'land';
};
// midt og radius (i fliser) for det udsnit, kortet zoomer ind på
const EGNE = [
  { id: 'by',      navn: 'Byen',      midt: [5.5, 6],    r: 17 },
  { id: 'bjerg',   navn: 'Bjergene',  midt: [-10.5, -8.5], r: 14 },
  { id: 'tivoli',  navn: 'Tivoli',    midt: [17.5, -9],  r: 13.5 },
  { id: 'havn',    navn: 'Havnen',    midt: [22, 20],    r: 14 },
  { id: 'station', navn: 'Stationen', midt: [1, 21],     r: 10.5 },
  { id: 'land',    navn: 'Landet',    midt: [-15, 10],   r: 11 },
];

/* ---------- Veje og jernbane ---------- */
const spaendI = j => { let a = KANT.i0, b = KANT.i1; while (!land(a, j)) a++; while (!land(b - 1, j)) b--; return [a + .2, b - .2]; };
const VEJ_OEST_VEST = { j0: 11.7, j1: 12.7, i: spaendI(12) };      // Vesterbro / Østerbro, fra kyst til kyst
const VEJ_NORD_SYD = { i0: 10.2, i1: 11.2, j: [-10.6, 11.7] };    // Stjærvej, fra Tivolis port til Østerbro
const BANEN = { j0: 19.4, j1: 20.1, i: [spaendI(19)[0], 22.6] };   // jernbanen fra vestkysten til havnen
// små veje i byen (som på det gamle kort) og ud til de nye egne: [i0, j0, i1, j1]
const STRAEDER = [[3.6, 3.9, 10.2, 4.3], [3.6, 4.3, 4, 7.3], [-.4, 9.8, 0, 11.7], [11.2, 5, 18, 5.4], [17.2, 7.2, 17.6, 11.7], [17.6, 7.2, 18, 7.6],
  [3.2, 12.7, 3.6, 16], [7.1, 12.7, 7.5, 16], [14.8, 12.7, 15.2, 16],
  [-14.2, -8, -13.8, 11.7], [-13.8, -.6, -8, -.2], [20, 12.7, 20.4, 19.4], [20.4, 3, 20.8, 11.7], [11.2, -7.2, 20.4, -6.8], [2.6, 16, 3, 19.4], [-18, 12.7, -17.6, 13.4]];
const STRAEDE_SKRAA = [[3.6, 7.3], [4, 7.3], [0, 9.8], [-.4, 9.8]];  // skolevejen skråt forbi Tavernaen
const BAEK = [[-2.4, -10], [-2.8, -7], [-3.6, -5], [-4.2, -3.4], [-5, -1], [-6.2, 1.2], [-6.6, 2.4]];   // Møgeleng Bæk gennem skoven
// lag: vejene og banen deler kortet, så biler og tog kan køre bag og foran tingene
const lag = (i, j) => j >= BANEN.j0 + .2 ? 4 : j >= 12.2 ? 3 : j < VEJ_NORD_SYD.j[0] ? 0 : i >= 10.7 ? 2 : 1;

/* ---------- Stederne: én linje pr. sted. iso = [øst, syd]. felt = ekstra trykflade [i0, j0, i1, j1]. ---------- */
const STEDER = [
  // byen (de rigtige steder)
  { id: 'skolen',        navn: 'Skolen',          slags: 'school',     iso: [-0.2, -5.9],   farve: '#c8553d', ikon: 'star' },
  { id: 'boernehaven',   navn: 'Børnehaven',      slags: 'kinder',     iso: [-1.4, 1.3],     farve: '#d08a3c', ikon: 'heart' },
  { id: 'hallen',        navn: 'Hallen',          slags: 'hall',       iso: [6.9, 1.3],     farve: '#3d7fd9', ikon: 'ball' },
  { id: 'tavernaen',     navn: 'Tavernaen',       slags: 'taverna',    iso: [-2.1, 9.5],   farve: '#a9785a', ikon: 'heart' },
  { id: 'soeen',         navn: 'Søen',            slags: 'lake',       iso: [5.6, 9.8],    farve: '#2f9fd0', ikon: 'star' },
  { id: 'kirken',        navn: 'Kirken',          slags: 'church',     iso: [11.4, 9.7],   farve: '#d8473b', ikon: 'heart' },
  { id: 'brugsen',       navn: 'Brugsen',         slags: 'brugs',      iso: [16.8, 4.9],   farve: '#d8232a', ikon: 'car' },
  { id: 'bakkegaarden',  navn: 'Bakkegården',     slags: 'farm',       iso: [12.7, 16.9],  farve: '#b5563c', ikon: 'star' },
  { id: 'legepladsen',   navn: 'Legepladsen',     slags: 'play',       iso: [17.4, 27.0],    farve: '#3da9fc', ikon: 'ball' },
  { id: 'gamleskole',    navn: 'Den gamle skole', slags: 'oldschool',  iso: [24.5, 9.3],  farve: '#b5452f', ikon: 'star' },
  { id: 'bondegaarden',  navn: 'Bondegården',     slags: 'nygaard',    iso: [-15.6, 4.4],    farve: '#e0a526', ikon: 'star' },
  { id: 'spejderhytten', navn: 'Spejderhytten',   slags: 'scout',      iso: [-7.6, 9],   farve: '#6f8f6a', ikon: 'heart' },
  { id: 'baalhytten',    navn: 'Bålhytten',       slags: 'firehut',    iso: [6.4, -6.5],   farve: '#e8742a', ikon: 'ball' },
  { id: 'engsoeen',      navn: 'Regnvandssøen',   slags: 'meadowlake', iso: [12, -9.6],    farve: '#2f9fd0', ikon: 'star' },
  { id: 'brandstationen', navn: 'Brandstationen', slags: 'fire',       iso: [13.4, -5.8],  farve: '#e63b2e', ikon: 'car' },
  // bjergene
  { id: 'borgen',        navn: 'Borgen',          slags: 'borg',       iso: [-13.2, -5.4],  farve: '#7d6bd6', ikon: 'tower' },
  { id: 'ridderlejren',  navn: 'Ridderlejren',    slags: 'lejr',       iso: [-11.6, 1.2],    farve: '#7d6bd6', ikon: 'tower' },
  { id: 'minen',         navn: 'Minen',           slags: 'mine',       iso: [-20, -9.5],  farve: '#8a5a3c', ikon: 'hakke' },
  { id: 'hullet',        navn: 'Hullet',          slags: 'hole',       iso: [-5.5, -15],   farve: '#2b2d33', ikon: 'star' },
  { id: 'vulkanen',      navn: 'Vulkanen',        slags: 'vulkan',     iso: [-1.5, -19.5], farve: '#e8742a', ikon: 'star' },
  // tivoli
  { id: 'tivoli',        navn: 'Tivoli',          slags: 'tivoli',     iso: [6.6, -20.6],  farve: '#ff5fa2', ikon: 'hjul' },
  { id: 'pariserhjulet', navn: 'Pariserhjulet',   slags: 'hjul',       iso: [14.5, -15],   farve: '#ff5fa2', ikon: 'hjul' },
  { id: 'cirkus',        navn: 'Cirkus',          slags: 'cirkus',     iso: [6.6, -16.2],  farve: '#e63b2e', ikon: 'star' },
  { id: 'scenen',        navn: 'Scenen',          slags: 'scene',      iso: [19.5, -12.8], farve: '#9d4edd', ikon: 'node' },
  { id: 'racerbanen',    navn: 'Racerbanen',      slags: 'race',       iso: [19.6, -7.4],  farve: '#e63b2e', ikon: 'flag', felt: [19.6, -7.4, 30.2, 2.2] },
  // stationen
  { id: 'stationen',     navn: 'Stationen',       slags: 'station',    iso: [.4, 16.9],    farve: '#b5452f', ikon: 'train' },
  { id: 'remisen',       navn: 'Remisen',         slags: 'remise',     iso: [6, 20.8],     farve: '#3a3f55', ikon: 'train' },
  { id: 'fabrikken',     navn: 'Fabrikken',       slags: 'fabrik',     iso: [-6.5, 21],    farve: '#3d7fd9', ikon: 'star' },
  // landet
  { id: 'moellen',       navn: 'Møllen',          slags: 'mill',       iso: [-11.4, 8.6],  farve: '#e0a526', ikon: 'aks' },
  { id: 'haven',         navn: 'Køkkenhaven',     slags: 'have',       iso: [-15.5, 14],   farve: '#4caf50', ikon: 'heart' },
  { id: 'gaasedammen',   navn: 'Gåsedammen',      slags: 'dam',        iso: [-20, 8.6],    farve: '#2f9fd0', ikon: 'star' },
  // havnen
  { id: 'havnen',        navn: 'Havnen',          slags: 'havn',       iso: [23.5, 20.6],  farve: '#2f9fd0', ikon: 'anker', felt: [21, 18, 29.8, 23.6] },
  { id: 'fyrtaarnet',    navn: 'Fyrtårnet',       slags: 'fyr',        iso: [34, 10],      farve: '#e63b2e', ikon: 'star' },
  { id: 'stranden',      navn: 'Stranden',        slags: 'strand',     iso: [14.5, 25.6],  farve: '#ffb703', ikon: 'ball' },
  { id: 'oeen',          navn: 'Øen',             slags: 'oe',         iso: [20, 32.4],    farve: '#4caf50', ikon: 'heart' },
  { id: 'skibet',        navn: 'Sørøverskibet',   slags: 'skib',       iso: [8.5, 33.5],   farve: '#3a3f55', ikon: 'anker' },
  { id: 'pizzeriaet',    navn: 'Pizzeriaet',      slags: 'pizza',      iso: [22.3, 15.5],  farve: '#e63b2e', ikon: 'heart' },
  { id: 'badeland',      navn: 'Badeland',        slags: 'bad',        iso: [24.2, 14.2],  farve: '#3da9fc', ikon: 'ball' },
  { id: 'flyvepladsen',  navn: 'Flyvepladsen',    slags: 'fly',        iso: [22.6, 8.6],   farve: '#9aa3b5', ikon: 'star', felt: [22.6, 6.9, 29.6, 9.6] },
];

/* ---------- Ruter for det, der bevæger sig uden for vejene ---------- */
const rundRektangel = (i0, j0, i1, j1, r, n = 8) => {
  const p = [], bue = (ci, cj, a0) => { for (let k = 0; k <= n; k++) { const a = a0 + k / n * Math.PI / 2; p.push([ci + r * Math.cos(a), cj + r * Math.sin(a)]); } };
  bue(i1 - r, j1 - r, 0); bue(i0 + r, j1 - r, Math.PI / 2); bue(i0 + r, j0 + r, Math.PI); bue(i1 - r, j0 + r, 1.5 * Math.PI); return p;
};
const RACERBANE = { i: 19.6, j: -7.4, w: 9, d: 9.6 };
const racerbane = (ind, r) => rundRektangel(RACERBANE.i + ind, RACERBANE.j + ind, RACERBANE.i + RACERBANE.w - ind, RACERBANE.j + RACERBANE.d - ind, r);
// rutsjebanen: [i, j, z] hele vejen rundt
const RUTSJEBANE = (() => {
  const [i, j] = STEDER.find(s => s.id === 'tivoli').iso, L = 9.4, frem = [], hjem = [];
  for (let k = 0; k <= 44; k++) { const t = k / 44; frem.push([i + t * L, j, .5 + 2.9 * Math.abs(Math.sin(t * Math.PI * 3)) * (1 - t * .45)]); }
  for (let k = 0; k <= 24; k++) { const t = k / 24; hjem.push([i + L - t * L, j + 1.7, .5 + .9 * Math.sin(t * Math.PI * 2) ** 2]); }
  return { i, j, L, frem, hjem, rundt: [...frem, [i + L + .5, j + .85, .5], ...hjem, [i - .5, j + .85, .5]] };
})();
const SEJLRUTE = [[30, 30], [36, 22], [38, 14], [36, 24], [26, 33], [14, 36], [26, 34]];
const FLYRUTE = [[-20, -30], [34, -22], [44, 10], [24, 40], [-24, 30], [-34, -6]];   // i 6 flisers højde

g.StjaerVerden = { T, C, P, tilIso, MIDT, HOLME, KANT, land, paaLand, BY, egn, EGNE, spaendI, VEJ_OEST_VEST, VEJ_NORD_SYD, BANEN, STRAEDER, STRAEDE_SKRAA, BAEK,
  lag, STEDER, rundRektangel, RACERBANE, racerbane, RUTSJEBANE, SEJLRUTE, FLYRUTE };
})(typeof window !== 'undefined' ? window : globalThis);

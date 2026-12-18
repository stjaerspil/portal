// Kopieret fra dj @ f0b83d9 (tools/tegn/tegn.mjs: tegnehjælperne og dyrehovederne), udvidet til portalens figurbygger.
// Tegner barnets figur af fem lag: baggrund, dyr, farve, hovedpynt og ting. Ingen personer, kun dyr og en robot. Ingen tekst.
// Ret tegningerne her, ikke i SVG-filerne.
//
// Nøglen er "<dyr>-<farve>-<hovedpynt>-<ting>-<baggrund>", fx "fox-2-1-0-5". Tallene er pladser i listerne nedenfor.
// En gammel nøgle uden tal (fx "fox") betyder dyret i sin egen farve uden pynt på den første baggrund.

const STREG = '#2b1b4d';
const n = (v) => +v.toFixed(1);
const k = (w = 5) => `stroke="${STREG}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"`;
const circ = (x, y, r, f, w = 5) => `<circle cx="${n(x)}" cy="${n(y)}" r="${n(r)}" fill="${f}" ${w ? k(w) : ''}/>`;
const ell = (x, y, rx, ry, f, w = 5, rot = 0) =>
  `<ellipse cx="${n(x)}" cy="${n(y)}" rx="${n(rx)}" ry="${n(ry)}" fill="${f}" ${w ? k(w) : ''}${rot ? ` transform="rotate(${rot} ${n(x)} ${n(y)})"` : ''}/>`;
const path = (d, f = 'none', w = 5) => `<path d="${d}" fill="${f}" ${w ? k(w) : ''}/>`;
const rect = (x, y, b, h, r, f, w = 5, rot = 0) =>
  `<rect x="${n(x)}" y="${n(y)}" width="${n(b)}" height="${n(h)}" rx="${r}" fill="${f}" ${w ? k(w) : ''}${rot ? ` transform="rotate(${rot} ${n(x + b / 2)} ${n(y + h / 2)})"` : ''}/>`;
const linje = (x1, y1, x2, y2, f, w) => `<line x1="${n(x1)}" y1="${n(y1)}" x2="${n(x2)}" y2="${n(y2)}" stroke="${f}" stroke-width="${w}" stroke-linecap="round"/>`;
const roer = (x1, y1, x2, y2, f, w) => linje(x1, y1, x2, y2, STREG, w + 9) + linje(x1, y1, x2, y2, f, w);
const spejl = (s) => s + `<g transform="translate(200 0) scale(-1 1)">${s}</g>`;
const farv = (s, f) => s.replaceAll(STREG, f);
const stjerne = (x, y, r, f, w = 4) => path(`M${x} ${y - r} L${n(x + r * 0.28)} ${n(y - r * 0.28)} L${x + r} ${y} L${n(x + r * 0.28)} ${n(y + r * 0.28)} L${x} ${y + r} L${n(x - r * 0.28)} ${n(y + r * 0.28)} L${x - r} ${y} L${n(x - r * 0.28)} ${n(y - r * 0.28)} Z`, f, w);

/* ------------------------------------------------------------- hovedet */

function oerer(d) {
  const f = d.oereFarve ?? d.farve, i = d.oereIndre ?? '#ffb3c7';
  switch (d.oerer) {
    case 'rund': return spejl(circ(52, 42, 21, f) + circ(52, 44, 10, i, 0));
    case 'spids': return spejl(path('M40 70 L36 8 L88 38 Z', f) + path('M49 52 L47 26 L70 40 Z', i, 0));
    case 'lang': return spejl(ell(74, 14, 15, 42, f, 5, -8) + ell(74, 18, 6, 28, i, 0, -8));
    case 'stor': return spejl(ell(34, 84, 34, 44, f) + ell(36, 86, 20, 30, i, 0));
    case 'side': return spejl(circ(38, 88, 19, f) + circ(38, 88, 9, i, 0));
    case 'blad': return spejl(ell(36, 66, 24, 12, f, 5, 25) + ell(38, 67, 13, 5, i, 0, 25));
    default: return '';
  }
}

/** Hovedet med ansigt. Midten er (100, 88), toppen af hovedet y 32. */
function hoved(d) {
  let s = d.bagHoved ?? '';
  s += oerer(d);
  s += ell(100, 88, d.hovedB ?? 62, d.hovedH ?? 56, d.farve);
  s += d.paaHoved ?? '';
  const oy = d.oejneY ?? 80, ox = d.oejneX ?? 24;
  if (d.oejne !== 'top') s += spejl(circ(100 - ox, oy, 9, STREG, 0) + circ(100 - ox + 3, oy - 3, 3, '#fff', 0));
  if (d.kinder) s += spejl(circ(58, 104, 9, d.kinder, 0));
  if (d.mule) s += ell(100, d.muleY ?? 108, d.muleB ?? 28, d.muleH ?? 21, d.mule, d.muleStreg ?? 0);
  s += d.ansigt ?? (ell(100, 99, 9, 6.5, d.naese ?? STREG, 0) + path('M88 111 Q100 123 112 111', 'none', 4));
  return s;
}

const striber = (f) => spejl(farv(path('M40 78 L60 84 M42 96 L60 96', 'none', 6), f)) + farv(path('M92 36 L92 52 M108 36 L108 52 M100 34 L100 56', 'none', 6), f);
const manke = (f) => { let s = ''; for (let i = 0; i < 12; i++) { const a = (i / 12) * Math.PI * 2; s += circ(100 + Math.cos(a) * 62, 88 + Math.sin(a) * 58, 22, f); } return s; };
const takker = (f, antal, r1, r2, cy = 88) => {
  let s = '';
  for (let i = 0; i < antal; i++) {
    const a = Math.PI * (1.1 + (i / (antal - 1)) * 0.8);
    const x = 100 + Math.cos(a) * r1, y = cy + Math.sin(a) * (r1 - 6);
    s += path(`M${n(x - 13)} ${n(y + 10)} L${n(100 + Math.cos(a) * r2)} ${n(cy + Math.sin(a) * r2)} L${n(x + 13)} ${n(y + 10)} Z`, f);
  }
  return s;
};

/**
 * De 20 dyr. Nøglerne fra de gamle emoji-figurer (fox, bear, ...) er de samme, så gemte profiler virker videre.
 * `brille` er hvor brillerne sidder, når øjnene ikke er de almindelige.
 */
export const DYR = [
  ['fox', 'Ræv', {
    farve: '#f0702e', oerer: 'spids', oereIndre: '#3a2a2a', skulder: '#f0702e',
    paaHoved: path('M42 100 Q70 92 100 104 Q130 92 158 100 Q150 142 100 143 Q50 142 42 100 Z', '#fff7ea', 0),
  }],
  ['bear', 'Bjørn', { farve: '#b5763a', oerer: 'rund', oereIndre: '#e8c79a', mule: '#e8c79a' }],
  ['cat', 'Kat', {
    farve: '#ffa53d', oerer: 'spids', mule: '#fff3dc', paaHoved: striber('#d9731a'),
    ansigt: path('M93 96 L107 96 L100 105 Z', '#ff7fa5', 3) + path('M100 105 L100 111 M88 111 Q94 119 100 111 Q106 119 112 111', 'none', 4)
      + spejl(path('M70 104 L44 98 M70 110 L44 114', 'none', 3)),
  }],
  ['dog', 'Hund', {
    farve: '#e8c088', mule: '#fff3dc',
    paaHoved: spejl(path('M48 50 Q20 60 24 108 Q34 124 50 112 Q52 80 64 50 Z', '#8a5a3a')) + circ(128, 70, 20, '#c9935a', 0),
    ansigt: ell(100, 98, 11, 8, STREG, 0) + path('M100 106 L100 112 M86 112 Q93 122 100 112 Q107 122 114 112', 'none', 4) + ell(100, 126, 8, 10, '#ff7fa5', 3),
  }],
  ['rabbit', 'Kanin', {
    farve: '#f1ecf7', oerer: 'lang', kinder: '#ffc2d4',
    ansigt: ell(100, 98, 8, 6, '#ff7fa5', 0) + path('M100 104 L100 112 M88 112 Q100 122 112 112', 'none', 4) + rect(94, 114, 12, 12, 3, '#fff', 3),
  }],
  ['frog', 'Frø', {
    farve: '#6cc24a', oejne: 'top', hovedH: 50, brille: [44, 32],
    paaHoved: spejl(circ(68, 44, 22, '#6cc24a') + circ(68, 44, 14, '#fff', 0) + circ(70, 44, 8, STREG, 0)),
    ansigt: path('M62 98 Q100 132 138 98', 'none', 5) + spejl(circ(92, 84, 2.5, STREG, 0)), kinder: '#ff9ab0',
  }],
  ['owl', 'Ugle', {
    farve: '#a9713c', skulder: '#7a4c22', oejne: 'top', brille: [82, 26],
    bagHoved: spejl(path('M48 56 L40 14 L84 38 Z', '#7a4c22')),
    paaHoved: spejl(circ(74, 82, 25, '#f1dcb0', 4) + circ(76, 82, 11, STREG, 0) + circ(79, 79, 3.5, '#fff', 0)),
    ansigt: path('M90 96 L110 96 L100 118 Z', '#ffb02e'),
  }],
  ['lion', 'Løve', {
    farve: '#f7c04a', oerer: 'rund', oereIndre: '#c9761f', mule: '#fff3dc', bagHoved: manke('#c9761f'),
    ansigt: path('M91 96 L109 96 L100 107 Z', '#8a4a1a', 3) + path('M100 107 L100 112 M88 112 Q94 120 100 112 Q106 120 112 112', 'none', 4),
  }],
  ['panda', 'Panda', {
    farve: '#ffffff', oerer: 'rund', oereFarve: '#3a2a4a', oereIndre: '#3a2a4a', skulder: '#3a2a4a',
    paaHoved: spejl(ell(76, 80, 17, 21, '#3a2a4a', 0, 20)), kinder: '#ffc2d4',
  }],
  ['unicorn', 'Enhjørning', {
    farve: '#fbf7ff', oerer: 'spids', oereIndre: '#ffc2e0', kinder: '#ffc2e0', hovedB: 56, hovedH: 58,
    bagHoved: path('M120 30 Q170 40 162 100 Q176 126 150 142 Q156 110 140 92 Z', '#ff8fc0')
      + path('M128 34 Q160 52 150 104 Q150 80 132 68 Z', '#8fd3ff') + path('M70 34 Q100 14 132 36 L126 52 Q100 36 74 50 Z', '#ffd23f'),
    paaHoved: path('M88 36 L100 -8 L112 36 Z', '#ffd23f') + farv(path('M92 24 L108 18 M90 12 L106 6', 'none', 3), '#e8a04a'),
    ansigt: ell(100, 118, 30, 20, '#ffd6ea', 4) + spejl(ell(90, 116, 3.5, 5, STREG, 0)) + path('M90 128 Q100 134 110 128', 'none', 3),
  }],
  ['dragon', 'Drage', {
    farve: '#5fbf6a', mule: '#b7f29a', muleB: 34, muleH: 22, muleY: 112, kinder: '#ff9ab0',
    bagHoved: spejl(path('M58 50 Q40 20 52 -2 Q64 24 80 40 Z', '#ffe28a')) + takker('#ff8f3d', 5, 58, 84),
    oerer: 'blad', oereIndre: '#3f9a4a',
    ansigt: spejl(ell(90, 106, 4, 5, STREG, 0)) + path('M82 120 Q100 132 118 120', 'none', 4) + spejl(path('M90 124 L94 131 L98 125', '#fff', 2)),
  }],
  ['robot', 'Robot', {
    farve: '#b9c7d6', skulder: '#9fb2c8', oerer: 'side', oereFarve: '#ff4d6a', oereIndre: '#ffd23f',
    bagHoved: roer(100, 34, 100, 4, '#9fb2c8', 5) + circ(100, 4, 10, '#ff4d6a'),
    paaHoved: rect(44, 36, 112, 104, 26, '#b9c7d6') + rect(58, 60, 84, 42, 14, '#3a2a6a', 0),
    oejneY: 81, kinder: '#ff8fc0',
    ansigt: spejl(circ(76, 81, 9, '#8fffd9', 0)) + rect(78, 112, 44, 16, 6, '#fff7ea', 4) + farv(path('M89 114 L89 126 M100 114 L100 126 M111 114 L111 126', 'none', 3), '#9fb2c8'),
  }],
  ['cow', 'Ko', {
    farve: '#ffffff', oerer: 'blad', oereIndre: '#f7b9cc', oereFarve: '#8a5a3a',
    bagHoved: spejl(path('M60 44 Q40 30 46 8 Q62 18 76 36 Z', '#fff0c4')),
    paaHoved: path('M100 34 Q150 30 160 76 Q150 100 128 96 Q112 70 100 34 Z', '#8a5a3a', 0),
    ansigt: ell(100, 114, 36, 24, '#ffb3c7', 4) + spejl(ell(86, 112, 5, 7, STREG, 0)) + path('M88 126 Q100 132 112 126', 'none', 3),
  }],
  ['pig', 'Gris', {
    farve: '#ffa6c1', oerer: 'spids', oereIndre: '#ff7fa5',
    ansigt: ell(100, 104, 24, 17, '#ff7fa5', 4) + spejl(ell(92, 104, 4, 6, STREG, 0)) + path('M90 126 Q100 133 110 126', 'none', 4),
  }],
  ['horse', 'Hest', {
    farve: '#b5763a', oerer: 'spids', oereIndre: '#e8c79a', hovedB: 50, hovedH: 58,
    bagHoved: path('M70 30 Q100 -4 130 30 L138 96 Q150 110 142 124 L132 60 Z', '#5a3418'),
    paaHoved: path('M84 34 Q100 22 116 34 Q112 54 100 60 Q88 54 84 34 Z', '#5a3418', 0) + path('M94 62 Q100 56 106 62 L104 84 Q100 88 96 84 Z', '#fff', 0),
    ansigt: ell(100, 120, 34, 24, '#e8c79a', 4) + spejl(ell(88, 116, 4, 6, STREG, 0)) + path('M88 130 Q100 137 112 130', 'none', 3),
  }],
  ['penguin', 'Pingvin', {
    farve: '#3a3550', kinder: '#ffb3c7', bryst: '#ffffff',
    paaHoved: path('M100 62 Q66 40 50 82 Q48 128 100 138 Q152 128 150 82 Q134 40 100 62 Z', '#fff', 0),
    ansigt: path('M86 98 L114 98 L100 116 Z', '#ffb02e'),
  }],
  ['dino', 'Dino', {
    farve: '#7cc8f0', mule: '#d6f0ff', muleB: 40, muleH: 24, muleY: 112, kinder: '#ff9ab0',
    bagHoved: takker('#ffb02e', 6, 60, 88),
    paaHoved: circ(62, 60, 7, '#5aa8d6', 0) + circ(140, 56, 8, '#5aa8d6', 0) + circ(126, 40, 5, '#5aa8d6', 0),
    ansigt: spejl(circ(90, 102, 3, STREG, 0)) + path('M74 118 Q100 136 126 118', 'none', 4) + spejl(path('M84 122 L88 130 L92 124', '#fff', 2)),
  }],
  ['squirrel', 'Egern', {
    farve: '#c8662e', oerer: 'spids', oereIndre: '#f1cfa3', mule: '#fff3dc', kinder: '#ffb3c7',
    bagHoved: path('M140 150 Q206 150 196 70 Q188 20 150 30 Q182 50 172 92 Q166 120 132 120 Z', '#e07a3a')
      + farv(path('M158 44 Q184 64 176 100', 'none', 6), '#f1cfa3')
      + spejl(path('M42 22 L48 4 L56 22 Z', '#c8662e', 3)),
    ansigt: ell(100, 99, 8, 6, STREG, 0) + path('M100 104 L100 110 M88 110 Q100 121 112 110', 'none', 4) + rect(94, 112, 12, 11, 3, '#fff', 3),
  }],
  ['seal', 'Sæl', {
    farve: '#9aa7b8', hovedB: 64, hovedH: 54, mule: '#eef0f6', muleB: 32, muleH: 22, muleY: 110, kinder: '#ffb3c7',
    ansigt: ell(100, 100, 10, 7, STREG, 0) + spejl(circ(84, 110, 2.5, STREG, 0) + circ(90, 118, 2.5, STREG, 0) + path('M70 108 L44 102 M70 116 L44 120', 'none', 3))
      + path('M92 120 Q100 128 108 120', 'none', 4),
  }],
  ['tiger', 'Tiger', {
    farve: '#ff9330', oerer: 'rund', oereIndre: '#fff3dc', mule: '#fff3dc', paaHoved: striber('#2b1b4d'),
    ansigt: path('M92 96 L108 96 L100 106 Z', '#ff7fa5', 3) + path('M100 106 L100 112 M88 112 Q94 120 100 112 Q106 120 112 112', 'none', 4),
  }],
];

/** Farven på dyret. Plads 0 er dyrets egen farve, 7 er regnbue. */
export const FARVER = [
  ['naturlig', null],
  ['roed', '#ff5d5d'],
  ['blaa', '#5fa8f0'],
  ['groen', '#6cd05a'],
  ['lilla', '#b08cf0'],
  ['guld', '#ffc531'],
  ['sort', '#4a4560'],
  ['regnbue', 'regnbue'],
];

/* ------------------------------------------------------------ hovedpynt (tegnes i hovedets mål, toppen er y 32) */

export const HOVEDPYNT = [
  ['ingen', ''],
  ['krone', path('M62 44 L58 4 L80 24 L100 -2 L120 24 L142 4 L138 44 Z', '#ffd23f') + circ(100, 22, 7, '#ff4d6a', 3) + circ(76, 32, 5, '#5fa8f0', 3) + circ(124, 32, 5, '#6cd05a', 3)
    + circ(58, 4, 5, '#fff7ea', 3) + circ(100, -2, 5, '#fff7ea', 3) + circ(142, 4, 5, '#fff7ea', 3)],
  ['cowboyhat', path('M68 34 Q64 -6 84 -4 Q100 6 116 -4 Q136 -6 132 34 Z', '#c98a4a') + path('M18 36 Q40 54 100 50 Q160 54 182 36 Q176 24 150 32 Q100 42 50 32 Q24 24 18 36 Z', '#b5763a')
    + rect(68, 24, 64, 10, 3, '#5a3418', 0)],
  ['hue', path('M40 62 Q36 -6 100 -8 Q164 -6 160 62 Z', '#ff5d8a') + rect(36, 46, 128, 24, 12, '#fff7ea')
    + farv(path('M66 40 L66 6 M100 40 L100 -2 M134 40 L134 6', 'none', 4), '#e0407a') + circ(100, -12, 15, '#fff7ea')],
  ['sloejfe', path('M128 30 L102 6 L102 46 Z', '#ff5d8a') + path('M136 30 L162 6 L162 46 Z', '#ff5d8a') + circ(132, 28, 10, '#ff9ac0')],
  ['pirathat', path('M30 46 Q40 0 100 -2 Q160 0 170 46 Q100 30 30 46 Z', '#2b2440') + path('M30 46 Q100 26 170 46', 'none', 5).replaceAll(STREG, '#ffd23f')
    + circ(100, 18, 10, '#fff7ea', 0) + farv(path('M90 32 L110 40 M110 32 L90 40', 'none', 4), '#fff7ea')],
  ['byggehjelm', path('M38 58 Q36 0 100 -2 Q164 0 162 58 Z', '#ffc531') + rect(26, 50, 148, 16, 8, '#ffc531') + rect(90, -4, 20, 54, 6, '#ffe28a', 4)],
  ['blomsterkrans', [[44, 50, '#ff5d8a'], [62, 32, '#ffd23f'], [82, 22, '#8fd3ff'], [100, 19, '#ff8fc0'], [118, 22, '#b08cf0'], [138, 32, '#ffd23f'], [156, 50, '#ff5d8a']]
    .map(([x, y, f]) => [0, 72, 144, 216, 288].map((v) => circ(x + Math.cos((v * Math.PI) / 180) * 8, y + Math.sin((v * Math.PI) / 180) * 8, 7, f, 3)).join('') + circ(x, y, 5, '#fff7ea', 0)).join('')
    + spejl(ell(52, 40, 10, 5, '#6cd05a', 3, -40))],
  ['troldmandshat', path('M48 44 Q90 10 112 -34 Q118 10 152 44 Z', '#4a5fd0') + path('M16 44 Q100 64 184 44 Q100 30 16 44 Z', '#4a5fd0')
    + stjerne(104, 4, 11, '#ffd23f', 3) + stjerne(122, 22, 8, '#ffd23f', 3) + stjerne(78, 28, 7, '#fff7ea', 3)],
  ['vikinghjelm', spejl(path('M48 40 Q18 30 20 -6 Q34 18 58 22 Z', '#fff7ea')) + path('M40 56 Q38 4 100 2 Q162 4 160 56 Z', '#b9c7d6')
    + rect(36, 46, 128, 16, 6, '#e8a04a') + spejl(circ(58, 54, 3, STREG, 0))],
  ['kasket', path('M42 54 Q40 2 100 0 Q160 2 158 54 Z', '#5fa8f0') + path('M140 48 Q190 44 196 58 Q170 64 136 58 Z', '#3f7fd0') + circ(100, 2, 6, '#3f7fd0')],
  ['hoeretelefoner', path('M36 90 Q30 6 100 6 Q170 6 164 90', 'none', 22) + path('M36 90 Q30 6 100 6 Q170 6 164 90', 'none', 13).replaceAll(STREG, '#ff4d6a')
    + spejl(rect(22, 66, 30, 48, 12, '#2b2440') + rect(28, 74, 16, 32, 6, '#ff4d6a', 0))],
];

/* ---------------------------------------------- ting (`ansigt` i hovedets mål, `hals` og `bag` i figurens mål 200 x 200) */

const brilleGlas = (x, y, f, w) => spejl(circ(100 - x, y, 17, f, w)) + path(`M${100 - x + 17} ${y} Q100 ${y - 8} ${100 + x - 17} ${y}`, 'none', 4);

export const TING = [
  ['ingen', {}],
  ['briller', { ansigt: (bx, by) => brilleGlas(bx, by, '#ffffff55', 5) + spejl(path(`M${100 - bx - 17} ${by - 4} L${100 - bx - 34} ${by - 8}`, 'none', 4)) }],
  ['solbriller', { ansigt: (bx, by) => spejl(rect(100 - bx - 20, by - 13, 40, 26, 11, '#2b2440')) + path(`M${100 - bx + 20} ${by - 4} L${100 + bx - 20} ${by - 4}`, 'none', 5)
    + spejl(path(`M${100 - bx - 12} ${by - 6} L${100 - bx - 2} ${by - 6}`, 'none', 3).replaceAll(STREG, '#8fd3ff')) }],
  ['toerklaede', { hals: path('M48 150 Q100 170 152 150 L154 166 Q100 186 46 166 Z', '#ff5d5d') + path('M120 166 L118 206 L140 206 L138 162 Z', '#ff5d5d')
    + farv(path('M60 158 L60 170 M80 162 L80 176 M100 164 L100 178 M140 160 L140 172', 'none', 4), '#ffd6d6') }],
  ['butterfly', { hals: path('M100 158 L72 144 L72 174 Z', '#ff4d6a') + path('M100 158 L128 144 L128 174 Z', '#ff4d6a') + circ(100, 158, 8, '#c0304a') }],
  ['medalje', { hals: path('M80 148 L100 176 L120 148', 'none', 12).replaceAll(STREG, '#5fa8f0') + circ(100, 182, 15, '#ffc531') + stjerne(100, 182, 9, '#fff7ea', 0) }],
  ['perlekaede', { hals: [...Array(11)].map((_, i) => { const a = Math.PI * (0.15 + (i / 10) * 0.7); return circ(100 - Math.cos(a) * 52, 144 + Math.sin(a) * 22, 6.5, '#fff7ea', 3); }).join('') }],
  ['kappe', { bag: path('M14 200 Q20 120 46 112 L100 150 L154 112 Q180 120 186 200 Z', '#d0304a'), hals: spejl(path('M100 160 L60 136 L52 150 L100 172 Z', '#ff4d6a', 4)) + circ(100, 162, 8, '#ffd23f', 3) }],
];

/* ------------------------------------------------------------ baggrund */

const prikker = (f) => [[40, 46], [150, 40], [30, 120], [170, 118], [70, 22], [130, 170], [56, 176], [176, 70]].map(([x, y]) => circ(x, y, 7, f, 0)).join('');
export const BAGGRUNDE = [
  ['himmel', '#cfe9ff', ''],
  ['rosa', '#ffd6e6', ''],
  ['mynte', '#ccf3dc', ''],
  ['sol', '#fff0b3', ''],
  ['lavendel', '#e4dbff', ''],
  ['abrikos', '#ffdcc4', ''],
  ['nat', '#2e3a7a', [[38, 44, 9], [160, 38, 7], [28, 120, 6], [172, 112, 8], [72, 20, 5], [140, 70, 5]].map(([x, y, r]) => stjerne(x, y, r, '#ffd23f', 0)).join('')],
  ['prikker', '#ffe9a8', prikker('#ffc531')],
];

/* ------------------------------------------------------------ figuren */

/** Læser en nøgle. Ugyldige nøgler giver null. Gamle nøgler (kun dyret) er gyldige. Samme regler som Domain/Accounts/Figur.cs. */
export function laesNoegle(noegle) {
  if (typeof noegle !== 'string') return null;
  const [dyr, ...tal] = noegle.split('-');
  const d = DYR.findIndex(([id]) => id === dyr);
  if (d < 0) return null;
  if (tal.length === 0) return { dyr: d, farve: 0, hovedpynt: 0, ting: 0, baggrund: 0 };
  if (tal.length !== 4 || !tal.every((t) => /^(0|[1-9]\d?)$/.test(t))) return null;
  const [farve, hovedpynt, ting, baggrund] = tal.map(Number);
  if (farve >= FARVER.length || hovedpynt >= HOVEDPYNT.length || ting >= TING.length || baggrund >= BAGGRUNDE.length) return null;
  return { dyr: d, farve, hovedpynt, ting, baggrund };
}

export const lavNoegle = (v) => `${DYR[v.dyr][0]}-${v.farve}-${v.hovedpynt}-${v.ting}-${v.baggrund}`;

/* ------------------------------------------------------- delene til portalen */

// Pladsholdere, som sættes ind, når figuren tegnes: {FARVE} er dyrets valgte farve, {ID} gør klip og farveforløb unikke.
const PH_FARVE = '{FARVE}';
const REGNBUE = `<linearGradient id="{ID}-r" x1="0" y1="0" x2="1" y2="1">${['#ff5d5d', '#ffb02e', '#ffe14d', '#6cd05a', '#5fa8f0', '#b08cf0']
  .map((c, i) => `<stop offset="${n(i / 5)}" stop-color="${c}"/>`).join('')}</linearGradient>`;

/** Dyret i sin egen farve (farvet = false) eller med pladsholderen {FARVE} (farvet = true). */
function dyrIFarve(grund, farvet) {
  if (!farvet) return grund;
  const d = { ...grund, farve: PH_FARVE, skulder: grund.skulder && grund.skulder !== grund.farve ? grund.skulder : PH_FARVE };
  if (grund.oereFarve === undefined) d.oereFarve = PH_FARVE;
  return d;
}
const krop = (d) => ell(100, 204, 66, 56, d.skulder ?? d.farve) + (d.bryst ? ell(100, 210, 38, 50, d.bryst, 0) : '');

/**
 * Alle dele som tekst. Portalen (Web/Figurer/figur-dele.json) sætter dem sammen i samme rækkefølge som `figur` herunder:
 * baggrund, ting bag, krop, ting ved halsen, og i hovedets mål: hoved, ting i ansigtet og hovedpynt.
 */
export function dele() {
  return {
    start: '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 200 200"><defs><clipPath id="{ID}-c"><circle cx="100" cy="100" r="98"/></clipPath>',
    regnbue: REGNBUE,
    midt: '</defs><g clip-path="url(#{ID}-c)">',
    hovedStart: '<g transform="translate(18 26) scale(0.82)">',
    slut: '</g></g></svg>',
    dyr: DYR.map(([id, navn, grund]) => {
      const [bx, by] = grund.brille ?? [grund.oejneX ?? 24, grund.oejneY ?? 80];
      return {
        id, navn,
        krop: krop(grund), kropFarvet: krop(dyrIFarve(grund, true)),
        hoved: hoved(grund), hovedFarvet: hoved(dyrIFarve(grund, true)),
        ansigt: TING.map(([, t]) => (t.ansigt ? t.ansigt(bx, by) : '')),
      };
    }),
    farver: FARVER.map(([id, farve]) => ({ id, farve })),
    hovedpynt: HOVEDPYNT.map(([id, svg]) => ({ id, svg })),
    ting: TING.map(([id, t]) => ({ id, bag: t.bag ?? '', hals: t.hals ?? '' })),
    baggrunde: BAGGRUNDE.map(([id, bund, moenster]) => ({ id, svg: `<circle cx="100" cy="100" r="100" fill="${bund}"/>` + moenster })),
  };
}

/** Sætter delene sammen til én SVG på 200 x 200. Portalen gør præcis det samme i FigurTegner.cs. */
export function saetSammen(D, v, id = 'f') {
  const dyr = D.dyr[v.dyr], farve = D.farver[v.farve].farve, ting = D.ting[v.ting];
  const fyld = farve === 'regnbue' ? `url(#{ID}-r)` : farve;
  let s = D.start + (farve === 'regnbue' ? D.regnbue : '') + D.midt
    + D.baggrunde[v.baggrund].svg + ting.bag + (farve ? dyr.kropFarvet : dyr.krop) + ting.hals
    + D.hovedStart + (farve ? dyr.hovedFarvet : dyr.hoved) + dyr.ansigt[v.ting] + D.hovedpynt[v.hovedpynt].svg + D.slut;
  if (farve) s = s.replaceAll(PH_FARVE, fyld);
  return s.replaceAll('{ID}', id);
}

let D;
/** Tegner figuren ud fra nøglen. `id` gør klip og farveforløb unikke, når mange figurer står på samme side. */
export function figur(noegle, id = 'f') {
  const v = laesNoegle(noegle);
  if (!v) throw new Error(`Ukendt figur: ${noegle}`);
  return saetSammen((D ??= dele()), v, id);
}

export const antalFigurer = DYR.length * FARVER.length * HOVEDPYNT.length * TING.length * BAGGRUNDE.length;

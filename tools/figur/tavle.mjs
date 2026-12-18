#!/usr/bin/env node
// Tegner en tavle med figurbyggerens dele og 24 tilfældige figurer, så de kan godkendes.
//   node tools/figur/tavle.mjs <mappe>      skriver <mappe>/figur-tavle.html
import { mkdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { DYR, FARVER, HOVEDPYNT, TING, BAGGRUNDE, figur, lavNoegle, antalFigurer } from './figur.mjs';

const ud = process.argv[2] ?? '.';
let nr = 0;
const fig = (v) => `<div class="f">${figur(lavNoegle(v), `t${nr++}`)}</div>`;
const raekke = (titel, figurer) => `<h2>${titel}</h2><div class="r">${figurer.join('')}</div>`;

// Fast frø, så tavlen er den samme hver gang.
let froe = 20261218;
const tal = (max) => { froe = (froe + 0x6d2b79f5) | 0; let t = Math.imul(froe ^ (froe >>> 15), 1 | froe); t ^= t + Math.imul(t ^ (t >>> 7), 61 | t); return (((t ^ (t >>> 14)) >>> 0) % max); };
const tilfaeldig = () => ({ dyr: tal(DYR.length), farve: tal(3) === 0 ? tal(FARVER.length) : 0, hovedpynt: tal(HOVEDPYNT.length), ting: tal(TING.length), baggrund: tal(BAGGRUNDE.length) });

const html = `<!doctype html><meta charset="utf-8"><title>Figurtavle</title><style>
body{font-family:system-ui,sans-serif;background:#fbf8f2;color:#2b1b4d;margin:24px;width:1240px}
h1{font-size:28px;margin:0 0 4px}p{margin:0 0 12px}h2{font-size:18px;margin:18px 0 8px}
.r{display:flex;flex-wrap:wrap;gap:10px}.f{width:110px;height:110px}.f svg{width:100%;height:100%}
.stor .f{width:140px;height:140px}
</style>
<h1>Barnets figur: ${antalFigurer.toLocaleString('da-DK')} mulige figurer</h1>
<p>Fem lag: dyr (${DYR.length}), farve (${FARVER.length}), hovedpynt (${HOVEDPYNT.length}), ting (${TING.length}) og baggrund (${BAGGRUNDE.length}).</p>
<div class="stor">${raekke('24 tilfældige figurer', [...Array(24)].map(() => fig(tilfaeldig())))}</div>
${raekke('Dyr', DYR.map((_, i) => fig({ dyr: i, farve: 0, hovedpynt: 0, ting: 0, baggrund: i % BAGGRUNDE.length })))}
${raekke('Farver (på ræven)', FARVER.map((_, i) => fig({ dyr: 0, farve: i, hovedpynt: 0, ting: 0, baggrund: 0 })))}
${raekke('Hovedpynt (på bjørnen)', HOVEDPYNT.map((_, i) => fig({ dyr: 1, farve: 0, hovedpynt: i, ting: 0, baggrund: 3 })))}
${raekke('Ting (på katten)', TING.map((_, i) => fig({ dyr: 2, farve: 0, hovedpynt: 0, ting: i, baggrund: 2 })))}
${raekke('Baggrunde (på pandaen)', BAGGRUNDE.map((_, i) => fig({ dyr: 8, farve: 0, hovedpynt: 0, ting: 0, baggrund: i })))}
`;
mkdirSync(ud, { recursive: true });
writeFileSync(join(ud, 'figur-tavle.html'), html);
console.log(`Tavle skrevet til ${join(ud, 'figur-tavle.html')}`);

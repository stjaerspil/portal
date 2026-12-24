/* Forsidens kort over Stjær på et canvas. Ingen afhængigheder, intet byggetrin.
   verden.js kender øen, egnene og stederne. kort-data.js og billedarkene i /kort/ er tegnet på forhånd af tools/kort/tegn.mjs.
   Her tegnes grunden (græs, veje, bane) som streger, tingene som billeder, og alt det, der bevæger sig.
   Først ses hele øen. Et tryk zoomer ind på egnen; dér åbner et tryk på et sted spillet. */
(() => {
'use strict';
const V = window.StjaerVerden, D = window.StjaerKortData, canvas = document.getElementById('kort');
if (!V || !D || !canvas || !canvas.getContext) return;
const ctx = canvas.getContext('2d');
const { P, T } = V;
document.documentElement.classList.add('har-kort');

/* Spillene kommer fra konfigurationen (FrontPage:Games) som links i #spil: sted -> navn og adresse */
const SPIL = {};
document.querySelectorAll('#spil a[data-sted]').forEach(a => { SPIL[a.dataset.sted] = { navn: a.textContent.trim(), url: a.href }; });
const STED = {};
V.STEDER.forEach(s => { STED[s.id] = s; });
const roligt = matchMedia('(prefers-reduced-motion:reduce)').matches;

/* ---------- Billedark i tre størrelser: det mindste, der er skarpt nok, hentes først ---------- */
const NIVEAUER = [['lille', .5], ['mellem', 1], ['stor', 2]];
const ark = NIVEAUER.map(() => ({ billeder: [], klar: false, bedt: false }));
function hent(n) {
  const a = ark[n];
  if (a.bedt) return;
  a.bedt = true;
  let mangler = D.ark;
  for (let k = 0; k < D.ark; k++) {
    const img = new Image();
    img.onload = () => { if (--mangler === 0) { a.klar = true; skift(); } };
    img.src = `/kort/ark-${k}-${NIVEAUER[n][0]}.webp?v=${D.v}`;
    a.billeder.push(img);
  }
}
// det bedste hentede ark til den zoom, der tegnes i (px = skærmpixels pr. enhed på kortet)
function niveau(px) {
  let oenske = NIVEAUER.findIndex(([, s]) => s >= px * .8);
  if (oenske < 0) oenske = NIVEAUER.length - 1;
  hent(oenske);
  for (let n = oenske; n < ark.length; n++) if (ark[n].klar) return n;
  for (let n = oenske - 1; n >= 0; n--) if (ark[n].klar) return n;
  return -1;
}

/* ---------- Udsnit: vb = [x, y, bredde, højde] i kortets enheder ---------- */
const HELE = [-1610, -860, 3050, 2170];
let vb = HELE.slice(), egnNu = null, flyvning = null, bredde = 1, hoejde = 1, dpr = 1, k = 1;
const maal = e => {
  const a = innerWidth / innerHeight;
  if (!e) { const [bx, by, bw, bh] = HELE, vw = Math.max(bh * a, bw), vh = vw / a; return [bx + (bw - vw) / 2, by + (bh - vh) / 2, vw, vh]; }
  const [x, y] = P(e.midt[0], e.midt[1], 1), vw = Math.max(e.r * 56 * a, e.r * 92 * (a >= 1 ? 1 : .7)), vh = vw / a;
  return [x - vw / 2, y - vh / 2, vw, vh];
};
function klem() {
  const [bx, by, bw, bh] = HELE;
  vb[0] = vb[2] >= bw ? bx + (bw - vb[2]) / 2 : Math.min(Math.max(vb[0], bx), bx + bw - vb[2]);
  vb[1] = vb[3] >= bh ? by + (bh - vb[3]) / 2 : Math.min(Math.max(vb[1], by), by + bh - vb[3]);
}
function vis(e, straks) {
  egnNu = e || null;
  document.documentElement.classList.toggle('kort-zoomet', !!egnNu);
  try { if (egnNu) sessionStorage.setItem('stjaer:kort-egn', egnNu.id); else sessionStorage.removeItem('stjaer:kort-egn'); } catch { /* uden lager */ }
  const til = maal(egnNu);
  if (straks || roligt) { flyvning = null; vb = til; klem(); } else flyvning = { fra: vb.slice(), til, t0: performance.now(), ms: 650 };
  skift();
}
function passSkaerm() {
  dpr = Math.min(window.devicePixelRatio || 1, 2);
  bredde = innerWidth; hoejde = innerHeight;
  canvas.width = Math.round(bredde * dpr); canvas.height = Math.round(hoejde * dpr);
  flyvning = null; vb = maal(egnNu); klem(); skarp.gyldig = false; skift();
}

/* ---------- Grunden: hav, øen, marker, veje og bane ---------- */
const VAND = '#7fd3ee', VEJ = '#f3e6c4', STRAEDE = '#e4d8b8';
const EGNSFARVE = { by: '#8ed15a', bjerg: '#b7b9a4', tivoli: '#9bd86a', havn: '#8ed15a', station: '#93cc62', land: '#a3d65c' };
let froe = 7;
const tilf = () => (froe = froe * 16807 % 2147483647) / 2147483647;
const BOELGER = [...Array(90)].map(() => [tilf() * 4000 - 2000, tilf() * 2600 - 1000]);
const kyst = (a, b, n) => { for (let x = -n; x <= n; x++) for (let y = -n; y <= n; y++) if (!V.land(a + x, b + y)) return true; return false; };
// fliserne samles til én figur pr. farve, så grunden kan tegnes med få kald
const FLISER = (() => {
  const farver = new Map(), tern = new Path2D(), klintOest = new Path2D(), klintSyd = new Path2D();
  const firkant = (p, a) => { p.moveTo(...P(a[0][0], a[0][1], a[0][2])); for (let n = 1; n < a.length; n++) p.lineTo(...P(a[n][0], a[n][1], a[n][2])); p.closePath(); };
  for (let a = V.KANT.i0; a <= V.KANT.i1; a++) for (let b = V.KANT.j0; b <= V.KANT.j1; b++) {
    if (!V.land(a, b)) continue;
    const e = V.egn(a + .5, b + .5);
    let c = EGNSFARVE[e];
    if ((e === 'havn' || (e === 'station' && a > 4) || (e === 'land' && b > 17)) && b > 8 && kyst(a, b, 2)) c = '#f4e1a1';
    else if (e === 'bjerg' && kyst(a, b, 1)) c = '#a9c27a';
    if (!farver.has(c)) farver.set(c, new Path2D());
    // en anelse overlap, så der ikke ses sprækker mellem fliserne
    firkant(farver.get(c), [[a - .02, b - .02, 0], [a + 1.02, b - .02, 0], [a + 1.02, b + 1.02, 0], [a - .02, b + 1.02, 0]]);
    if ((a + b + 200) % 2) firkant(tern, [[a, b, 0], [a + 1, b, 0], [a + 1, b + 1, 0], [a, b + 1, 0]]);
    if (!V.land(a + 1, b)) firkant(klintOest, [[a + 1, b, 0], [a + 1, b + 1, 0], [a + 1, b + 1, -.6], [a + 1, b, -.6]]);
    if (!V.land(a, b + 1)) firkant(klintSyd, [[a, b + 1, 0], [a + 1, b + 1, 0], [a + 1, b + 1, -.6], [a, b + 1, -.6]]);
  }
  return { farver, tern, klintOest, klintSyd };
})();
function tegnGrund(c) {
  const sti = (a, luk = true) => { c.beginPath(); c.moveTo(...P(a[0][0], a[0][1], a[0][2] || 0)); for (let n = 1; n < a.length; n++) c.lineTo(...P(a[n][0], a[n][1], a[n][2] || 0)); if (luk) c.closePath(); };
  const flade = (i0, j0, i1, j1, farve) => { sti([[i0, j0], [i1, j0], [i1, j1], [i0, j1]]); c.fillStyle = farve; c.fill(); };
  const streg = (a, farve, w, luk = false, dash) => { sti(a, luk); c.strokeStyle = farve; c.lineWidth = w; c.setLineDash(dash || []); c.stroke(); c.setLineDash([]); };
  c.lineCap = 'round'; c.lineJoin = 'round';
  // bølger på havet
  c.strokeStyle = 'rgba(255,255,255,.5)'; c.lineWidth = 3; c.beginPath();
  for (const [x, y] of BOELGER) { c.moveTo(x, y); c.quadraticCurveTo(x + 10, y - 8, x + 20, y); c.quadraticCurveTo(x + 30, y + 8, x + 40, y); }
  c.stroke();
  // øen med klint mod syd og øst
  c.fillStyle = '#9b6b43'; c.fill(FLISER.klintOest); c.fillStyle = '#b8824f'; c.fill(FLISER.klintSyd);
  FLISER.farver.forEach((p, farve) => { c.fillStyle = farve; c.fill(p); });
  c.fillStyle = 'rgba(0,0,0,.05)'; c.fill(FLISER.tern);
  // byens skovbund, bækken og boldbanen
  flade(-8, -10, -1.5, -3.6, '#6fb64f'); flade(-8, -3.6, -5.2, 1.6, '#6fb64f');
  streg(V.BAEK, '#4fbfe9', 9);
  const bb = [4.2, 7.3, 6.5, 9.5], kridt = '#d9f2c9';
  flade(...bb, '#79c95a'); flade(bb[0], 8.36, bb[2], 8.44, kridt); flade(bb[0], bb[1], bb[2], bb[1] + .07, kridt); flade(bb[0], bb[3] - .07, bb[2], bb[3], kridt);
  flade(bb[0], bb[1], bb[0] + .07, bb[3], kridt); flade(bb[2] - .07, bb[1], bb[2], bb[3], kridt);
  // marker på landet
  const mark = (i0, j0, i1, j1, farve, fure) => { flade(i0, j0, i1, j1, farve); for (let n = j0 + .25; n < j1; n += .5) flade(i0 + .1, n, i1 - .1, n + .18, fure); };
  mark(-21, 3, -13.2, 7.6, '#f2d15c', '#e0b93a'); mark(-17.6, 9.4, -12.4, 11.3, '#7cc24a', '#5ea838');
  mark(-12.2, 13.4, -9, 17.2, '#c79a5b', '#a9793d'); mark(-21, 13.2, -17, 15.6, '#f2d15c', '#e0b93a');
  // Tivolis plads
  flade(6, -21.4, 19, -11, '#f6dfb6');
  // stræder og de to store veje
  V.STRAEDER.forEach(r => flade(...r, STRAEDE));
  sti(V.STRAEDE_SKRAA); c.fillStyle = STRAEDE; c.fill();
  const ov = V.VEJ_OEST_VEST, ns = V.VEJ_NORD_SYD;
  flade(ov.i[0], ov.j0, ov.i[1], ov.j1, VEJ); flade(ns.i0, ns.j[0], ns.i1, ns.j[1], VEJ);
  for (let n = ov.i[0] + .3; n < ov.i[1] - .7; n += 1.5) flade(n, 12.15, n + .7, 12.25, '#fff');
  for (let n = ns.j[0] + .3; n < 11.2; n += 1.5) flade(10.65, n, 10.75, n + .7, '#fff');
  // jernbanen
  const bn = V.BANEN;
  flade(bn.i[0], bn.j0, bn.i[1], bn.j1, '#b7a58a');
  for (let n = bn.i[0] + .1; n < bn.i[1] - .2; n += .4) flade(n, bn.j0 + .08, n + .14, bn.j1 - .08, '#6b4a2f');
  streg([[bn.i[0], bn.j0 + .2], [bn.i[1], bn.j0 + .2]], '#555', 3); streg([[bn.i[0], bn.j0 + .5], [bn.i[1], bn.j0 + .5]], '#555', 3);
  // racerbanen: kantsten, asfalt, græs med en sø, og målstreg
  const rb = V.RACERBANE, ud = V.racerbane(0, 3.6), ind = V.racerbane(1.5, 2.1), midt = V.racerbane(.75, 2.85);
  streg(ud, '#fff', 9, true); streg(ud, '#e63b2e', 9, true, [16, 16]);
  c.lineCap = 'butt';
  sti(ud); c.fillStyle = '#5b5f6b'; c.fill();
  sti(ind); c.fillStyle = '#79c95a'; c.fill(); c.strokeStyle = '#fff'; c.lineWidth = 4; c.stroke();
  streg(midt, 'rgba(255,255,255,.8)', 3, true, [14, 18]);
  c.lineCap = 'round';
  { const [x, y] = P(rb.i + rb.w / 2, rb.j + rb.d / 2 + .6); c.beginPath(); c.ellipse(x, y, 70, 36, 0, 0, 7); c.fillStyle = '#4fbfe9'; c.fill(); c.strokeStyle = '#d9f2c9'; c.lineWidth = 5; c.stroke(); }
  const mj = rb.j + rb.d / 2 - 1;
  for (let a = 0; a < 6; a++) for (let b = 0; b < 2; b++) flade(rb.i + rb.w - 1.5 + a * .25, mj + b * .2, rb.i + rb.w - 1.25 + a * .25, mj + .2 + b * .2, (a + b) % 2 ? '#fff' : '#222');
  // flyvepladsens bane
  const [fi, fj] = STED.flyvepladsen.iso;
  flade(fi, fj, fi + 7, fj + 1, '#7b7f8c'); for (let n = .4; n < 6.4; n += 1.3) flade(fi + n, fj + .45, fi + n + .7, fj + .55, '#fff');
}
// grunden gemmes: en grov udgave af hele øen til når kortet flytter sig, og en skarp af det udsnit, der ses, når det står stille
const grov = document.createElement('canvas'), skarp = { c: document.createElement('canvas'), vb: [], gyldig: false };
const GROV_PX = .5;
function tegnGrov() {
  grov.width = HELE[2] * GROV_PX; grov.height = HELE[3] * GROV_PX;
  const c = grov.getContext('2d');
  c.setTransform(GROV_PX, 0, 0, GROV_PX, -HELE[0] * GROV_PX, -HELE[1] * GROV_PX);
  tegnGrund(c);
}
function tegnSkarp() {
  skarp.c.width = canvas.width; skarp.c.height = canvas.height;
  const c = skarp.c.getContext('2d');
  c.setTransform(k, 0, 0, k, -vb[0] * k, -vb[1] * k);
  tegnGrund(c);
  skarp.vb = vb.slice(); skarp.gyldig = true;
}

/* ---------- Ting og figurer fra billedarkene ---------- */
let niv = -1;
function billede(b, x, y, s = 1) {
  const [side, ax, ay, w, h] = D.billeder[b], px = NIVEAUER[niv][1];
  ctx.drawImage(ark[niv].billeder[side], ax * px, ay * px, w * px, h * px, x, y, w * s, h * s);
}
const ses = (x, y, w, h) => x < vb[0] + vb[2] && x + w > vb[0] && y < vb[1] + vb[3] && y + h > vb[1];
// det levende på en ting: røg, det, der drejer, blinker, glimter og vajer
function tegnLiv(liv, t, ox = 0, oy = 0) {
  for (const l of liv) {
    const x = l.x + ox, y = l.y + oy;
    if (l.t === 'roeg') {
      ctx.fillStyle = l.c;
      for (let p = 0; p < 3; p++) {
        const f = (t / 3.2 + p / 3) % 1;
        ctx.globalAlpha = f < .15 ? f / .15 * .85 : .85 * (1 - (f - .15) / .85);
        ctx.beginPath(); ctx.arc(x + 22 * f, y - 85 * f, 9 * l.s * (.4 + 1.4 * f), 0, 7); ctx.fill();
      }
      ctx.globalAlpha = 1;
    } else if (l.t === 'spin') {
      const r = D.billeder[l.b][3] / 2;
      ctx.save(); ctx.translate(x, y); ctx.rotate(t / l.sek * 2 * Math.PI); billede(l.b, -r, -r); ctx.restore();
    } else if (l.t === 'blink') {
      ctx.globalAlpha = (t + l.k * .37) % 1.2 < .6 ? 1 : .2; billede(l.b, x, y); ctx.globalAlpha = 1;
    } else if (l.t === 'tw') {
      ctx.globalAlpha = .625 + .375 * Math.cos((t + l.k * .25) / 3 * 2 * Math.PI); billede(l.b, x, y); ctx.globalAlpha = 1;
    } else if (l.t === 'hop') {
      const f = (t * 1.3 + l.k * .37) % 3;      // to små hop, så en pause
      billede(l.b, x, y - (f < 1 ? Math.abs(Math.sin(f * 2 * Math.PI)) * 7 : 0));
    } else if (l.t === 'vip') {
      const b = D.billeder[l.b];
      ctx.save(); ctx.translate(x + b[3] / 2, y + b[4]); ctx.rotate(Math.sin((t + l.k) / 2.4 * 2 * Math.PI) * .09); billede(l.b, -b[3] / 2, -b[4]); ctx.restore();
    } else if (l.t === 'vaj') {
      const s = .9 + .1 * Math.cos((t + l.k * .3) / 1.6 * 2 * Math.PI);
      ctx.save(); ctx.translate(x, y); ctx.scale(s, 1); billede(l.b, 0, 0); ctx.restore();
    }
  }
}
function figur(navn, x, y, t, s = 1, drej = 0) {
  const f = D.figurer[navn], b = D.billeder[f.b];
  if (!ses(x + (f.x - 40) * s, y + (f.y - 90) * s, (b[3] + 80) * s, (b[4] + 110) * s)) return;
  if (drej || s !== 1) {
    ctx.save(); ctx.translate(x, y); ctx.rotate(drej); ctx.scale(s, s); billede(f.b, f.x, f.y); if (f.liv) tegnLiv(f.liv, t); ctx.restore();
  } else { billede(f.b, x + f.x, y + f.y); if (f.liv) tegnLiv(f.liv, t, x, y); }
}
const LAG = [[], [], [], [], []];
D.ting.forEach((o, n) => { o.n = n; LAG[o.l].push(o); });
const TING = {};   // sted -> ting
D.ting.forEach(o => { if (o.id) TING[o.id] = o; });
const hop = {};    // sted -> tidspunkt for trykket (til hoppet)
// stederne med spil vugger lidt, og et sted hopper, når man trykker på det
function vugOgHop(o, t) {
  const b = D.billeder[o.b], cx = o.x + b[3] / 2, by = o.y + b[4];
  let drej = 0, sx = 1, sy = 1, ty = 0;
  const h = hop[o.id] === undefined ? 9 : t - hop[o.id];
  if (h < .75) {
    const f = h / .75, trin = [[0, 1, 1, 0], [.18, 1.18, .78, 0], [.42, .88, 1.2, -.05], [.66, 1.06, .95, 0], [1, 1, 1, 0]];
    let n = 1; while (trin[n][0] < f) n++;
    const a = trin[n - 1], z = trin[n], u = (f - a[0]) / (z[0] - a[0]);
    sx = a[1] + (z[1] - a[1]) * u; sy = a[2] + (z[2] - a[2]) * u; ty = (a[3] + (z[3] - a[3]) * u) * b[4];
  } else if (o.vug) drej = Math.sin(t / 4 * 2 * Math.PI) * .035;
  else if (SPIL[o.id] && !roligt) {
    const f = (t + o.n * .7) / 2.8 * 2 * Math.PI;
    drej = -Math.sin(f) * .021; sx = 1 + .01 * Math.cos(2 * f); sy = 1 - .0175 * Math.cos(2 * f) + .0075;
  } else return false;
  ctx.save(); ctx.translate(cx, by + ty); ctx.rotate(drej); ctx.scale(sx, sy); ctx.translate(-cx, -by);
  return true;
}
function tegnTing(o, t) {
  if (o.f) { figur(o.f, o.x, o.y, t, o.s || 1); return; }
  const b = D.billeder[o.b];
  if (!ses(o.x - 160, o.y - 160, b[3] + 320, b[4] + 320)) return;
  const flyttet = o.id || o.vug ? vugOgHop(o, t) : false;
  billede(o.b, o.x, o.y);
  if (o.liv) tegnLiv(o.liv, t);
  if (flyttet) ctx.restore();
  if (o.id === 'tivoli') RUTSJ.forEach((r, n) => langs(RUTSJ_STI, 'rutsj' + n, t / 11 + n * .032, t));
}

/* ---------- Det, der kører, sejler og flyver ---------- */
const VOGNE = [{ r: 'ov', v: 1.7, p: 0 }, { r: 'ov', v: 1.4, p: .55 }, { r: 'ov', v: .7, p: .3 }, { r: 'ov', v: 1.1, p: .8 }, { r: 'ov', v: 1.9, p: .15 },
               { r: 'ns', v: 1.5, p: .2 }, { r: 'ns', v: .6, p: .7 }, { r: 'ns', v: 1.3, p: .45 }];
VOGNE.forEach(o => { const ov = o.r === 'ov'; o.a0 = (ov ? V.VEJ_OEST_VEST.i[0] : V.VEJ_NORD_SYD.j[0]) + .5; o.len = (ov ? V.VEJ_OEST_VEST.i[1] - .5 : 11.1) - o.a0; });
function vogne(retning, t) {
  VOGNE.forEach((o, n) => {
    if (o.r !== retning) return;
    const s = (o.p * 2 * o.len + o.v * t) % (2 * o.len), frem = s < o.len, a = frem ? o.a0 + s : o.a0 + 2 * o.len - s;
    // højrekørsel: mod øst i sydlig bane, mod syd i vestlig bane
    const [x, y] = retning === 'ov' ? P(a, frem ? 12.45 : 11.95) : P(frem ? 10.45 : 10.95, a);
    o.x = x; o.y = y;
    figur(`vogn${n}${retning === 'ov' ? 'i' : 'j'}${frem ? 'f' : 'b'}`, x, y, t);
  });
}
function tog(t) {
  const bn = V.BANEN, len = bn.i[1] - bn.i[0] + 8, a = bn.i[0] - 2 + (t * 1.6 + len * .42) % len;
  if (a < bn.i[0] + .4 || a > bn.i[1] - 1.6) return;   // væk i remisen ved banens ender
  const [x, y] = P(a, bn.j0 + .35);
  figur('tog', x, y, t);
}
// en lukket rute på skærmen: punkter og længder, så en figur kan følge den med næsen frem
const rute = punkter => { const p = punkter.map(q => P(q[0], q[1], q[2] || 0)); p.push(p[0]); const l = [0]; for (let n = 1; n < p.length; n++) l.push(l[n - 1] + Math.hypot(p[n][0] - p[n - 1][0], p[n][1] - p[n - 1][1])); return { p, l }; };
function langs(r, navn, omgang, t, medDrej = true) {
  const s = ((omgang % 1) + 1) % 1 * r.l[r.l.length - 1];
  let n = 1; while (r.l[n] < s) n++;
  const a = r.p[n - 1], b = r.p[n], u = (s - r.l[n - 1]) / (r.l[n] - r.l[n - 1] || 1);
  figur(navn, a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u, t, 1, medDrej ? Math.atan2(b[1] - a[1], b[0] - a[0]) : 0);
}
const RACER_STI = rute(V.racerbane(.75, 2.85)), RUTSJ_STI = rute(V.RUTSJEBANE.rundt), SEJL_STI = rute(V.SEJLRUTE), FLY_STI = rute(V.FLYRUTE.map(([i, j]) => [i, j, 6]));
const RACERE = [0, 1, 2, 3], RUTSJ = [0, 1, 2];
const SKYER = [[-900, -420, 1.6, 0], [300, -560, 1.3, 0], [900, 60, 1.5, 0], [-300, 340, 1.4, 1], [-1250, 180, 1.2, 1], [1200, -330, 1.1, 1]];
const blidt = f => f < .5 ? 2 * f * f : 1 - (-2 * f + 2) ** 2 / 2;
const frem_tilbage = (t, sek) => { const f = t / sek % 2; return f < 1 ? f : 2 - f; };
function himmel(t) {
  for (const [x, y, s, bag] of SKYER) {
    const dx = (frem_tilbage(t + (bag ? 40 : 0), bag ? 120 : 90) - .5) * 1000 * (bag ? -1 : 1);
    figur('skygge', x + dx + 60 * s, y + 330 * s, t, s); figur('sky', x + dx, y, t, s);
  }
  const f = blidt(frem_tilbage(t + 10, 80));
  figur('ballon', -520 + (f < .5 ? 1400 * f : 700 + 1600 * (f - .5)), -330 + (f < .5 ? -120 * f : -60 + 360 * (f - .5)), t);
  langs(FLY_STI, 'fly', t / 95 + .2, t);
}

/* ---------- Mærker over steder med spil, og boblen ved tryk ---------- */
const bobler = [];
function maerker(t) {
  const s = Math.max(1, (egnNu ? 15 : 7) / (20 * k / dpr));    // mindst 30 punkter på skærmen inde på en egn; små på oversigten, hvor et tryk zoomer ind
  for (const id in SPIL) {
    const o = D.steder[id]; if (!o) continue;
    figur('spil', o.top[0], o.top[1] + 30 + (roligt ? 0 : -5 + 5 * Math.cos(t / 1.1 * 2 * Math.PI)) * s, t, s);
  }
  for (let n = bobler.length - 1; n >= 0; n--) {
    const b = bobler[n], f = (t - b.t0) / 1.3;
    if (f >= 1) { bobler.splice(n, 1); continue; }
    const ty = f < .35 ? 20 - 50 * f / .35 : f < .55 ? -30 - 4 * (f - .35) / .2 : -34 - 26 * (f - .55) / .45;
    const sk = (f < .35 ? 1.15 * f / .35 : f < .55 ? 1.15 - .15 * (f - .35) / .2 : 1 - .1 * (f - .55) / .45) * s;
    ctx.save(); ctx.globalAlpha = f < .85 ? 1 : 1 - (f - .85) / .15; ctx.translate(b.x, b.y + ty * s - 30 * sk); ctx.scale(sk, sk);
    ctx.beginPath(); ctx.arc(0, 0, 30, 0, 7); ctx.fillStyle = b.farve; ctx.fill(); ctx.lineWidth = 5; ctx.strokeStyle = '#fff'; ctx.stroke();
    const i = D.figurer['ikon-' + b.ikon]; if (i) billede(i.b, i.x, i.y);
    ctx.restore();
  }
}

/* ---------- Et billede af det hele ---------- */
let tid = 0, sidst = 0, venter = false, fokus = null;
function skift() { if (!venter) { venter = true; requestAnimationFrame(tegn); } }
function tegn(nu) {
  venter = false;
  if (!roligt) { tid += Math.min(.1, (nu - (sidst || nu)) / 1000); sidst = nu; }
  let stille = true;
  if (flyvning) {
    const f = Math.min(1, (nu - flyvning.t0) / flyvning.ms), u = blidt(f);
    vb = flyvning.fra.map((v, n) => v + (flyvning.til[n] - v) * u); klem();
    if (f >= 1) flyvning = null;
    stille = false;
  }
  if (traek && traek.flyttet) stille = false;
  k = canvas.width / vb[2];
  niv = niveau(k);
  ctx.setTransform(1, 0, 0, 1, 0, 0);
  ctx.fillStyle = VAND; ctx.fillRect(0, 0, canvas.width, canvas.height);
  const sammeUdsnit = skarp.gyldig && skarp.vb.every((v, n) => Math.abs(v - vb[n]) < .01);
  if (stille && !sammeUdsnit) tegnSkarp();
  if (stille || sammeUdsnit) ctx.drawImage(skarp.c, 0, 0);
  ctx.setTransform(k, 0, 0, k, -vb[0] * k, -vb[1] * k);
  if (!(stille || sammeUdsnit)) ctx.drawImage(grov, HELE[0], HELE[1], HELE[2], HELE[3]);
  if (niv >= 0) {
    const t = tid;
    langs(SEJL_STI, 'sejlbaad', t / 70, t, false);
    RACERE.forEach(n => langs(RACER_STI, 'racer' + n, t / (9 + n * 1.3) + n * .23, t));
    LAG[0].forEach(o => tegnTing(o, t)); LAG[1].forEach(o => tegnTing(o, t));
    vogne('ns', t);
    LAG[2].forEach(o => tegnTing(o, t));
    vogne('ov', t);
    LAG[3].forEach(o => tegnTing(o, t));
    tog(t);
    LAG[4].forEach(o => tegnTing(o, t));
    maerker(t);
    himmel(t);
    if (fokus && D.steder[fokus]) {
      const o = TING[fokus], b = D.billeder[o.b];
      ctx.strokeStyle = '#fff'; ctx.lineWidth = 4 / k * dpr; ctx.setLineDash([8, 6]); ctx.strokeRect(o.x, o.y, b[3], b[4]); ctx.setLineDash([]);
    }
    document.documentElement.dataset.kort = 'klar';
  }
  if (!roligt || flyvning || bobler.length || Object.keys(hop).some(id => tid - hop[id] < .75)) skift();
  if (roligt && (bobler.length || flyvning)) tid += 1 / 60;
}

/* ---------- Tryk ---------- */
const tilKort = (cx, cy) => { const r = canvas.getBoundingClientRect(); return [vb[0] + (cx - r.left) / r.width * vb[2], vb[1] + (cy - r.top) / r.height * vb[3]]; };
const tilSkaerm = (x, y) => { const r = canvas.getBoundingClientRect(); return [r.left + (x - vb[0]) / vb[2] * r.width, r.top + (y - vb[1]) / vb[3] * r.height]; };
function egnVed(x, y) {
  const [i, j] = V.tilIso(x, y);
  if (V.paaLand(i, j)) return V.EGNE.find(e => e.id === V.egn(i, j));
  let bedst = null, afstand = 1.3;
  V.EGNE.forEach(e => { const q = Math.hypot(i - e.midt[0], j - e.midt[1]) / e.r; if (q < afstand) { afstand = q; bedst = e; } });
  return bedst;
}
// er der farve i billedet netop dér? (så et tryk mellem to huse ikke rammer det forreste hus' tomme hjørne)
const proeve = document.createElement('canvas'); proeve.width = proeve.height = 1;
const proeveCtx = proeve.getContext('2d', { willReadFrequently: true });
function farvet(o, x, y) {
  const n = ark.findIndex(a => a.klar); if (n < 0) return true;
  const [side, ax, ay] = D.billeder[o.b], px = NIVEAUER[n][1];
  proeveCtx.clearRect(0, 0, 1, 1);
  proeveCtx.drawImage(ark[n].billeder[side], (ax + x - o.x) * px - 1.5, (ay + y - o.y) * px - 1.5, 3, 3, 0, 0, 1, 1);
  return proeveCtx.getImageData(0, 0, 1, 1).data[3] > 20;
}
function stedVed(x, y) {
  const [i, j] = V.tilIso(x, y), steder = D.ting.filter(o => o.id);
  for (let n = steder.length - 1; n >= 0; n--) {
    const o = steder[n], b = D.billeder[o.b];
    if (x >= o.x && x <= o.x + b[3] && y >= o.y && y <= o.y + b[4] && farvet(o, x, y)) return o.id;
  }
  // ellers det nærmeste sted lige ved fingeren, eller stedets flade (racerbanen, havnen)
  const luft = 26 / (k / dpr);
  let bedst = null, afstand = 1e9;
  for (const o of steder) {
    const b = D.billeder[o.b], dx = Math.max(o.x - x, 0, x - o.x - b[3]), dy = Math.max(o.y - y, 0, y - o.y - b[4]), d = Math.hypot(dx, dy);
    if (d < luft && d < afstand) { afstand = d; bedst = o.id; }
  }
  if (bedst) return bedst;
  const flade = V.STEDER.find(s => s.felt && i >= s.felt[0] && i <= s.felt[2] && j >= s.felt[1] && j <= s.felt[3]);
  return flade ? flade.id : null;
}
function tryk(id) {
  const s = STED[id], o = D.steder[id];
  hop[id] = tid;
  bobler.push({ x: o.top[0], y: o.top[1], t0: tid, farve: s.farve, ikon: s.ikon });
  document.documentElement.dataset.kortBoble = id;
  setTimeout(() => { if (document.documentElement.dataset.kortBoble === id) delete document.documentElement.dataset.kortBoble; }, 1400);
  skift();
  const spil = SPIL[id];
  if (spil) setTimeout(() => location.assign(spil.url), 450);
}
let traek = null;
canvas.addEventListener('pointerdown', e => { traek = { x: e.clientX, y: e.clientY, vx: vb[0], vy: vb[1], flyttet: false }; canvas.setPointerCapture(e.pointerId); });
canvas.addEventListener('pointermove', e => {
  if (!traek) return;
  const dx = e.clientX - traek.x, dy = e.clientY - traek.y;
  if (!traek.flyttet && Math.hypot(dx, dy) < 10) return;
  traek.flyttet = true; flyvning = null;
  const s = vb[2] / canvas.clientWidth; vb[0] = traek.vx - dx * s; vb[1] = traek.vy - dy * s; klem(); skift();
});
const slip = e => {
  const d = traek; traek = null; skift();
  if (!d || d.flyttet || e.type === 'pointercancel') return;
  const [x, y] = tilKort(e.clientX, e.clientY);
  if (!egnNu) { const eg = egnVed(x, y); if (eg) vis(eg); return; }
  const id = stedVed(x, y);
  if (id) { tryk(id); return; }
  const eg = egnVed(x, y);
  if (eg && eg !== egnNu) vis(eg);
};
canvas.addEventListener('pointerup', slip); canvas.addEventListener('pointercancel', slip);
const ud = document.getElementById('kort-ud');
if (ud) ud.addEventListener('click', () => vis(null));

/* ---------- Stederne som rigtige links og knapper (skærmlæser, tastatur og tests); de ses ikke ---------- */
const liste = document.getElementById('kort-steder');
if (liste) {
  V.STEDER.forEach(s => {
    const spil = SPIL[s.id], el = document.createElement(spil ? 'a' : 'button');
    if (spil) el.href = spil.url; else el.type = 'button';
    el.dataset.id = s.id; el.textContent = spil ? spil.navn : s.navn;
    el.addEventListener('focus', () => { fokus = s.id; const e = V.EGNE.find(q => q.id === V.egn(...s.iso)) || egnVed(...P(...s.iso)); if (e && e !== egnNu) vis(e); else skift(); });
    el.addEventListener('blur', () => { fokus = null; skift(); });
    el.addEventListener('click', e => { e.preventDefault(); tryk(s.id); });
    const li = document.createElement('li'); li.appendChild(el); liste.appendChild(li);
  });
}

/* ---------- Start ---------- */
addEventListener('resize', passSkaerm);
tegnGrov();
let start = null;
try { const nav = performance.getEntriesByType('navigation')[0]; if (nav && nav.type === 'back_forward') start = V.EGNE.find(e => e.id === sessionStorage.getItem('stjaer:kort-egn')) || null; } catch { /* uden lager */ }
egnNu = start;
document.documentElement.classList.toggle('kort-zoomet', !!egnNu);
passSkaerm();

// til tests og fejlsøgning: hvor et sted er på skærmen, hvilken egn der ses, og hvor vognene er
window.stjaerKort = {
  punkt(id) { const o = TING[id], b = D.billeder[o.b]; const [x, y] = tilSkaerm(o.x + b[3] / 2, o.y + b[4] * .6); return { x, y }; },
  egn: () => egnNu ? egnNu.id : null,
  egnPunkt(id) { const e = V.EGNE.find(q => q.id === id); const [x, y] = tilSkaerm(...P(e.midt[0], e.midt[1])); return { x, y }; },
  vis: (id, straks = true) => vis(V.EGNE.find(e => e.id === id) || null, straks),
  vogne: () => VOGNE.map(o => `${Math.round(o.x)},${Math.round(o.y)}`).join('|'),
  flyver: () => !!flyvning,
  tid: s => { tid = s; skift(); },
};
})();

/* Forsidens kort over Stjær på et canvas. Ingen afhængigheder, intet byggetrin.
   verden.js kender øen, egnene og stederne. kort-data.js og billedarkene i /kort/ er tegnet på forhånd af tools/kort/tegn.mjs.
   Her tegnes grunden (græs, veje, bane) som streger, tingene som billeder, og alt det, der bevæger sig.
   Spillene står som store ikoner oven på kortet (ikoner.js).
   Først ses hele øen. Et tryk zoomer ind på egnen; dér åbner et tryk på et ikon spillet. To fingre kniber kortet større og mindre. */
(() => {
'use strict';
const V = window.StjaerVerden, D = window.StjaerKortData, canvas = document.getElementById('kort');
if (!V || !D || !canvas || !canvas.getContext) return;
const skaerm = canvas.getContext('2d');
let ctx = skaerm;   // det, der tegnes på lige nu: skærmen eller lageret
const { P, T } = V;
document.documentElement.classList.add('har-kort');

/* Spillene kommer fra konfigurationen (FrontPage:Games) som links i #spil: sted -> navn og adresse.
   Med data-laast står spillet bag et hegn og kan ikke åbnes. Det bruger iPad-appen til spil, den ikke har endnu. */
const SPIL = {};
document.querySelectorAll('#spil a[data-sted]').forEach(a => { SPIL[a.dataset.sted] = { navn: a.textContent.trim(), url: a.href, laast: a.dataset.laast !== undefined }; });
const STED = {};
V.STEDER.forEach(s => { STED[s.id] = s; });
const roligt = matchMedia('(prefers-reduced-motion:reduce)').matches;
// Kortet siger kun, hvad der skete. Lyden laves af lyd.js på hjemmesiden og af appen selv.
const lydLog = [];
const lyd = navn => { lydLog.push(navn); if (lydLog.length > 20) lydLog.shift(); try { if (window.stjaerKortLyd) window.stjaerKortLyd(navn); } catch { /* lyden må aldrig standse kortet */ } };

/* ---------- Billedark i tre størrelser: det mindste, der er skarpt nok, hentes først ---------- */
const NIVEAUER = [['lille', .5], ['mellem', 1], ['stor', 2]];
const ark = NIVEAUER.map(() => ({ billeder: [], klar: false, bedt: false }));
// Siden nævner arkenes adresser (med fingeraftryk, så de kan gemmes for altid), og de små ark hentes allerede, mens siden læses.
const ARK_URL = {};
const IKON_URL = {};
document.querySelectorAll('link[data-kort-ikon]').forEach(l => { IKON_URL[l.dataset.kortIkon] = l.href; });
document.querySelectorAll('link[data-kort-ark]').forEach(l => { (ARK_URL[l.dataset.kortArk] = ARK_URL[l.dataset.kortArk] || [])[+l.dataset.n] = l.href; });
function hent(n) {
  const a = ark[n];
  if (a.bedt) return;
  a.bedt = true;
  let mangler = D.ark;
  for (let k = 0; k < D.ark; k++) {
    const img = new Image();
    // Et stort ark pakkes ud og lægges klar til grafikkortet, før det tegnes første gang. Skete det midt i en flyvning, gav det et hak
    // på over 150 ms, første gang man zoomede ind.
    const klar = () => { if (--mangler === 0) { a.klar = true; skift(); } };
    img.onload = () => {
      if (window.createImageBitmap) createImageBitmap(img).then(b => { a.billeder[k] = b; klar(); }, klar);
      else if (img.decode) img.decode().then(klar, klar); else klar();
    };
    img.onerror = () => { a.bedt = false; };
    img.src = (ARK_URL[NIVEAUER[n][0]] || [])[k] || `/kort/ark-${k}-${NIVEAUER[n][0]}.webp?v=${D.v}`;
    a.billeder.push(img);
  }
}
// det bedste hentede ark til den zoom, der tegnes i (px = skærmpixels pr. enhed på kortet)
const niveauFor = px => { const n = NIVEAUER.findIndex(([, s]) => s >= px * .8); return n < 0 ? NIVEAUER.length - 1 : n; };
function niveau(px) {
  const oenske = niveauFor(px);
  // det mindste ark hentes først, så kortet ses hurtigt; det skarpe hentes bagefter
  hent(0);
  if (ark[0].klar) hent(oenske);
  // og når der er ro, det ark, en egn skal bruge, så det første tryk lander på et skarpt kort
  if (ark[oenske].klar && !niveau.forud) { niveau.forud = true; setTimeout(() => hent(niveauFor(canvas.width / Math.min(...V.EGNE.map(e => maal(e)[2])))), 1500); }
  for (let n = oenske; n < ark.length; n++) if (ark[n].klar) return n;
  for (let n = oenske - 1; n >= 0; n--) if (ark[n].klar) return n;
  return -1;
}

const ikoner = window.StjaerIkoner({ data: D.ikoner, version: D.v, adresser: IKON_URL, roligt, skift: () => skift(),
  aabne: Object.keys(SPIL).filter(id => !SPIL[id].laast), laaste: Object.keys(SPIL).filter(id => SPIL[id].laast) });

/* ---------- Udsnit: vb = [x, y, bredde, højde] i kortets enheder ---------- */
const HELE = [-1610, -860, 3050, 2170];
let vb = HELE.slice(), egnNu = null, flyvning = null, bredde = 1, hoejde = 1, dpr = 1, k = 1;
const glid = { paa: false, vx: 0, vy: 0, sidst: 0 };   // farten, kortet har, når fingeren slipper
const maal = e => {
  const a = innerWidth / innerHeight;
  if (!e) { const [bx, by, bw, bh] = HELE, vw = Math.max(bh * a, bw), vh = vw / a; return [bx + (bw - vw) / 2, by + (bh - vh) / 2, vw, vh]; }
  const [x, y] = P(e.midt[0], e.midt[1], 1), vw = Math.max(e.r * 56 * a, e.r * 92 * (a >= 1 ? 1 : .7)), vh = vw / a;
  return [x - vw / 2, y - vh / 2, vw, vh];
};
// bloed: mens en finger trækker, giver kanten efter, så kortet ikke står stille som en mur
function klemt(u, bloed) {
  const [bx, by, bw, bh] = HELE;
  const en = (v, a, b) => !bloed ? Math.min(Math.max(v, a), b) : v < a ? a - (a - v) * .35 : v > b ? b + (v - b) * .35 : v;
  const mx = bx + (bw - u[2]) / 2, my = by + (bh - u[3]) / 2;
  return [u[2] >= bw ? en(u[0], mx, mx) : en(u[0], bx, bx + bw - u[2]), u[3] >= bh ? en(u[1], my, my) : en(u[1], by, by + bh - u[3]), u[2], u[3]];
}
function klem(bloed) { vb = klemt(vb, bloed); }
function saetEgn(e) {
  egnNu = e || null;
  document.documentElement.classList.toggle('kort-zoomet', !!egnNu);
  try { if (egnNu) sessionStorage.setItem('stjaer:kort-egn', egnNu.id); else sessionStorage.removeItem('stjaer:kort-egn'); } catch { /* uden lager */ }
}
// flyt udsnittet lige nok til, at hele ikonet kan ses
function medIkon(u, id) {
  const [x, y, w, h] = ikoner.kasse(id), luft = 30;
  u[0] = w + 2 * luft > u[2] ? x + w / 2 - u[2] / 2 : Math.max(Math.min(u[0], x - luft), x + w + luft - u[2]);
  u[1] = Math.max(Math.min(u[1], y - luft), y + h + luft - u[3]);
  return u;
}
function vis(e, straks, id) {
  saetEgn(e);
  const til = maal(egnNu);
  if (id && egnNu) medIkon(til, id);
  glid.paa = false;
  // slug: et tryk, mens kortet flyver, gør ingenting. Børn trykker tit to gange, og det andet tryk ramte før et ikon og åbnede et spil
  if (straks || roligt) { flyvning = null; vb = til; klem(); } else { flyvning = { fra: vb.slice(), til: klemt(til), t0: performance.now(), ms: 650, slug: true }; lyd(egnNu ? 'ind' : 'ud'); }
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
// Fliserne samles til rækker pr. farve i flisemål (i, j), så grunden kan tegnes med få, enkle firkanter under en skæv transform.
const FLISER = (() => {
  const farver = new Map(), land = new Path2D(), klintOest = new Path2D(), klintSyd = new Path2D();
  const firkant = (p, a) => { p.moveTo(...P(a[0][0], a[0][1], a[0][2])); for (let n = 1; n < a.length; n++) p.lineTo(...P(a[n][0], a[n][1], a[n][2])); p.closePath(); };
  const farve = (a, b) => {
    const e = V.egn(a + .5, b + .5);
    if ((e === 'havn' || (e === 'station' && a > 4) || (e === 'land' && b > 17)) && b > 8 && kyst(a, b, 2)) return '#f4e1a1';
    return e === 'bjerg' && kyst(a, b, 1) ? '#a9c27a' : EGNSFARVE[e];
  };
  for (let b = V.KANT.j0; b <= V.KANT.j1; b++) {
    let fra = 0, nu = null;
    for (let a = V.KANT.i0; a <= V.KANT.i1 + 1; a++) {
      const c = a <= V.KANT.i1 && V.land(a, b) ? farve(a, b) : null;
      if (c !== nu) {
        // en anelse overlap, så der ikke ses sprækker mellem rækkerne
        if (nu) { if (!farver.has(nu)) farver.set(nu, new Path2D()); farver.get(nu).rect(fra - .02, b - .02, a - fra + .04, 1.04); land.rect(fra, b, a - fra, 1); }
        fra = a; nu = c;
      }
      if (!c) continue;
      if (!V.land(a + 1, b)) firkant(klintOest, [[a + 1, b, 0], [a + 1, b + 1, 0], [a + 1, b + 1, -.6], [a + 1, b, -.6]]);
      if (!V.land(a, b + 1)) firkant(klintSyd, [[a, b + 1, 0], [a + 1, b + 1, 0], [a + 1, b + 1, -.6], [a, b + 1, -.6]]);
    }
  }
  // skaktern: et mønster på 2 x 2 fliser
  const m = document.createElement('canvas'); m.width = m.height = 2;
  const mc = m.getContext('2d'); mc.fillStyle = 'rgba(0,0,0,.05)'; mc.fillRect(1, 0, 1, 1); mc.fillRect(0, 1, 1, 1);
  return { farver, land, tern: m, klintOest, klintSyd };
})();
const ISO = [V.C * T, .5 * T, -V.C * T, .5 * T, -2 * V.C * T, T];   // fra flisemål (i, j) til kortets enheder, som P(i, j)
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
  c.save(); c.transform(...ISO);
  FLISER.farver.forEach((p, farve) => { c.fillStyle = farve; c.fill(p); });
  c.imageSmoothingEnabled = false; c.fillStyle = c.createPattern(FLISER.tern, 'repeat'); c.fill(FLISER.land);
  c.restore();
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
// Lageret er sit eget canvas lige under kortets, så browseren lægger de to sammen, og kun det levende skal tegnes i hvert billede.
const grov = document.createElement('canvas'), skarp = { c: document.createElement('canvas'), vb: [], gyldig: false, niv: -1 };
skarp.c.className = 'kort kort-lager'; skarp.c.setAttribute('aria-hidden', 'true');
canvas.parentNode.insertBefore(skarp.c, canvas);
let grovKlar = false, grovMedTing = false, skarpMs = 0;
const bund = { c: document.createElement('canvas'), vb: [] };   // grunden i det udsnit, der ses: tegnes kun om, når udsnittet skifter
const GROV_PX = .5;
// Den grove ø har også alle faste ting med, når de små ark er hentet. Så skal der kun tegnes ét billede og det levende, mens kortet flytter sig.
function tegnGrov() {
  grov.width = HELE[2] * GROV_PX; grov.height = HELE[3] * GROV_PX;
  const c = grov.getContext('2d');
  c.setTransform(GROV_PX, 0, 0, GROV_PX, -HELE[0] * GROV_PX, -HELE[1] * GROV_PX);
  tegnGrund(c);
  if (ark[0].klar) {
    const foer = [vb, niv];
    vb = HELE; niv = 0; ctx = c;
    LAG.forEach(lag => lag.forEach(o => { if (!o.loes) tegnTing(o, 0, 1); }));
    ctx = skaerm; [vb, niv] = foer;
    grovMedTing = true;
  }
  grovKlar = true;
}
const grovMangler = () => !grovKlar || (!grovMedTing && ark[0].klar);
function tegnSkarp() {
  const t0 = performance.now();
  skarp.c.width = canvas.width; skarp.c.height = canvas.height;
  if (bund.c.width !== canvas.width || bund.c.height !== canvas.height || bund.vb.some((v, n) => Math.abs(v - vb[n]) >= .01) || !bund.vb.length) {
    bund.c.width = canvas.width; bund.c.height = canvas.height;
    const b = bund.c.getContext('2d', { alpha: false });
    b.fillStyle = VAND; b.fillRect(0, 0, bund.c.width, bund.c.height);
    b.setTransform(k, 0, 0, k, -vb[0] * k, -vb[1] * k);
    tegnGrund(b);
    bund.vb = vb.slice();
  }
  const c = skarp.c.getContext('2d', { alpha: false });
  c.setTransform(1, 0, 0, 1, 0, 0); c.drawImage(bund.c, 0, 0);
  c.setTransform(k, 0, 0, k, -vb[0] * k, -vb[1] * k);
  // alle faste billeder tegnes med i lageret, undtagen de løse ting
  if (niv >= 0) { ctx = c; LAG.forEach(lag => lag.forEach(o => { if (!o.loes && !hopper(o)) tegnTing(o, 0, 1); })); ctx = skaerm; }
  skarp.vb = vb.slice(); skarp.gyldig = true; skarp.niv = niv; skarp.hop = hopNu;
  skarpMs = performance.now() - t0;
}

/* ---------- Ting og figurer fra billedarkene ---------- */
let niv = -1;
function billede(b, x, y, s = 1) {
  const [side, ax, ay, w, h] = D.billeder[b], px = NIVEAUER[niv][1];
  ctx.drawImage(ark[niv].billeder[side], ax * px, ay * px, w * px, h * px, x, y, w * s, h * s);
}
const ses = (x, y, w, h) => x < vb[0] + vb[2] && x + w > vb[0] && y < vb[1] + vb[3] && y + h > vb[1];
// et tryk på en lille levende ting: hvor langt den er i sit svar, 0..1, og 1 når der intet svar er
const pirket = (l, t, sek) => l.s0 === undefined || t < l.s0 ? 1 : Math.min(1, (t - l.s0) / sek);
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
    } else if (D.billeder[l.b][3] * k < 5 && D.billeder[l.b][4] * k < 5) {
      // for småt til at ses, når hele øen er på skærmen
    } else if (l.t === 'spin') {
      const r = D.billeder[l.b][3] / 2;
      ctx.save(); ctx.translate(x, y); ctx.rotate(t / l.sek * 2 * Math.PI); billede(l.b, -r, -r); ctx.restore();
    } else if (l.t === 'blink') {
      ctx.globalAlpha = (t + l.k * .37) % 1.2 < .6 ? 1 : .2; billede(l.b, x, y); ctx.globalAlpha = 1;
    } else if (l.t === 'tw') {
      ctx.globalAlpha = .625 + .375 * Math.cos((t + l.k * .25) / 3 * 2 * Math.PI); billede(l.b, x, y); ctx.globalAlpha = 1;
    } else if (l.t === 'hop') {
      const f = (t * 1.3 + l.k * .37) % 3, p = pirket(l, t, .6);      // to små hop, så en pause. Et tryk giver ét stort
      billede(l.b, x, y - (p < 1 ? Math.sin(p * Math.PI) * 20 : f < 1 ? Math.abs(Math.sin(f * 2 * Math.PI)) * 7 : 0));
    } else if (l.t === 'vip') {
      const b = D.billeder[l.b], p = pirket(l, t, .9);
      const v = p < 1 ? Math.sin(p * 6 * Math.PI) * .32 * (1 - p) : Math.sin((t + l.k) / 2.4 * 2 * Math.PI) * .09;
      ctx.save(); ctx.translate(x + b[3] / 2, y + b[4]); ctx.rotate(v); billede(l.b, -b[3] / 2, -b[4]); ctx.restore();
    } else if (l.t === 'spring') {
      // springer i en bue op af vandet og ned igen, og er væk imellem
      const p = pirket(l, t, 1.35), f = p < 1 ? .55 + p * .45 : (t / 3 + l.k * .47) % 1;
      if (f < .55) continue;
      const u = (f - .55) / .45, b = D.billeder[l.b];
      ctx.save(); ctx.globalAlpha = Math.min(1, u / .12, (1 - u) / .1);
      ctx.translate(x + b[3] / 2 + 32 * u - 16, y + b[4] / 2 + 8 - Math.sin(u * Math.PI) * 30); ctx.rotate(-.6 + 1.5 * u); billede(l.b, -b[3] / 2, -b[4] / 2);
      ctx.restore();
    } else if (l.t === 'glid') {
      // glider frem og tilbage og vender næsen efter retningen
      const v = (t + l.k * 1.7) / 8 * 2 * Math.PI, b = D.billeder[l.b];
      ctx.save(); ctx.translate(x + b[3] / 2 + Math.sin(v) * 30, y); ctx.scale(Math.cos(v) < 0 ? -1 : 1, 1); billede(l.b, -b[3] / 2, 0); ctx.restore();
    } else if (l.t === 'sprut') {
      // vokser op fra bunden og falder sammen igen, med pause imellem
      const p = pirket(l, t, 1.5), f = p < 1 ? .5 + p * .5 : (t / 3.4 + l.k * .3) % 1;
      if (f < .5) continue;
      const b = D.billeder[l.b], s = Math.sin((f - .5) / .5 * Math.PI);
      ctx.save(); ctx.translate(x + b[3] / 2, y + b[4]); ctx.scale(.7 + .3 * s, s); billede(l.b, -b[3] / 2, -b[4]); ctx.restore();
    } else if (l.t === 'stig') {
      // stiger til vejrs og forsvinder, som noder fra en scene
      const f = (t / 2.6 + l.k * .5) % 1;
      ctx.globalAlpha = f < .2 ? f / .2 : 1 - (f - .2) / .8; billede(l.b, x + 10 * f, y - 44 * f); ctx.globalAlpha = 1;
    } else if (l.t === 'vaj') {
      const s = .9 + .1 * Math.cos((t + l.k * .3) / 1.6 * 2 * Math.PI);
      ctx.save(); ctx.translate(x, y); ctx.scale(s, 1); billede(l.b, 0, 0); ctx.restore();
    }
  }
}
// del: 0 = det hele, 1 = kun det faste billede (til lageret), 2 = kun det levende oven på lageret
function figur(navn, x, y, t, s = 1, drej = 0, del = 0) {
  const f = D.figurer[navn], b = D.billeder[f.b];
  if (del === 2 && !f.liv) return;
  if (!ses(x + (f.x - 40) * s, y + (f.y - 90) * s, (b[3] + 80) * s, (b[4] + 110) * s)) return;
  if (drej || s !== 1) {
    ctx.save(); ctx.translate(x, y); ctx.rotate(drej); ctx.scale(s, s); if (del !== 2) billede(f.b, f.x, f.y); if (f.liv && del !== 1) tegnLiv(f.liv, t); ctx.restore();
  } else { if (del !== 2) billede(f.b, x + f.x, y + f.y); if (f.liv && del !== 1) tegnLiv(f.liv, t, x, y); }
}
const LAG = [[], [], [], [], []];
D.ting.forEach((o, n) => { o.n = n; LAG[o.l].push(o); });
const TING = {};   // sted -> ting
D.ting.forEach(o => { if (o.id) TING[o.id] = o; });
const hop = {};    // sted -> tidspunkt for trykket (til hoppet)
const hopper = o => o.id && hop[o.id] !== undefined && tid - hop[o.id] < .75;
// et sted hopper, når man trykker på det, og skibet vugger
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
  else return false;
  ctx.save(); ctx.translate(cx, by + ty); ctx.rotate(drej); ctx.scale(sx, sy); ctx.translate(-cx, -by);
  return true;
}
function tegnTing(o, t, del = 0) {
  if (o.f) { figur(o.f, o.x, o.y, t, o.s || 1, 0, del); return; }
  if (del === 2 && !o.liv && o.id !== 'tivoli') return;
  const b = D.billeder[o.b];
  if (!ses(o.x - 160, o.y - 160, b[3] + 320, b[4] + 320)) return;
  const flyttet = del === 0 && (o.id || o.vug) ? vugOgHop(o, t) : false;
  if (del !== 2) billede(o.b, o.x, o.y);
  if (o.liv && del !== 1) tegnLiv(o.liv, t);
  if (flyttet) ctx.restore();
  if (o.id === 'tivoli' && del !== 1) RUTSJ.forEach((r, n) => langs(RUTSJ_STI, 'rutsj' + n, t / 11 + n * .032, t));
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
/* ---------- Figurer fra spillene, der går rundt. Et tryk får dem til at svare; der er intet at vinde eller tabe ---------- */
const VANDRERE = [
  { f: 'vbamse', r: 'ov', fra: [V.VEJ_OEST_VEST.i[0] + 3, 12.95], til: [8.6, 12.95], sek: 52, gor: 'hop', fase: 0 },
  { f: 'vtrold', r: 'ov', fra: [13, 11.45], til: [V.VEJ_OEST_VEST.i[1] - 4, 11.45], sek: 47, gor: 'gem', fase: 11 },
  { f: 'vbella', r: 'ns', fra: [11.45, V.VEJ_NORD_SYD.j[0] + 1.5], til: [11.45, 10.4], sek: 38, gor: 'snur', fase: 5 },
  // bæveren går på stranden vest for legepladsen, så den ikke står bag Brætspils ikon
  { f: 'vbaever', r: 'top', fra: [9.2, 28.4], til: [13, 28.4], sek: 34, gor: 'vink', fase: 19 },
].filter(o => D.figurer[o.f]);
function vandrere(retning, t) {
  for (const o of VANDRERE) {
    if (o.r !== retning) continue;
    const u = frem_tilbage(t + o.fase, o.sek), frem = (t + o.fase) / o.sek % 2 < 1;
    const [x, y] = P(o.fra[0] + (o.til[0] - o.fra[0]) * u, o.fra[1] + (o.til[1] - o.fra[1]) * u);
    o.x = x; o.y = y;
    if (!ses(x - 60, y - 130, 120, 160)) continue;
    const f = D.figurer[o.f], p = o.pirk === undefined || t < o.pirk ? 1 : Math.min(1, (t - o.pirk) / .75);
    let ty = 0, sx = 1, sy = 1, drej = 0;
    if (p < 1) {
      if (o.gor === 'hop') { const q = Math.sin(p * Math.PI); ty = -34 * q; sx = p < .15 ? 1 + 1.3 * p : 1 - .1 * q; sy = p < .15 ? 1 - 1.6 * p : 1 + .14 * q; }
      else if (o.gor === 'snur') { ty = -22 * Math.sin(p * Math.PI); drej = p * 2 * Math.PI; }
      else if (o.gor === 'gem') sy = p < .25 ? 1 - 3.5 * p : p < .62 ? .12 : p < .8 ? .12 + 5.7 * (p - .62) : 1.15 - .75 * (p - .8);
      else drej = Math.sin(p * 4 * Math.PI) * .26;
    } else if (!roligt) { const g = t * 7 + o.fase; ty = -Math.abs(Math.sin(g)) * 3; drej = Math.sin(g) * .05; }
    ctx.fillStyle = 'rgba(0,0,0,.14)'; ctx.beginPath(); ctx.ellipse(x, y, 22, 9, 0, 0, 7); ctx.fill();
    const hoejde = D.billeder[f.b][4] + f.y;   // drej om midten, når den slår en kolbøtte
    ctx.save(); ctx.translate(x, y + ty);
    if (o.gor === 'snur' && p < 1) { ctx.translate(0, -hoejde / 2 - 30); ctx.rotate(drej); ctx.translate(0, hoejde / 2 + 30); } else ctx.rotate(drej);
    ctx.scale(sx * (frem ? 1 : -1), sy); billede(f.b, f.x, f.y); ctx.restore();
  }
}
// Fingeren skal ramme figuren selv. På hele øen på en telefon er den lille, og dér må den ikke sluge alle tryk omkring sig
const vandrerVed = (x, y) => { const r = Math.min(90, Math.max(36, 34 / (k / dpr))); return VANDRERE.find(o => o.x !== undefined && Math.hypot(x - o.x, y - o.y + 44) < r) || null; };
function pirk(o) { o.pirk = tid; lyd('boing'); skift(); }
// en lille levende ting lige ved fingeren: delfinen springer, kragen hopper
const KAN_PIRKES = { hop: 1, vip: 1, spring: 1, sprut: 1 };
function pirkTing(x, y) {
  let bedst = null, afstand = Math.max(26, 30 / (k / dpr));
  for (const o of D.ting) if (o.liv) for (const l of o.liv) {
    if (!KAN_PIRKES[l.t]) continue;
    const b = D.billeder[l.b], d = Math.hypot(x - l.x - b[3] / 2, y - l.y - b[4] / 2);
    if (d < afstand) { afstand = d; bedst = l; }
  }
  if (!bedst) return false;
  bedst.s0 = tid; lyd('pip'); skift();
  return true;
}

const RACER_STI = rute(V.racerbane(.75, 2.85)), RUTSJ_STI = rute(V.RUTSJEBANE.rundt), SEJL_STI = rute(V.SEJLRUTE), FLY_STI = rute(V.FLYRUTE.map(([i, j]) => [i, j, 6]));
const RACERE = [0, 1, 2, 3], RUTSJ = [0, 1, 2];

/* ---------- Lageret: det meste står stille og gemmes i ét billede ----------
   Grunden og alle faste billeder tegnes én gang i lageret (tegnSkarp), når kortet står stille. I hvert billede tegnes så kun
   lageret, det levende oven på (røg, flag, hjul, dyr, der hopper) og det, der kører. Ting, der står foran en vej, en bane eller
   en rute i et senere lag, kan ikke ligge i lageret, for vognene skal køre bag dem: de er «løse» og tegnes hver gang, og det
   samme gør ting, der står foran en løs ting. Skibet, der vugger, og et sted, der hopper, er også løse. */
{
  const fig = navn => { const f = D.figurer[navn], b = D.billeder[f.b]; return [f.x, f.y, b[3], b[4]]; };
  const kasse = o => { if (!o.f) { const b = D.billeder[o.b]; return [o.x, o.y, b[3], b[4]]; } const [x, y, w, h] = fig(o.f), s = o.s || 1; return [o.x + x * s, o.y + y * s, w * s, h * s]; };
  const samlet = (a, b) => { const x = Math.min(a[0], b[0]), y = Math.min(a[1], b[1]); return [x, y, Math.max(a[0] + a[2], b[0] + b[2]) - x, Math.max(a[1] + a[3], b[1] + b[3]) - y]; };
  const rammer = (a, b) => a[0] < b[0] + b[2] && a[0] + a[2] > b[0] && a[1] < b[1] + b[3] && a[1] + a[3] > b[1];
  // hvor der kører noget: [første lag, der tegnes efter det, kasse]
  const spor = [];
  const langsSpor = (lag, punkter, [fx, fy, fw, fh], drejer) => {
    const r = drejer ? Math.hypot(fw, fh) / 2 + 4 : 0;
    for (let n = 1; n < punkter.length; n++) {
      const a = punkter[n - 1], b = punkter[n], trin = Math.max(1, Math.ceil(Math.hypot(b[0] - a[0], b[1] - a[1]) / 30));
      for (let q = 0; q <= trin; q++) { const x = a[0] + (b[0] - a[0]) * q / trin, y = a[1] + (b[1] - a[1]) * q / trin; spor.push([lag, drejer ? [x - r, y - r, 2 * r, 2 * r] : [x + fx - 4, y + fy - 4, fw + 8, fh + 8]]); }
    }
  };
  const vognKasse = retning => VOGNE.map((o, n) => o.r === retning ? n : -1).filter(n => n >= 0)
    .flatMap(n => ['f', 'b'].map(d => fig(`vogn${n}${retning === 'ov' ? 'i' : 'j'}${d}`))).reduce(samlet);
  langsSpor(0, RACER_STI.p, fig('racer0'), true);
  langsSpor(0, SEJL_STI.p, fig('sejlbaad'), false);
  { const o = VOGNE.find(q => q.r === 'ns'), k = vognKasse('ns'); [10.45, 10.95].forEach(i => langsSpor(2, [P(i, o.a0), P(i, o.a0 + o.len)], k, false)); }
  { const o = VOGNE.find(q => q.r === 'ov'), k = vognKasse('ov'); [12.45, 11.95].forEach(j => langsSpor(3, [P(o.a0, j), P(o.a0 + o.len, j)], k, false)); }
  { const bn = V.BANEN; langsSpor(4, [P(bn.i[0], bn.j0 + .35), P(bn.i[1], bn.j0 + .35)], fig('tog'), false); }
  VANDRERE.forEach(o => { const [x, y, w, h] = fig(o.f); langsSpor(o.r === 'ov' ? 3 : o.r === 'ns' ? 2 : 5, [P(...o.fra), P(...o.til)], [x - 8, y - 40, w + 16, h + 48], false); });
  const foran = [];   // kasserne om de løse ting, der allerede er tegnet
  LAG.forEach((lag, l) => lag.forEach(o => {
    const k = kasse(o);
    o.loes = !!o.vug || spor.some(([fra, q]) => l >= fra && rammer(q, k)) || foran.some(q => rammer(q, k));
    if (o.loes) foran.push(o.vug ? [k[0] - 30, k[1] - 30, k[2] + 60, k[3] + 60] : k);
  }));
}
// det, der skal tegnes i hvert billede oven på lageret: løse ting, steder (de kan hoppe) og ting med liv
const LEV = LAG.map(lag => lag.filter(o => o.loes || o.id || o.liv || (o.f && D.figurer[o.f].liv)));
let hopNu = '';   // de steder, der hopper lige nu og derfor ikke er med i lageret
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

/* ---------- Den gule knap over spil uden ikon, og boblen ved tryk på et sted uden ikon ---------- */
const bobler = [];
function maerker(t) {
  const s = Math.max(1, (egnNu ? 15 : 7) / (20 * k / dpr));    // mindst 30 punkter på skærmen inde på en egn
  // et spil på et sted, der ikke har fået et ikon endnu, viser en gul knap over huset
  for (const id in SPIL) {
    const o = D.steder[id]; if (!o || ikoner.har(id) || SPIL[id].laast) continue;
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

/* ---------- Svar på et tryk ved siden af: en ring og tre stjerner på land, to ringe i vandet ---------- */
const svar = [];
function nytSvar(x, y) {
  const land = V.paaLand(...V.tilIso(x, y));
  svar.push({ x, y, t0: performance.now(), land });
  lyd(land ? 'pling' : 'plask'); skift();
}
function tegnSvar(nu) {
  const p = dpr / k;   // kortets enheder pr. punkt på skærmen
  for (let n = svar.length - 1; n >= 0; n--) {
    const s = svar[n], f = roligt ? .4 : (nu - s.t0) / 800;
    if (f >= 1 || nu - s.t0 > 800) { svar.splice(n, 1); continue; }
    const ring = g => { if (g <= 0 || g >= 1) return; ctx.globalAlpha = 1 - g; ctx.lineWidth = 3.5 * p; ctx.strokeStyle = '#fff'; ctx.beginPath(); ctx.arc(s.x, s.y, (10 + 34 * g) * p, 0, 7); ctx.stroke(); };
    ring(f);
    if (!s.land) ring(f - .22);
    else for (let q = 0; q < 3; q++) {
      const v = -Math.PI / 2 + q * 2.094, d = (14 + 30 * f) * p, r = 8 * (1 - .4 * f) * p, cx = s.x + Math.cos(v) * d, cy = s.y + Math.sin(v) * d;
      ctx.globalAlpha = 1 - f * f; ctx.beginPath();
      for (let h = 0; h < 10; h++) { const a = -Math.PI / 2 + h * Math.PI / 5 + f * 1.2, l = h % 2 ? r * .45 : r; ctx.lineTo(cx + Math.cos(a) * l, cy + Math.sin(a) * l); }
      ctx.closePath(); ctx.fillStyle = '#ffd43b'; ctx.fill(); ctx.lineWidth = 1.2 * p; ctx.strokeStyle = '#fff'; ctx.stroke();
    }
    ctx.globalAlpha = 1;
  }
}

/* ---------- Egnen under fingeren lyser, og dens ikoner løfter sig, så barnet ser, hvad trykket gør ---------- */
let nedEgn = null;
function saetNedEgn(e) {
  if ((nedEgn && nedEgn.e) === e) return;
  nedEgn = e ? { e, t0: performance.now() } : null;
  ikoner.loeft(e ? Object.keys(SPIL).filter(id => ikoner.har(id) && egnFor(id) === e) : []);
  skift();
}
function tegnNedEgn(nu) {
  if (!nedEgn) return;
  const [x, y] = P(nedEgn.e.midt[0], nedEgn.e.midt[1]), f = roligt ? 1 : Math.min(1, (nu - nedEgn.t0) / 90), rx = nedEgn.e.r * 25;
  ctx.fillStyle = `rgba(255,255,255,${(.15 * f).toFixed(3)})`;
  for (const g of [1, .76, .52]) { ctx.beginPath(); ctx.ellipse(x, y, rx * g, rx * g * .6, 0, 0, 7); ctx.fill(); }
}

/* ---------- Ind i spillet: en lys cirkel vokser ud fra ikonet og fylder skærmen, og ikonet går ind på midten ---------- */
let ind = null;   // { id, t0, ms, ud }
function aabn(id, url, vent) {
  lyd('aabn');
  if (roligt) { setTimeout(() => location.assign(url), vent); return; }
  const denne = ind = { id, t0: performance.now() + vent, ms: 320, ud: false };
  setTimeout(() => location.assign(url), vent + 320);
  // Kommer spillet ikke, fx uden net, må kortet ikke blive stående dækket og tavst. I appen står uret stille, mens spillet er åbent
  setTimeout(() => { if (ind === denne) hjem(); }, vent + 320 + 4000);
  skift();
}
// barnet er kommet tilbage fra spillet: cirklen trækker sig sammen igen
function hjem() {
  if (!ind) return;
  if (roligt) ind = null; else ind = { id: ind.id, t0: performance.now(), ms: 280, ud: true };
  roert = performance.now(); skift();
}
function tegnInd(nu) {
  if (!ind) return;
  let f = Math.min(1, Math.max(0, (nu - ind.t0) / ind.ms));
  if (ind.ud) { f = 1 - f; if (f <= 0) { ind = null; return; } }
  if (f <= 0) return;
  const [mx, my] = ikoner.midte(ind.id), sx = (mx - vb[0]) * k, sy = (my - vb[1]) * k, u = blidt(f);
  const fuld = Math.hypot(Math.max(sx, canvas.width - sx), Math.max(sy, canvas.height - sy)) + 2;
  ctx.setTransform(1, 0, 0, 1, 0, 0);
  ctx.fillStyle = '#fff7e0'; ctx.beginPath(); ctx.arc(sx, sy, 95 * k + (fuld - 95 * k) * f * f, 0, 7); ctx.fill();
  const cx = sx + (canvas.width / 2 - sx) * u, cy = sy + (canvas.height / 2 - sy) * u, s = k * (1 + .3 * u);
  ctx.setTransform(s, 0, 0, s, cx - mx * s, cy - my * s);
  ikoner.tegnEn(ctx, ind.id, s);
}
addEventListener('pageshow', e => { if (e && e.persisted) hjem(); });

/* ---------- Et billede af det hele ---------- */
let tid = 0, sidst = 0, venter = false, fokus = null, roert = performance.now();   // roert: sidste gang en finger rørte kortet
function skift() { if (!venter) { venter = true; requestAnimationFrame(tegn); } }
// På en langsom maskine tegnes hvert andet billede, når kortet står stille: 30 i sekundet er nok til røg, flag og biler.
// Det afgøres af, hvor længe de første billeder er om at blive tegnet og vist (fra billedet begynder, til browseren er færdig med det).
let maalt = 0, tungt = 0, halv = false, springOver = false;
function tegn(nu) {
  venter = false;
  if (halv && !flyvning && !fingre.size && !(traek && traek.flyttet) && (springOver = !springOver)) { skift(); return; }
  if (!halv && maalt < 60 && document.documentElement.dataset.kort === 'klar') {
    const t0 = performance.now();
    setTimeout(() => { maalt++; tungt += performance.now() - t0; if (maalt === 60 && tungt / 60 > 9) halv = true; }, 0);
  }
  if (!roligt) { tid += Math.min(.1, (nu - (sidst || nu)) / 1000); sidst = nu; }
  let stille = true;
  if (flyvning) {
    const f = Math.min(1, (nu - flyvning.t0) / flyvning.ms), u = blidt(f);
    // Bredden ændres lige meget i forhold til sig selv hele vejen, og stedet følger bredden, så kortet flyver direkte derhen. Udsnittet klemmes ikke
    // undervejs: så længe hele øen er smallere end skærmen, ville det blive holdt på midten og først flytte sig til sidst
    const { fra, til } = flyvning, b = fra[2] * (til[2] / fra[2]) ** u, del = til[2] === fra[2] ? u : (b - fra[2]) / (til[2] - fra[2]);
    vb = f < 1 ? fra.map((v, n) => v + (til[n] - v) * del) : til.slice();
    if (f >= 1) flyvning = null;
    stille = false;
  }
  if (traek && traek.flyttet) stille = false;
  if (glid.paa) {
    // farten klinger ud, og kortet standser ved kanten
    const dt = Math.min(32, nu - glid.sidst), foer = vb;
    glid.sidst = nu;
    vb = klemt([vb[0] + glid.vx * dt, vb[1] + glid.vy * dt, vb[2], vb[3]]);
    const daemp = Math.pow(.94, dt / 16);
    glid.vx = vb[0] === foer[0] && glid.vx ? 0 : glid.vx * daemp; glid.vy = vb[1] === foer[1] && glid.vy ? 0 : glid.vy * daemp;
    if (Math.hypot(glid.vx, glid.vy) * k < .03) glid.paa = false;
    stille = false;
  }
  k = canvas.width / vb[2];
  niv = niveau(k);
  hopNu = Object.keys(hop).filter(id => tid - hop[id] < .75).join();
  const sammeUdsnit = skarp.gyldig && skarp.niv === niv && skarp.hop === hopNu && skarp.vb.every((v, n) => Math.abs(v - vb[n]) < .01);
  if (stille && !sammeUdsnit) tegnSkarp();
  // Kun det løse og det levende tegnes hver gang. Resten kommer fra lageret, når kortet står stille. Flytter kortet sig, kommer det fra
  // den grove ø, og oven på den det skarpe udsnit fra før, dér hvor det stadig dækker og ikke er grovere end øen.
  const lagret = stille || sammeUdsnit, ting = LEV;
  const en = (o, t) => tegnTing(o, t, o.loes || hopper(o) ? 0 : 2);
  ctx.setTransform(1, 0, 0, 1, 0, 0);
  if (lagret) ctx.clearRect(0, 0, canvas.width, canvas.height);   // lageret ses igennem
  else { ctx.fillStyle = VAND; ctx.fillRect(0, 0, canvas.width, canvas.height); }
  ctx.setTransform(k, 0, 0, k, -vb[0] * k, -vb[1] * k);
  if (!lagret) {
    if (grovMangler()) tegnGrov();
    ctx.drawImage(grov, HELE[0], HELE[1], HELE[2], HELE[3]);
    if (skarp.gyldig && skarp.c.width / skarp.vb[2] > GROV_PX * 1.2) ctx.drawImage(skarp.c, skarp.vb[0], skarp.vb[1], skarp.vb[2], skarp.vb[3]);
  }
  if (niv >= 0) {
    const t = tid;
    langs(SEJL_STI, 'sejlbaad', t / 70, t, false);
    RACERE.forEach(n => langs(RACER_STI, 'racer' + n, t / (9 + n * 1.3) + n * .23, t));
    ting[0].forEach(o => en(o, t)); ting[1].forEach(o => en(o, t));
    vogne('ns', t); vandrere('ns', t);
    ting[2].forEach(o => en(o, t));
    vogne('ov', t); vandrere('ov', t);
    ting[3].forEach(o => en(o, t));
    tog(t);
    ting[4].forEach(o => en(o, t));
    vandrere('top', t);
    maerker(t);
    tegnSvar(nu);
    himmel(t);
    tegnNedEgn(nu);
    // spillene ligger øverst, så hverken huse, biler eller skyer dækker dem
    // Har ingen rørt skærmen i ni sekunder, gør det næste ikon mere ud af sig
    if (ikoner.tegn(ctx, vb, k, dpr, performance.now(), stille && !fingre.size && !ind, nu - roert > 9000)) roert = nu;
    if (egnNu) for (const id in SPIL) if (!SPIL[id].laast && ikoner.har(id)) { const [x, y] = ikoner.midte(id); figur('spil', x + 88, y + 62, t, 24 / 25 * Math.max(1, 15 / (20 * k / dpr))); }
    if (fokus && D.steder[fokus]) {
      ctx.strokeStyle = '#fff'; ctx.lineWidth = 4 / k * dpr; ctx.setLineDash([8, 6]); ctx.strokeRect(...stedKasse(fokus)); ctx.setLineDash([]);
    }
    if (document.documentElement.dataset.kort !== 'klar') {
      document.documentElement.dataset.kort = 'klar';
      // den grove grund til når kortet flytter sig laves, når der er ro
      (window.requestIdleCallback || (f => setTimeout(f, 600)))(() => { if (grovMangler()) tegnGrov(); });
    }
  }
  if (niv >= 0) tegnInd(nu);
  if (!roligt || flyvning || bobler.length || svar.length || ind || ikoner.levende() || Object.keys(hop).some(id => tid - hop[id] < .75)) skift();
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
const ikonVed = (x, y) => ikoner.ramt(x, y, k / dpr);
// et sted fylder sit ikon, eller sit hus, når der ikke er noget spil
const stedKasse = id => { if (ikoner.har(id)) return ikoner.kasse(id); const o = TING[id], b = D.billeder[o.b]; return [o.x, o.y, b[3], b[4]]; };
function stedVed(x, y) {
  const ikon = ikonVed(x, y);
  if (ikon) return ikon;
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
  // Står et ikon lige så tæt på fingeren, gælder det. Ellers åbnede et tryk ved siden af et låst ikon spillet i huset bagved
  if (bedst) return ikoner.ramt(x, y, k / dpr, luft) || bedst;
  const flade = V.STEDER.find(s => s.felt && i >= s.felt[0] && i <= s.felt[2] && j >= s.felt[1] && j <= s.felt[3]);
  return flade ? flade.id : null;
}
function tryk(id) {
  const s = STED[id], o = D.steder[id], spil = SPIL[id];
  document.documentElement.dataset.kortBoble = id;
  setTimeout(() => { if (document.documentElement.dataset.kortBoble === id) delete document.documentElement.dataset.kortBoble; }, 1400);
  if (ikoner.har(id)) {
    if (!ikoner.sted(id).ned) ikoner.ned(id);   // tastatur, eller et tryk på huset bag ikonet
    const vent = ikoner.slip(id);
    if (spil.laast) { ikoner.vink(id); lyd('laast'); } else aabn(id, spil.url, vent);
    return;
  }
  hop[id] = tid;
  bobler.push({ x: o.top[0], y: o.top[1], t0: tid, farve: s.farve, ikon: s.ikon });
  skift();
  lyd(spil && !spil.laast ? 'aabn' : 'pip');
  if (spil && !spil.laast) setTimeout(() => location.assign(spil.url), 450);
}
// zoom ind på stedets egn, og flyt udsnittet, så stedet er midt på skærmen (tastatur, skærmlæser og tests)
function seSted(id) {
  const [x, y, w, h] = stedKasse(id);
  vis(egnFor(id), true);
  vb[0] = x + w / 2 - vb[2] / 2; vb[1] = y + h / 2 - vb[3] / 2; klem(); skift();
}
const egnFor = id => { const iso = ikoner.har(id) ? V.tilIso(ikoner.sted(id).x, ikoner.sted(id).y) : STED[id].iso; return V.EGNE.find(q => q.id === V.egn(...iso)) || V.EGNE[0]; };
let traek = null, nedPaa = null;   // nedPaa: det ikon, fingeren holder nede
const slipIkon = () => { if (nedPaa) ikoner.slip(nedPaa); nedPaa = null; };
const fingre = new Map();   // de fingre, der er nede: id -> [x, y]
const nytTraek = ([x, y], flyttet) => ({ x, y, vx: vb[0], vy: vb[1], flyttet, lx: x, ly: y, lt: performance.now(), fx: 0, fy: 0 });
// midten mellem de to første fingre og afstanden mellem dem
const knibNu = () => { const [a, b] = [...fingre.values()]; return [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2, Math.max(30, Math.hypot(a[0] - b[0], a[1] - b[1]))]; };
function nytKnib() {
  const [x, y, d] = knibNu();
  flyvning = null;
  slipIkon(); saetNedEgn(null);
  traek = { flyttet: true, knib: { d, b: vb[2], punkt: tilKort(x, y) } };
}
// stedet mellem fingrene bliver mellem fingrene, mens kortet bliver større og mindre
function knib({ d, b, punkt }) {
  const [x, y, nu] = knibNu(), r = canvas.getBoundingClientRect(), hele = maal(null)[2];
  const taettest = Math.min(...V.EGNE.map(e => maal(e)[2])) / 1.6;
  vb[2] = Math.min(hele, Math.max(taettest, b * d / nu)); vb[3] = vb[2] * r.height / r.width;
  vb[0] = punkt[0] - (x - r.left) / r.width * vb[2]; vb[1] = punkt[1] - (y - r.top) / r.height * vb[3];
  klem();
  const e = vb[2] > hele * .85 ? null : egnVed(vb[0] + vb[2] / 2, vb[1] + vb[3] / 2) || egnNu || V.EGNE[0];
  if (e !== egnNu) saetEgn(e);
  skift();
}
canvas.addEventListener('pointerdown', e => {
  roert = performance.now();
  // Sluges, mens kortet flyver, og mens et spil åbner. På vej hjem fra spillet gælder et tryk igen med det samme
  if ((flyvning && flyvning.slug) || (ind && !ind.ud)) return;
  if (e.isPrimary) fingre.clear();
  fingre.set(e.pointerId, [e.clientX, e.clientY]);
  try { canvas.setPointerCapture(e.pointerId); } catch { /* fingeren er allerede væk */ }
  glid.paa = false;
  if (fingre.size === 1) {
    if (flyvning) { flyvning = null; klem(); }
    traek = nytTraek([e.clientX, e.clientY], false);
    slipIkon();
    const m = tilKort(e.clientX, e.clientY);
    nedPaa = ikonVed(...m);
    // en figur svarer i det samme, fingeren rammer, og så sker der ikke mere ved det tryk. Et spil går dog forud, når figuren står foran det
    const figur = nedPaa ? null : vandrerVed(...m);
    if (figur) { traek.leg = true; pirk(figur); return; }
    if (nedPaa) { ikoner.ned(nedPaa); lyd('ned'); }
    // på hele øen zoomer et tryk ind på egnen, også når fingeren rammer et ikon
    if (!egnNu) saetNedEgn(nedPaa ? egnFor(nedPaa) : egnVed(...m));
  }
  else if (fingre.size === 2) nytKnib();
});
canvas.addEventListener('pointermove', e => {
  if (!traek || !fingre.has(e.pointerId)) return;
  fingre.set(e.pointerId, [e.clientX, e.clientY]);
  if (traek.knib) { knib(traek.knib); return; }
  const dx = e.clientX - traek.x, dy = e.clientY - traek.y;
  if (!traek.flyttet && Math.hypot(dx, dy) < 10) return;
  traek.flyttet = true; flyvning = null; slipIkon(); saetNedEgn(null);
  // fingerens fart i punkter pr. ms, jævnet lidt ud
  const nu = performance.now(), dt = Math.max(1, nu - traek.lt);
  traek.fx = .6 * traek.fx + .4 * (e.clientX - traek.lx) / dt; traek.fy = .6 * traek.fy + .4 * (e.clientY - traek.ly) / dt;
  traek.lx = e.clientX; traek.ly = e.clientY; traek.lt = nu;
  const s = vb[2] / canvas.clientWidth; vb[0] = traek.vx - dx * s; vb[1] = traek.vy - dy * s; klem(true); skift();
});
// fingeren slipper kortet efter et træk: fjedr tilbage fra kanten, eller lad kortet glide videre
function slipTraek(d) {
  const inde = klemt(vb);
  if (inde[0] !== vb[0] || inde[1] !== vb[1]) { flyvning = roligt ? null : { fra: vb.slice(), til: inde, t0: performance.now(), ms: 280 }; if (roligt) vb = inde; return; }
  const s = vb[2] / canvas.clientWidth;
  if (roligt || performance.now() - d.lt > 90 || Math.hypot(d.fx, d.fy) < .08) return;
  glid.paa = true; glid.vx = -d.fx * s; glid.vy = -d.fy * s; glid.sidst = performance.now();
}
const slip = e => {
  if (!fingre.delete(e.pointerId)) return;
  if (traek && traek.knib) {   // et knib er aldrig et tryk: resten af fingrene kniber eller trækker videre
    if (fingre.size > 1) nytKnib(); else if (fingre.size) traek = nytTraek([...fingre.values()][0], true); else traek = null;
    if (!egnNu) vis(null); else skift();
    return;
  }
  const d = traek, ikon = nedPaa; traek = null; slipIkon(); saetNedEgn(null); skift();
  if (!d || d.leg) return;
  if (d.flyttet || e.type === 'pointercancel') { slipTraek(d); skift(); return; }
  const [x, y] = tilKort(e.clientX, e.clientY);
  if (!egnNu) { const eg = ikon ? egnFor(ikon) : egnVed(x, y); if (eg) vis(eg, false, ikon); else nytSvar(x, y); return; }
  const id = ikon || stedVed(x, y);
  if (id) { tryk(id); return; }
  if (pirkTing(x, y)) return;
  const eg = egnVed(x, y);
  if (eg && eg !== egnNu) { vis(eg); return; }
  nytSvar(x, y);
};
canvas.addEventListener('pointerup', slip); canvas.addEventListener('pointercancel', slip);
const ud = document.getElementById('kort-ud');
if (ud) ud.addEventListener('click', () => vis(null));

/* ---------- Stederne som rigtige links og knapper (skærmlæser, tastatur og tests); de ses ikke ---------- */
const liste = document.getElementById('kort-steder');
if (liste) {
  V.STEDER.forEach(s => {
    const spil = SPIL[s.id], el = document.createElement(spil && !spil.laast ? 'a' : 'button');
    if (spil && !spil.laast) el.href = spil.url; else el.type = 'button';
    el.dataset.id = s.id; el.textContent = spil ? spil.navn + (spil.laast ? ' (ikke åbent endnu)' : '') : s.navn;
    el.addEventListener('focus', () => { fokus = s.id; seSted(s.id); });
    el.addEventListener('blur', () => { fokus = null; skift(); });
    el.addEventListener('click', e => { e.preventDefault(); tryk(s.id); });
    const li = document.createElement('li'); li.appendChild(el); liste.appendChild(li);
  });
}

/* ---------- Start ---------- */
addEventListener('resize', passSkaerm);
let start = null;
try { const nav = performance.getEntriesByType('navigation')[0]; if (nav && nav.type === 'back_forward') start = V.EGNE.find(e => e.id === sessionStorage.getItem('stjaer:kort-egn')) || null; } catch { /* uden lager */ }
egnNu = start;
document.documentElement.classList.toggle('kort-zoomet', !!egnNu);
passSkaerm();

// til tests og fejlsøgning: hvor et sted er på skærmen, hvilken egn der ses, og hvor vognene er
window.stjaerKort = {
  punkt(id) { const [x, y] = ikoner.har(id) ? ikoner.midte(id) : (([a, b, w, h]) => [a + w / 2, b + h * .6])(stedKasse(id)), [sx, sy] = tilSkaerm(x, y); return { x: sx, y: sy }; },
  ikoner: () => ikoner.status(),
  egn: () => egnNu ? egnNu.id : null,
  udsnit: () => vb.slice(),
  egnPunkt(id) { const e = V.EGNE.find(q => q.id === id); const [x, y] = tilSkaerm(...P(e.midt[0], e.midt[1])); return { x, y }; },
  vis: (id, straks = true) => vis(V.EGNE.find(e => e.id === id) || null, straks),
  vogne: () => VOGNE.map(o => `${Math.round(o.x)},${Math.round(o.y)}`).join('|'),
  flyver: () => !!flyvning,
  halv: () => halv,
  skarpMs: () => skarpMs,
  hjem,
  lyde: () => lydLog.slice(),
  svar: () => svar.length,
  aabner: () => !!ind,
  glider: () => glid.paa,
  nedEgn: () => nedEgn ? nedEgn.e.id : null,
  stedVed: (x, y) => stedVed(...tilKort(x, y)),
  figurer: () => VANDRERE.map(o => { const [x, y] = tilSkaerm(o.x || 0, (o.y || 0) - 44); return { id: o.f, x, y, svarer: o.pirk !== undefined && tid - o.pirk < .75 }; }),
  stille: ms => { roert -= ms; },
  skaerm(i, j) { const [x, y] = tilSkaerm(...P(i, j)); return { x, y }; },
  lager: () => ({ ting: D.ting.length, loese: D.ting.filter(o => o.loes).length, levende: LEV.reduce((a, l) => a + l.length, 0) }),
  seSted,
  tid: s => { tid = s; skift(); },
};
})();

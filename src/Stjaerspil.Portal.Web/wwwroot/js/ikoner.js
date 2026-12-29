/* Spillenes ikoner på forsidens kort: tegner dem, bevæger dem og finder det, en finger rammer. Bruges af kort.js.
   Tegningerne og deres bevægelser ligger i kort-data.js og /kort/ikon-*.webp, tegnet på forhånd af tools/kort/ikoner.js.
   Finger nede: ikonet skifter til sin egen stilling med det samme, for et tryk varer kun brøkdele af et sekund.
   Af sig selv: ét åbent spil ad gangen viser, hvad man laver i det, og alle åbne ånder en anelse, så øen aldrig står helt stille.
   Har ingen rørt skærmen længe, gør det næste ikon mere ud af sig: det hopper, og en ring breder sig. Låste spil står i gråt bag et hegn. */
(() => {
'use strict';
const NED = 50, MINDST = 120, TILBAGE = 140, PAUSE = 2500;   // ms: ned i stillingen, vises mindst, fjedrer tilbage, mellem to animationer
const VINK = 1450, HOEJST_BAEVERE = 3;
// de steder, hvor bæveren helst arbejder, når spillet er låst
const BAEVERSTEDER = ['pizzeriaet', 'brandstationen', 'skolen', 'minen', 'fabrikken'];
const NIVEAUER = [['lille', .5], ['mellem', 1], ['stor', 2]];

// samme kurver som i CSS: cubic-bezier(x1, y1, x2, y2)
const kurve = (x1, y1, x2, y2) => f => {
  if (f <= 0 || f >= 1) return f <= 0 ? 0 : 1;
  let a = 0, b = 1, u = f;
  for (let n = 0; n < 18; n++) { const x = 3 * u * (1 - u) ** 2 * x1 + 3 * u * u * (1 - u) * x2 + u ** 3; if (x < f) a = u; else b = u; u = (a + b) / 2; }
  return 3 * u * (1 - u) ** 2 * y1 + 3 * u * u * (1 - u) * y2 + u ** 3;
};
const BLIDT = kurve(.42, 0, .58, 1), FJEDER = kurve(.3, 1.7, .5, 1), kurver = new Map();
const IRO = [0, 0, 0, 1, 1, 0];

window.StjaerIkoner = ({ data, version, adresser, aabne, laaste, roligt, skift }) => {
  const steder = data.steder, baevere = new Set(BAEVERSTEDER.filter(id => laaste.includes(id)).slice(0, HOEJST_BAEVERE));
  const alle = [...aabne.map(id => [id, false]), ...laaste.map(id => [id, true])].filter(([id]) => steder[id])
    .map(([id, laast]) => ({ id, laast, x: steder[id].x, y: steder[id].y, ned: 0, slip: 0, gor: 0, stor: false, l0: 0, lm: 0, lt: 0 })).sort((a, b) => a.y - b.y);
  alle.forEach((o, n) => { o.fase = n * 2.4; });
  const ved = {};
  alle.forEach(o => { ved[o.id] = o; });

  /* ---------- Ark: hvert ikon har sit eget, og det hentes først, når det skal ses ---------- */
  const ark = {};
  function hent(navn, n) {
    const a = ark[navn] || (ark[navn] = []);
    if (a[n]) return;
    const i = a[n] = { img: new Image(), klar: false };
    const klar = () => { i.klar = true; skift(); };
    // Billedet gøres klar ved siden af, så det ikke giver et hak, første gang det tegnes
    i.img.onload = () => {
      if (window.createImageBitmap) createImageBitmap(i.img).then(b => { i.img = b; klar(); }, klar);
      else if (i.img.decode) i.img.decode().then(klar, klar); else klar();
    };
    i.img.onerror = () => { i.fejl = (i.fejl || 0) + 1; if (i.fejl < 3) setTimeout(() => { a[n] = undefined; skift(); }, 2000); };
    const fil = `${navn}-${NIVEAUER[n][0]}`;
    i.img.src = adresser[fil] || `/kort/${fil}.webp?v=${version}`;
  }
  function vaelg(navn, px) {
    let n = NIVEAUER.findIndex(([, s]) => s >= px * .8);
    if (n < 0) n = NIVEAUER.length - 1;
    hent(navn, n);
    const a = ark[navn];
    if (a[n] && a[n].klar) return [a[n].img, NIVEAUER[n][1]];
    for (let q = NIVEAUER.length - 1; q >= 0; q--) if (a[q] && a[q].klar) return [a[q].img, NIVEAUER[q][1]];
    return null;
  }

  /* ---------- Tegning ---------- */
  function stempel(c, [img, px], [ax, ay, w, h, x, y]) { c.drawImage(img, ax * px, ay * px, w * px, h * px, x, y, w, h); }
  // to stillinger eller to tal blandet: u er 0..1, og lidt over, når det fjedrer
  const bland = (a, b, u) => a.map((v, n) => v + (b[n] - v) * u);
  function paaSpor(l, f, blid) {
    let n = 1;
    while (n < l.length - 1 && l[n][0] <= f) n++;
    const a = l[n - 1], b = l[n], u = b[0] > a[0] ? Math.min(1, Math.max(0, (f - a[0]) / (b[0] - a[0]))) : 1;
    return bland(a.slice(1), b.slice(1), blid(u));
  }
  const blidFor = b => { if (!b) return BLIDT; const k = b.join(); if (!kurver.has(k)) kurver.set(k, kurve(...b)); return kurver.get(k); };
  // lag 1 = de hvide kanter, lag 0 = selve tegningen. Kanterne først, så de aldrig går ind over en anden del
  function dele(c, a, r, t, lag, p, sek, alfa) {
    for (const d of t) {
      if (Array.isArray(d)) { stempel(c, a, r[d[lag]]); continue; }
      const hvil = d.h || IRO, synlig = d.s === 0 ? 0 : 1;
      let s = hvil, o = synlig;
      if (sek >= 0) {
        const f = Math.min(1, Math.max(0, (sek - (d.d || 0)) / d.m));
        if (d.g) s = paaSpor(d.g, f, blidFor(d.b));
        if (d.a) o = paaSpor(d.a, f, blidFor(d.b))[0];
      } else if (p) {
        if (d.n) s = bland(hvil, d.n, p);
        if (d.na !== undefined) o = synlig + (d.na - synlig) * Math.min(1, Math.max(0, p));
      }
      if (o <= .01 || !s[3] || !s[4]) continue;
      c.save();
      c.globalAlpha = alfa * o;
      if (s !== IRO) {
        c.translate(d.o[0] + s[0], d.o[1] + s[1]);
        if (s[2]) c.rotate(s[2] * Math.PI / 180);
        if (s[5]) c.transform(1, Math.tan(s[5] * Math.PI / 180), 0, 1, 0, 0);
        c.scale(s[3], s[4]);
        c.translate(-d.o[0], -d.o[1]);
      }
      dele(c, a, r, d.i, lag, p, sek, alfa * o);
      c.restore();
    }
  }
  // hvor langt ikonet er nede: 0 i hvile, 1 i stillingen
  function nede(o, nu) {
    if (!o.ned) return 0;
    if (!o.slip || nu < o.slip) { const f = Math.max(0, nu - o.ned) / NED; return roligt || f >= 1 ? 1 : 1 - (1 - f) ** 2; }
    const f = (nu - o.slip) / TILBAGE;
    if (roligt || f >= 1) { o.ned = o.slip = 0; return 0; }
    return 1 - FJEDER(f);
  }
  const varighed = t => Math.max(...t.map(d => Array.isArray(d) ? 0 : Math.max((d.d || 0) + d.m, varighed(d.i))));
  const stoerrelse = (o, p) => o.laast ? (240 * p < 80 ? .9 : .8) : 1;   // p = punkter på skærmen pr. enhed på kortet
  const synlige = vb => alle.filter(o => o.x > vb[0] + 40 && o.x < vb[0] + vb[2] - 40 && o.y > vb[1] + 80 && o.y < vb[1] + vb[3]);

  // hvor meget ikonet er løftet, fordi en finger hviler på dets egn: 0..1
  const loeftet = (o, nu) => roligt || !o.lt ? o.lm : o.l0 + (o.lm - o.l0) * Math.min(1, (nu - o.lt) / 90);
  let naeste = 0, tur = -1, levende = false;
  function kald(vb, nu, stor) {
    if (roligt) return false;
    if (!naeste) naeste = nu + PAUSE / 2;
    if (nu < naeste) return false;
    naeste = nu + PAUSE;
    const mulige = synlige(vb).filter(o => !o.laast && !o.ned);
    if (!mulige.length) return false;
    // ikke naboen hver gang: spring et stykke frem i rækken. Springet og antallet må ikke have en fælles faktor, for så vinker nogle aldrig
    const faelles = (a, b) => b ? faelles(b, a % b) : a;
    let spring = Math.max(1, Math.floor(mulige.length * .38));
    while (faelles(mulige.length, spring) > 1) spring++;
    tur = (tur + spring) % mulige.length;
    if (mulige[tur].id === kald.sidst) tur = (tur + 1) % mulige.length;
    kald.sidst = mulige[tur].id;
    mulige[tur].gor = nu; mulige[tur].stor = !!stor;
    return true;
  }

  function tegn(c, vb, k, dpr, nu, iRo, stor) {
    levende = false;
    let startet = false;
    if (iRo && !alle.some(o => o.ned)) startet = kald(vb, nu, stor); else naeste = nu + PAUSE;
    for (const o of alle) {
      // også uden for skærmen, ellers bliver et ikon, der trækkes væk, ved med at være nede
      const p = nede(o, nu), s = stoerrelse(o, k / dpr);
      if (o.x + 170 < vb[0] || o.x - 170 > vb[0] + vb[2] || o.y + 60 < vb[1] || o.y - 330 > vb[1] + vb[3]) continue;
      const d = steder[o.id][o.laast ? 'laast' : 'aaben'], a = vaelg((o.laast ? 'laast-' : 'ikon-') + o.id, k * s);
      let sek = -1;
      const laengde = o.laast ? VINK / 1000 : varighed(d.t);
      if (o.gor) { sek = Math.max(0, (nu - o.gor) / 1000); if (sek > laengde) { o.gor = 0; o.stor = false; sek = -1; } }
      if (p) sek = -1;
      const l = loeftet(o, nu);
      if (p || sek >= 0 || (l > 0 && l < 1) || (o.lt && nu - o.lt < 120)) levende = true;
      if (!a) continue;
      // i hvile ånder et åbent ikon; på sin store tur hopper det to gange
      const aand = roligt || o.laast ? 0 : Math.sin(nu / 3200 * 2 * Math.PI + o.fase);
      const hop = o.stor && sek >= 0 ? Math.abs(Math.sin(sek / laengde * 2 * Math.PI)) * 34 : 0;
      c.save();
      c.translate(o.x, o.y - (14 * l + hop) * s); c.scale(s * (1 + .05 * p + .08 * l + .012 * aand), s * (1 - .07 * p + .08 * l + .028 * aand)); c.translate(-120, -219);
      if (!o.laast && !p && sek < 0) stempel(c, a, d.r[d.hv]);
      else if (!o.laast) {
        if (d.sk !== undefined) stempel(c, a, d.r[d.sk]);
        dele(c, a, d.r, d.t, 1, p, sek, 1); dele(c, a, d.r, d.t, 0, p, sek, 1);
      } else {
        stempel(c, a, d.r[d.hv]);
        const f = sek >= 0 ? Math.min(1, sek / .2, (VINK / 1000 - sek) / .35) : Math.min(1, Math.max(0, p));
        if (f > 0) { c.globalAlpha = f; stempel(c, a, d.r[d.fl]); c.globalAlpha = 1; }
        const b = baevere.has(o.id) || f > 0 ? vaelg('baever', k * s) : null;
        if (b) {
          const alfa = baevere.has(o.id) ? 1 : f;
          c.globalAlpha = alfa;
          dele(c, b, data.baever.r, data.baever.t, 1, p, sek, alfa); dele(c, b, data.baever.r, data.baever.t, 0, p, sek, alfa);
          c.globalAlpha = 1;
        }
      }
      c.restore();
      if (o.stor && sek >= 0) {
        const f = Math.min(1, sek / 1.1);
        c.globalAlpha = 1 - f; c.lineWidth = 7; c.strokeStyle = '#fff'; c.beginPath(); c.arc(o.x, o.y - 105 * s, (70 + 120 * f) * s, 0, 7); c.stroke(); c.globalAlpha = 1;
      }
    }
    return startet;
  }
  // ét ikon i hvile, tegnet for sig: det, der åbner, ligger oven på alt andet
  function tegnEn(c, id, k) {
    const o = ved[id], d = steder[id].aaben, a = vaelg('ikon-' + id, k);
    if (!a) return;
    c.save(); c.translate(o.x - 120, o.y - 219); stempel(c, a, d.r[d.hv]); c.restore();
  }

  return {
    har: id => !!ved[id],
    sted: id => ved[id],
    tegn, tegnEn,
    // de ikoner, der skal løfte sig, fordi en finger hviler på deres egn
    loeft(ids) { const nu = performance.now(); for (const o of alle) { const m = ids.includes(o.id) ? 1 : 0; if (o.lm !== m) { o.l0 = loeftet(o, nu); o.lm = m; o.lt = nu; } } skift(); },
    levende: () => levende || alle.some(o => o.ned || o.gor),
    midte: id => [ved[id].x, ved[id].y - 105],
    kasse: id => [ved[id].x - 120, ved[id].y - 219, 240, 240],
    // Det ikon, fingeren rammer: mindst 64 punkter bredt, og det nærmeste, når to ligger tæt. luft: så langt ved siden af gælder også
    ramt(x, y, p, luft = 0) {
      let bedst = null, afstand = 1;
      for (const o of alle) {
        const s = stoerrelse(o, p), r = Math.max(100 * s, 32 / p) + luft, q = Math.max(Math.abs(x - o.x), Math.abs(y - o.y + 105 * s)) / r;
        if (q < afstand) { afstand = q; bedst = o.id; }
      }
      return bedst;
    },
    ned(id) { const o = ved[id]; o.gor = 0; o.slip = 0; o.ned = performance.now(); skift(); },
    // Løft fingeren. Svarer med, hvor mange ms stillingen stadig skal ses
    slip(id) { const o = ved[id], nu = performance.now(); if (!o.ned) return 0; if (!o.slip) o.slip = Math.max(nu, o.ned + MINDST); skift(); return Math.max(0, o.slip - nu); },
    vink(id) { if (!roligt) ved[id].gor = performance.now() + MINDST + TILBAGE; skift(); },
    status: () => alle.map(o => ({ id: o.id, laast: o.laast, ned: !!o.ned, gor: !!o.gor, stor: o.stor, loeftet: o.lm === 1 })),
  };
};
})();

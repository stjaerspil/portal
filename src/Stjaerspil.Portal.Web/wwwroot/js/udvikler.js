/* Developer mode på bykortet (games#295): en voksen taster en firecifret kode og kan så se og åbne spil under udvikling.
   Koden tjekkes på serveren. Fanen får en nøgle, der ligger i sessionStorage, så den forsvinder med fanen, og som fornyes ved hvert svar.
   Filen skal ligge før kort.js. */
(() => {
'use strict';
const NOEGLE = 'stjaer:udvikler', SPIL = 'stjaer:udvikler-spil', LIGE = 'stjaer:udvikler-lige', API = '/api/v1/developer', TIME = 3600000, DUG = 500;
const lager = (() => { try { return window.sessionStorage; } catch { return null; } })();
const knap = document.querySelector('[data-udvikler-knap]'), boks = document.getElementById('udvikler');
if (!lager || !knap || !boks) return;

/* Børn trykker tit to gange. Et usynligt lag tager det næste tryk, når noget er lukket eller siden er ny */
function slugTryk() {
  const dug = document.createElement('div');
  dug.className = 'udvikler-dug';
  document.body.append(dug);
  setTimeout(() => dug.remove(), DUG);
}
function glem() { for (const n of [NOEGLE, SPIL]) lager.removeItem(n); }
function igen() { lager.setItem(LIGE, '1'); location.reload(); }

if (lager.getItem(LIGE)) { lager.removeItem(LIGE); slugTryk(); }

/* ---------- Slået til: hent spillene, før kort.js læser listen ---------- */
const noegle = lager.getItem(NOEGLE);
if (noegle) {
  // Kaldet venter med vilje på svaret, så kortet kan være uden kendskab til developer mode. Det sker kun i developer mode
  const x = new XMLHttpRequest();
  let svar = 0;
  try { x.open('GET', API, false); x.setRequestHeader('X-Stjaer-Udvikler', noegle); x.send(); svar = x.status; } catch { /* uden net: kun de udgivne spil */ }
  if (svar === 200) {
    lager.setItem(NOEGLE, x.getResponseHeader('X-Stjaer-Udvikler') || noegle);
    const spil = JSON.parse(x.responseText).games, nav = document.getElementById('spil');
    const liste = nav.querySelector('ul') || nav.appendChild(document.createElement('ul'));
    for (const g of spil) {
      const a = document.createElement('a'), li = document.createElement('li');
      a.className = 'button'; a.href = g.url; a.dataset.sted = g.place; a.textContent = g.name;
      li.append(a); liste.append(li);
    }
    // Så /sdk/stjaer.js ved, hvilke spil der ikke må sende point
    lager.setItem(SPIL, JSON.stringify(spil.map(g => g.url)));
  } else if (svar === 401 || svar === 404) glem();
}

if (lager.getItem(NOEGLE)) {
  document.documentElement.dataset.udvikler = 'til';
  knap.hidden = true;
  const fra = document.createElement('button');
  fra.type = 'button'; fra.className = 'udvikler-til'; fra.dataset.testid = 'udvikler-fra';
  fra.innerHTML = '<span aria-hidden="true">🛠️</span> Developer mode <span aria-hidden="true">✕</span>';
  fra.setAttribute('aria-label', 'Slå developer mode fra');
  document.body.append(fra);

  let slut = false, sidst = Date.now();
  const luk = () => { if (slut) return; slut = true; glem(); igen(); };
  fra.addEventListener('click', () => {
    if (slut) return;
    fra.disabled = true;
    fetch(API, { method: 'DELETE', headers: { 'X-Stjaer-Udvikler': lager.getItem(NOEGLE) || noegle } }).catch(() => {}).then(luk);
  });
  window.stjaerUdviklerSlut = luk;   // serveren siger, at timen er gået (sdk/udvikler.js)
  // Har kortet ligget fremme i over en time, må det første tryk ikke åbne noget
  const forbi = () => Date.now() - sidst > TIME;
  for (const navn of ['pointerdown', 'keydown']) addEventListener(navn, e => {
    if (slut || forbi()) { e.stopImmediatePropagation(); e.preventDefault(); luk(); } else sidst = Date.now();
  }, { capture: true });
  setInterval(() => { if (forbi()) luk(); }, 30000);
  document.addEventListener('visibilitychange', () => { if (!document.hidden && forbi()) luk(); });
  // Kommer siden fra browserens lager efter et spil, kan timen være gået
  addEventListener('pageshow', e => { if (e.persisted) location.reload(); });
  const s = document.createElement('script');
  s.src = '/sdk/udvikler.js';
  document.head.append(s);
  return;
}

/* ---------- Slået fra: knappen i menuen og de fire cifre ---------- */
const prikker = boks.querySelector('[data-udvikler-prikker]'), besked = boks.querySelector('[data-udvikler-besked]');
let tastet = '', venter = false, aabnet = 0;
function vis(tekst = '') { [...prikker.children].forEach((p, n) => p.classList.toggle('fyldt', n < tastet.length)); besked.textContent = tekst; }
function tast(ciffer) {
  if (venter || tastet.length >= 4) return;
  tastet += ciffer; vis();
  if (tastet.length === 4) send();
}
async function send() {
  venter = true;
  let tekst = 'Ingen forbindelse. Prøv igen.';
  try {
    const r = await fetch(API, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ code: tastet }) });
    if (r.ok) { lager.setItem(NOEGLE, (await r.json()).key); igen(); return; }
    tekst = r.status === 429 ? 'For mange forsøg. Vent et kvarter.' : r.status === 403 ? 'Forkert kode.' : 'Det virker ikke lige nu.';
  } catch { /* uden net */ }
  venter = false; tastet = ''; vis(tekst);
}
knap.hidden = false;
knap.addEventListener('click', () => {
  document.getElementById('menu').open = false;
  tastet = ''; vis();
  boks.showModal();
  aabnet = Date.now();
});
boks.addEventListener('click', e => {
  const b = e.target.closest('button');
  if (!b || Date.now() - aabnet < DUG) return;   // det andet tryk på menupunktet må ikke taste noget
  if (b.dataset.ciffer) tast(b.dataset.ciffer);
  else if (b.dataset.udviklerSlet !== undefined) { if (!venter) { tastet = tastet.slice(0, -1); vis(); } }
  else boks.close();
});
boks.addEventListener('keydown', e => {
  if (/^[0-9]$/.test(e.key)) tast(e.key);
  else if (e.key === 'Backspace' && !venter) { tastet = tastet.slice(0, -1); vis(); }
});
boks.addEventListener('close', () => { tastet = ''; slugTryk(); });
})();

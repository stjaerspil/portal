#!/usr/bin/env node
// Tegner kortets ting på forhånd: billedark i tre størrelser og kortets data.
//   node tools/kort/tegn.mjs          skriver src/Stjaerspil.Portal.Web/wwwroot/kort/<ark>-<størrelse>.webp og wwwroot/js/kort-data.js
// Kræver Playwright med Chromium (globalt installeret, eller PW_CHROMIUM=<sti til chromium>). Resultatet lægges i repoet; CI tegner ikke.
import { createRequire } from 'node:module';
import { createHash } from 'node:crypto';
import { mkdirSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const her = dirname(fileURLToPath(import.meta.url));
const web = join(her, '..', '..', 'src', 'Stjaerspil.Portal.Web', 'wwwroot');
const STOERRELSER = [['lille', .5], ['mellem', 1], ['stor', 2]];   // pixels pr. enhed på kortet
const KVALITET = { lille: .8, mellem: .86, stor: .9 };   // de små ark skal hentes hurtigt; de store ses tæt på

const { chromium } = createRequire(import.meta.url)('playwright');
const browser = await chromium.launch(process.env.PW_CHROMIUM ? { executablePath: process.env.PW_CHROMIUM } : {});
const side = await browser.newPage();
side.on('pageerror', e => { console.error('Fejl i tegningen:', e.message); process.exitCode = 1; });
await side.setContent('<!doctype html><meta charset="utf-8"><body></body>');
for (const fil of [join(web, 'js', 'verden.js'), ...['motor.js', 'former.js', 'byen.js', 'bjerge.js', 'tivoli.js', 'egne.js', 'resten.js'].map(f => join(her, f)), join(her, 'ting.js'), join(her, 'ikoner.js'), join(her, 'ark.js')])
  await side.addScriptTag({ path: fil });
const { sider, data } = await side.evaluate(() => bygArk());
const ikoner = await side.evaluate(() => bygIkoner());
data.ikoner = ikoner.data;

const ud = join(web, 'kort');
mkdirSync(ud, { recursive: true });
for (const f of readdirSync(ud)) if (/^(ark|ikon|laast|baever)-.*\.webp$/.test(f)) rmSync(join(ud, f));
const hash = createHash('sha256');
let bytes = 0;
const alle = [...sider.map((s, n) => [`ark-${n}`, { w: 1024, ...s }]), ...Object.entries(ikoner.ark)];
for (const [fil, { svg, w: b, h }] of alle) {
  for (const [navn, px] of STOERRELSER) {
    const w = b * px, hh = h * px;
    const tegner = await browser.newPage({ viewport: { width: Math.max(w, 16), height: Math.max(hh, 16) } });
    await tegner.setContent(`<!doctype html><style>html,body{margin:0;background:transparent}svg{display:block}</style>${svg.replace('<svg ', `<svg width="${w}" height="${hh}" `)}`);
    const png = await tegner.screenshot({ omitBackground: true, clip: { x: 0, y: 0, width: w, height: hh } });
    // WebP laves af browseren selv, så værktøjet ikke behøver andre pakker.
    const webp = await tegner.evaluate(async ([b64, q]) => {
      const img = new Image(); img.src = 'data:image/png;base64,' + b64; await img.decode();
      const c = document.createElement('canvas'); c.width = img.width; c.height = img.height; c.getContext('2d').drawImage(img, 0, 0);
      return c.toDataURL('image/webp', q).split(',')[1];
    }, [png.toString('base64'), KVALITET[navn]]);
    await tegner.close();
    const buf = Buffer.from(webp, 'base64');
    writeFileSync(join(ud, `${fil}-${navn}.webp`), buf);
    hash.update(buf); bytes += buf.length;
    if (fil.startsWith('ark') || navn === 'stor') console.log(`${fil}-${navn}.webp  ${w} x ${hh}  ${(buf.length / 1024).toFixed(0)} KB`);
  }
}
data.v = hash.digest('hex').slice(0, 10);
const js = `/* Lavet af tools/kort/tegn.mjs. Ret tegnekoden, ikke denne fil. */\nwindow.StjaerKortData=${JSON.stringify(data)};\n`;
writeFileSync(join(web, 'js', 'kort-data.js'), js);
console.log(`kort-data.js  ${(js.length / 1024).toFixed(0)} KB, ${data.ting.length} ting, ${data.billeder.length} billeder, alle ark ${(bytes / 1024).toFixed(0)} KB`);
await browser.close();

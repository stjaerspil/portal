#!/usr/bin/env node
// Skriver figurens dele til portalen og eksempler til testene. Kør den, når tegnekoden i figur.mjs er rettet:
//   node tools/figur/skriv.mjs
import { writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { dele, figur } from './figur.mjs';

const rod = join(dirname(fileURLToPath(import.meta.url)), '../..');
writeFileSync(join(rod, 'src/Stjaerspil.Portal.Web/Figurer/figur-dele.json'), JSON.stringify(dele()) + '\n');

// Faste eksempler: portalen skal tegne dem præcis som tegnekoden (FigurTegnerTests).
const eksempler = ['fox', 'robot', 'fox-2-1-0-5', 'unicorn-7-8-7-6', 'frog-0-11-2-7', 'owl-6-3-1-4', 'penguin-5-6-4-1', 'squirrel-7-2-3-0', 'panda-1-10-6-3', 'seal-4-9-5-2'];
writeFileSync(join(rod, 'tests/Stjaerspil.Portal.UnitTests/figur-eksempler.json'),
  JSON.stringify(Object.fromEntries(eksempler.map((k) => [k, figur(k)])), null, 1) + '\n');
console.log('figur-dele.json og figur-eksempler.json skrevet');

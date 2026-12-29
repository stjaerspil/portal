/* Spillenes billeder på kortet. Hvert viser, hvad man laver i spillet, uden tekst. Krav til et nyt: se README.md, "Et nyt spilikon".
   1. MOTIV: tegningen på 240 x 240 med bunden ved y = 214. Flade farver, lys fra venstre. Den hvide kant lægges på af ark.js.
   2. BEVAEGELSE: hvilke dele der flytter sig, når en finger er nede (ned), og når ikonet selv kalder (gor).
   3. PLADS: stedet i verden.js, og hvor på kortet ikonets bund-midte står.
   ark.js måler og pakker dem; wwwroot/js/ikoner.js tegner og bevæger dem. */
'use strict';
const SPILIKONER=(()=>{
/* ---------- Motiverne ---------- */
const c=(x,y,r,f,m='')=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${f}" ${m}/>`;
const e=(x,y,a,b,f,m='')=>`<ellipse cx="${x}" cy="${y}" rx="${a}" ry="${b}" fill="${f}" ${m}/>`;
const p=(d,f,m='')=>`<path d="${d}" fill="${f}" ${m}/>`;
const l=(d,s,w=5,m='')=>`<path d="${d}" fill="none" stroke="${s}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round" ${m}/>`;
const r=(x,y,w,h,f,q=0,m='')=>`<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${q}" fill="${f}" ${m}/>`;
const g=(x,y,s,i,ro=0)=>`<g transform="translate(${x},${y}) scale(${s}) rotate(${ro})">${i}</g>`;
const sk=(x,y,a,b=a*.28)=>e(x,y,a,b,'#17324a','opacity=".18"');
const oeje=(x,y,q=3.4)=>c(x,y,q,'#2a2433')+c(x-q*.3,y-q*.35,q*.35,'#fff');
const store=(x,y,q,dx=2)=>c(x,y,q,'#fff')+c(x+dx,y,q*.55,'#2a2433');
const smil=(x,y,w=7)=>l(`M${x-w} ${y} q${w} ${w} ${w*2} 0`,'#2a2433',2.6);
const F={ // ansigter, radius 30
 bjoern:c(-23,-23,12,'#8a5a3c')+c(23,-23,12,'#8a5a3c')+c(-23,-23,6,'#d9a77c')+c(23,-23,6,'#d9a77c')+c(0,0,31,'#a9714a')+e(0,11,16,12,'#e9c9a6')+oeje(-11,-5,4)+oeje(11,-5,4)+e(0,5,6,4.5,'#2a2433')+smil(0,13,6),
 froe:c(-15,-24,12,'#5bbf4a')+c(15,-24,12,'#5bbf4a')+e(0,2,32,26,'#5bbf4a')+store(-15,-25,8,1)+store(15,-25,8,1)+l('M-16 6 q16 15 32 0','#2e7d32',3.5)+c(-22,4,4,'#ff9db0')+c(22,4,4,'#ff9db0'),
 gris:p('M-26 -14 l-2 -24 l20 10z','#f08fa8')+p('M26 -14 l2 -24 l-20 10z','#f08fa8')+c(0,0,30,'#ffb6c8')+e(0,7,13,9,'#f08fa8')+c(-5,7,2.6,'#a84a66')+c(5,7,2.6,'#a84a66')+oeje(-13,-7,4)+oeje(13,-7,4)+smil(0,18,6),
 kanin:e(-11,-40,8,24,'#f1ece2')+e(11,-40,8,24,'#f1ece2')+e(-11,-38,4,16,'#ffb6c8')+e(11,-38,4,16,'#ffb6c8')+c(0,0,28,'#f1ece2')+oeje(-10,-4,4)+oeje(10,-4,4)+e(0,5,4,3,'#ff8fab')+smil(0,10,5),
 ugle:p('M-26 -16 l-2 -20 l18 9z M26 -16 l2 -20 l-18 9z','#6f5138')+e(0,8,30,36,'#8a6a4a')+e(0,18,18,22,'#e9d9b5')+store(-12,-8,12,1)+store(12,-8,12,1)+p('M-5 2 h10 l-5 9z','#ff8c1a'),
 raev:p('M-28 -8 l-2 -30 l22 14z M28 -8 l2 -30 l-22 14z','#c95a1c')+p('M-31 -6 Q0 -36 31 -6 Q20 26 0 28 Q-20 26 -31 -6z','#f0812f')+p('M-29 0 Q-12 4 0 26 Q12 4 29 0 Q20 26 0 28 Q-20 26 -29 0z','#fff')+oeje(-11,-4,4)+oeje(11,-4,4)+e(0,20,5,4,'#2a2433'),
 trold:p('M-28 0 l-20 -10 l16 22z M28 0 l20 -10 l-16 22z','#5f9a5a')+p('M-14 -26 q-6 -22 6 -20 q4 -14 10 0 q12 -6 8 20z','#e8742a')+e(0,0,31,30,'#7cbb72')+store(-11,-8,8,1)+store(11,-8,8,1)+e(0,5,10,8,'#5f9a5a')+l('M-13 16 q13 9 26 0','#2f5a34',3)+p('M-9 18 l3 -8 l4 9z','#fff'),
 barn:c(0,0,26,'#f6c9a0')+p('M-27 -2 Q-26 -30 0 -29 Q26 -30 27 -2 Q14 -16 -4 -15 Q-20 -14 -27 -2z','#6b3f24')+oeje(-9,2,3.6)+oeje(9,2,3.6)+smil(0,11,6)+c(-16,9,4,'#ffa28a')+c(16,9,4,'#ffa28a'),
};
const slik=(x,y,f,s=1,ro=0)=>g(x,y,s,p('M-9 0 l-11 -8 v16z M9 0 l11 -8 v16z',f)+c(0,0,11,f)+l('M-5 -7 q6 7 1 14','#fff',3),ro);
const node=(x,y,f,s=1)=>g(x,y,s,l('M0 0 v-26 l17 -5 v24',f,5)+e(-6,1,8,6,f)+e(11,-6,8,6,f));
const mad={maelk:p('M-13 30 V-8 L-6 -22 H9 L15 -8 V30z','#fff')+p('M15 30 V-8 L9 -22 V30z','#d5e2ec')+r(-13,2,28,14,'#3d7fd9')+r(-7,-29,16,8,'#3d7fd9',2),
 broed:p('M-24 14 q-6 -28 24 -28 q30 0 24 28z','#d9954a')+l('M-10 -4 l5 10 M2 -6 l5 11 M13 -4 l4 9','#f6d9a8',4),
 banan:p('M-24 -10 q8 26 40 16 l5 -8 q-24 6 -36 -13z','#ffd23f')+c(20,1,4,'#7a4b2a')};
const hjul=(x,y,q)=>c(x,y,q,'#2b2f3d')+c(x,y,q*.55,'#c9ced8')+c(x,y,q*.2,'#2b2f3d');
const ko=sk(0,34,36)+r(-26,8,9,26,'#fff',3)+r(14,8,9,26,'#e3e6ee',3)+r(-34,-18,62,36,'#fff',15)+p('M-20 -18 q18 -2 14 14 q-14 10 -20 -2z M8 4 q14 -6 18 6 q-6 10 -16 6z','#3a3f55')+l('M26 -36 l-5 -9 M46 -36 l5 -9','#d9b98a',5)+r(18,-38,34,36,'#fff',12)+p('M18 -22 V-26 Q18 -38 32 -38 Q34 -24 18 -22z','#3a3f55')+e(36,-8,17,10,'#ffb6c8')+c(30,-8,2.4,'#a84a66')+c(42,-8,2.4,'#a84a66')+oeje(27,-23,3.4)+oeje(43,-23,3.4);
const guldpose=(x,y)=>e(x,y,26,12,'#d99a10')+c(x-12,y-6,10,'#ffd23f')+c(x+10,y-6,10,'#ffc21f')+c(x,y-14,11,'#ffe06a');
const stamme=(x,y,b)=>r(x,y,b,20,'#8a5a3c',10)+e(x+b-8,y+10,9,10,'#e2b783')+e(x+b-8,y+10,4.5,5,'#b98552');

const MOTIV={
 dog:()=>{const gart=g(46,92,.98,sk(0,108,28)+r(-14,72,12,34,'#2f5fa8',4)+r(6,66,12,30,'#28508f',4,'transform="rotate(-24 12 70)"')+r(-20,104,20,9,'#2e7d4f',4)+l('M-18 34 L-40 8 M18 34 L42 6','#f1e7cf',12)+c(-41,5,8,'#f6c9a0')+c(43,3,8,'#f6c9a0')+r(-22,24,44,56,'#f1e7cf',14)+r(-17,42,34,42,'#3d7fd9',8)+l('M-13 44 V28 M13 44 V28','#3d7fd9',6)+c(0,0,25,'#f6c9a0')+p('M-25 -2 q-6 14 4 18 v-22z M25 -2 q6 14 -4 18 v-22z','#c9ced8')+c(-9,-4,6,'#fff')+c(9,-4,6,'#fff')+c(-7,-4,3,'#2a2433')+c(11,-4,3,'#2a2433')+l('M-16 -14 l12 3 M16 -14 l-12 3','#8d93a1',4)+c(0,5,6.5,'#ee9f86')+e(0,14,14,6,'#c9ced8')+e(0,18,5,4,'#7a1420'));
  const b=sk(140,208,74)+l('M96 146 q-16 -10 -7 -40','#a8582c',12)+l('M106 172 L82 200 M118 174 L112 204','#e8dcc8',15)+l('M160 170 L184 198 M150 174 L158 206','#fffaf0',15)+r(84,128,92,54,'#fffaf0',27)+p('M96 130 q30 -8 40 6 q0 26 -26 24 q-20 -6 -14 -30z','#a8582c')+c(170,116,33,'#fffaf0')+p('M150 90 q14 -14 30 -7 q2 24 -12 34 q-18 -4 -18 -27z','#a8582c')+e(144,116,12,27,'#7d3d1c','transform="rotate(16 144 116)"')+oeje(181,108,5.5)+e(198,122,17,13,'#fffaf0')+l('M150 146 q18 10 36 -2','#e63b2e',7)+c(170,152,5,'#ffd23f');
  const hat=g(203,140,1,e(0,4,34,12,'#d9a53c')+p('M-19 2 q0 -26 19 -26 q19 0 19 26z','#f2c65a')+p('M-19 -1 q19 9 38 0 v6 q-19 9 -38 0z','#e63b2e'),-14)+e(208,113,7,6,'#2a2433');
  return gart+b+hat},
 pixel:()=>{const f=['#fff','#ffd23f','#fff','#ffd23f','#e63b2e','#ffd23f','#4caf50','#ffd23f','#fff'];let s=sk(112,210,84)+r(30,34,162,162,'#3a3f55',12)+r(186,42,8,146,'#2a2e40',4);
  f.forEach((k,n)=>s+=r(40+(n%3)*49,44+Math.floor(n/3)*49,44,44,k,4));
  s+=g(186,120,1,l('M10 -8 L44 -62','#c9954f',11)+l('M7 -4 L14 -15','#c9ced8',15)+p('M-16 26 q-2 -26 18 -34 l14 9 q0 22 -32 25z','#4caf50'));
  const b=(x,y,k)=>p(`M${x-19} ${y} l4 34 h30 l4 -34z`,'#c9ced8')+p(`M${x+4} ${y} v34 h11 l4 -34z`,'#a4abb9')+e(x,y,19,8,k)+p(`M${x-15} ${y+4} v14 q5 6 8 0 v-12z`,k);
  return s+b(56,178,'#e63b2e')+b(104,184,'#3da9fc')+b(152,178,'#ffd23f')},
 saft:()=>{const fl=(k)=>r(-14,-18,28,56,k,9)+r(-6,-38,12,24,k,3)+r(-7,-46,14,11,'#3a3f55',3)+r(-10,2,20,18,'#fff',3)+r(-10,-12,5,44,'#fff',2,'opacity=".4"');
  return sk(120,212,96)+p('M78 150 q-2 -46 42 -46 q44 0 42 46z','#3d7fd9')+g(120,76,1.35,F.bjoern)+l('M84 134 L58 110 M156 134 L184 110','#a9714a',17)
  +g(47,82,1,fl('#e63b2e'),62)+g(195,82,1,fl('#ffd23f'),-62)+l('M88 104 Q106 112 108 146','#e63b2e',8)+l('M154 104 Q134 112 132 146','#ffd23f',8)
  +r(20,176,200,36,'#a9785a',5)+r(20,170,200,12,'#cf9a6c',5)+l('M70 186 v22 M120 186 v22 M170 186 v22','#8a5a3c',4)
  +p('M92 126 h56 l-7 50 h-42z','#eaf7ff')+p('M95 142 h50 l-5 32 h-40z','#ff8c1a')+l('M134 146 L146 108 l12 -4','#ff5fa2',6)},
 hule:()=>sk(112,210,92)+p('M112 36 L28 208 H196z','#6b4226')+p('M112 60 L52 208 H172z','#2f2338')+p('M112 36 L28 208 H72 L112 92z','#e63b2e')+p('M94 72 l-14 29 l19 9 l10 -17z M66 130 l-14 29 l21 9 l13 -24z','#ff8c78')
  +p('M112 36 L196 208 H152 L112 92z','#ffffff','opacity=".85"')+`<path d="M118 60 L186 202 H157 L118 104z" fill="none" stroke="#2f5fa8" stroke-width="5" stroke-dasharray="11 9" stroke-linejoin="round"/>`
  +l('M104 22 L120 52 M122 20 L104 54','#8a5a3c',9)+g(108,168,1,F.raev)+r(86,192,46,16,'#f0812f',7)
  +g(196,86,.8,p('M-14 -72 L48 66 H10 L-14 6z','#3da9fc')+p('M-4 -28 l12 27 l-14 4z M16 22 l14 32 h-14 l-8 -20z','#a6dcff'),14),
 regn:()=>{let s=sk(112,212,92)+r(66,120,26,92,'#8a5a3c',6)+r(80,120,12,92,'#6f4629',4)+c(48,94,38,'#3fa34d')+c(112,92,40,'#349044')+c(78,60,46,'#4db95c')+c(80,104,38,'#3fa34d');
  [[50,58],[92,42],[118,82],[74,84],[36,100],[100,116]].forEach(([x,y])=>s+=c(x,y,11,'#e63b2e')+c(x-3,y-4,3.4,'#ff9c90')+l(`M${x} ${y-10} l3 -6`,'#5a3a24',3));
  s+=r(136,20,96,66,'#8a5a3c',6)+r(143,27,82,52,'#2f6b52',3)+c(158,45,7,'#fff')+c(158,63,7,'#fff')+l('M176 54 h14 M183 47 v14','#ffd23f',5)+c(208,54,7,'#fff');
  s+=l('M136 156 q36 -52 72 0','#b98552',8)+c(156,152,14,'#e63b2e')+c(186,152,14,'#e63b2e')+c(171,142,14,'#f04b3d')+c(166,138,4,'#ff9c90')+p('M128 156 h88 l-12 52 h-64z','#d9a35e')+l('M134 172 h76 M138 190 h68','#b07d3e',5)+g(36,176,.8,F.ugle)+l('M152 158 l4 48 M172 158 v48 M192 158 l-4 48','#b07d3e',4);return s},
 indkoeb:()=>sk(122,212,82)+g(88,78,1.35,mad.maelk,-8)+g(140,84,1.2,mad.broed,-50)+g(172,86,1.35,mad.banan,-62)+g(116,62,1,p('M-10 40 L0 -10 L14 38z','#ff8c1a')+l('M0 -10 q-10 -14 -16 -16 M0 -10 q0 -16 4 -22 M0 -10 q10 -10 18 -10','#4caf50',7))
  +p('M50 98 H206 L188 172 H70z','#e8eef5')+l('M50 98 H206 L188 172 H70z','#3d7fd9',8)+l('M84 100 L94 170 M116 100 l2 70 M148 100 l-3 70 M178 100 l-10 70 M58 122 H200 M64 147 H194','#7fb0ea',5)+l('M50 98 L36 60 H14','#3d7fd9',9)+l('M22 60 H12','#e63b2e',13)+l('M70 172 L62 190 H186','#3a3f55',7)+hjul(80,200,13)+hjul(174,200,13),
 fisk:()=>e(116,192,108,24,'#3da9dc')+e(116,188,92,17,'#74d0f1')+l('M108 112 L186 24','#8a5a3c',7)+l('M186 24 Q200 40 197 72','#fff',3.5)
  +g(194,112,1.05,p('M0 34 l-19 20 h38z','#e8742a')+e(0,0,23,40,'#ff9f1a')+p('M-22 -12 q22 10 44 0 l2 13 q-24 10 -47 0z','#fff')+p('M-21 -2 l-14 14 l17 4z','#e8742a')+store(-8,-24,7,0)+store(9,-24,7,0)+e(0,-38,6,5,'#7a1420'),6)
  +g(74,120,1,p('M-32 22 q-6 -34 30 -32 q34 0 36 28z','#fff')+p('M-26 14 q8 -18 34 -10 q-6 18 -34 10z','#dbe6ef')+l('M26 6 q22 -30 6 -56','#fff',17)+c(28,-56,17,'#fff')+p('M40 -62 l25 7 l-25 9z','#ff8c1a')+oeje(32,-60,4))
  +p('M20 140 H168 L148 186 H42z','#e63b2e')+p('M98 140 H168 L148 186 H98z','#c42c22')+l('M22 142 H166','#fff',8)+l('M28 196 q14 -9 28 0 q14 9 28 0 M112 200 q14 -9 28 0 q14 9 28 0','#fff',5),
 gaard:()=>{const gul=(x)=>p(`M${x-10} 192 h20 l-10 34z`,'#ff8c1a')+l(`M${x} 192 q-8 -12 -13 -14 M${x} 192 v-18 M${x} 192 q8 -12 13 -14`,'#3fa34d',6);
  return p('M4 194 h232 v18 q-116 26 -232 0z','#8a5a3c')+sk(84,176,74)+r(62,96,78,44,'#2e9e4f',8)+r(66,96,74,9,'#57c477',4)+p('M22 58 h58 v82 h-58z','#256f3b')+r(30,66,42,40,'#dff3fb',4)+r(14,48,72,14,'#e63b2e',6)+r(116,62,9,36,'#3a3f55',3)+c(124,44,10,'#fff','opacity=".9"')+c(136,28,13,'#fff','opacity=".75"')+g(52,86,.5,F.barn)+r(130,110,14,18,'#ffd23f',3)+hjul(48,150,34)+c(48,150,17,'#ffd23f')+c(48,150,6,'#2b2f3d')+hjul(124,162,20)+c(124,162,10,'#ffd23f')
  +g(182,144,1.05,ko)+[26,66,106,146,186,220].map(gul).join('')},
 borg:()=>{const t=(x,y,b,h,k,m)=>r(x,y,b,h,k)+r(x+b*.62,y,b*.38,h,m)+[0,1,2].map(n=>r(x-4+n*(b+8-14)/2,y-12,14,16,n==2?m:k)).join('');
  return sk(120,212,104)+t(76,52,60,130,'#d3d1cb','#aeaba4')+t(34,88,42,124,'#dedcd6','#b8b5ae')+t(136,88,42,124,'#dedcd6','#b8b5ae')+r(70,128,74,84,'#cfccc5')+p('M88 212 v-38 q18 -26 36 0 v38z','#6b4226')+l('M100 172 v38 M112 172 v38','#4a2c18',4)+r(98,74,14,24,'#3a3f55',7)+r(48,112,12,20,'#3a3f55',6)+r(150,112,12,20,'#3a3f55',6)
  +l('M106 40 V6','#5a3a24',5)+p('M108 6 h38 l-10 12 l10 12 h-38z','#3d7fd9')
  +g(192,142,1,l('M30 -46 V66','#8a5a3c',6)+p('M21 -46 L30 -70 L39 -46z','#c9ced8')+r(-13,44,11,24,'#5b6070',3)+r(4,44,11,24,'#4a4f5e',3)+r(-20,6,42,44,'#3d7fd9',10)+l('M18 18 L30 26','#8d93a1',11)+c(0,-14,22,'#f6c9a0')+p('M-24 -12 q0 -28 24 -28 q24 0 24 28z','#a4abb9')+r(-25,-16,50,7,'#7d8494',3)+oeje(-8,-4,3.4)+oeje(8,-4,3.4)+smil(0,2,4)+p('M-32 16 h28 v14 q0 14 -14 20 q-14 -6 -14 -20z','#e63b2e')+l('M-18 20 v24 M-28 29 h20','#fff',5))
  +stamme(8,192,62)+stamme(16,174,50)+guldpose(108,212)},
 aos:()=>sk(130,212,96)+r(16,120,52,92,'#d3d1cb')+r(48,120,20,92,'#aeaba4')+[12,34,56].map(x=>r(x,108,16,18,'#d3d1cb')).join('')+p('M8 110 L42 58 L76 110z','#3d7fd9')+p('M42 58 L76 110 H42z','#2b60ad')+r(34,142,14,24,'#3a3f55',7)+l('M42 58 V40','#5a3a24',4)+p('M43 40 h20 l-6 7 l6 7 h-20z','#ffd23f')
  +p('M148 92 Q136 20 196 10 Q188 30 208 32 Q198 46 222 54 Q198 62 206 84z','#8b3fc0')+l('M150 90 Q160 40 196 10 M160 92 Q180 56 208 32','#6a2b98',4)
  +l('M196 188 Q236 190 228 146','#4cae50',18)+p('M219 150 l10 -24 l12 22z','#ffd23f')+e(168,164,46,44,'#5bc05e')+e(156,172,27,32,'#f6e29a')+l('M138 158 h36 M134 172 h42 M138 186 h38','#dcc061',4)+l('M150 206 h-14 M190 206 h-14','#3c9440',17)+l('M146 134 Q132 112 130 90','#5bc05e',32)
  +p('M150 58 l10 -24 l-22 14z M122 52 l-4 -24 l20 18z','#ffd23f')+e(122,78,37,27,'#5bc05e')+e(98,86,22,16,'#74d277')+c(88,80,3.4,'#2f6b35')+store(118,64,10,-3)+store(138,66,9,-3)+l('M82 94 q18 9 34 1','#2f6b35',4)+p('M88 95 l4 9 l5 -8z M102 97 l4 9 l5 -10z','#fff')
  +p('M80 92 Q54 82 34 98 Q44 100 40 110 Q28 114 20 132 Q44 122 56 128 Q58 114 80 104z','#ff7a1a')+p('M74 95 Q56 92 46 102 Q50 108 44 118 Q56 112 74 101z','#ffd23f'),
 tog:()=>{let s=sk(120,150,112,62);const el=(a)=>[120+94*Math.cos(a),142+54*Math.sin(a)];
  for(let k=0;k<34;k++){const a=k/34*6.283;if(a>.75&&a<1.75)continue;const [x,y]=el(a),dx=Math.cos(a)*15,dy=Math.sin(a)*12;s+=l(`M${(x-dx).toFixed(1)} ${(y-dy).toFixed(1)} L${(x+dx).toFixed(1)} ${(y+dy).toFixed(1)}`,'#8a5a3c',8)}
  const bue=(d)=>{let q='';for(let k=0;k<=40;k++){const a=1.8+k/40*(6.283-1.1);q+=(k?'L':'M')+(120+(94+d)*Math.cos(a)).toFixed(1)+' '+(142+(54+d*.8)*Math.sin(a)).toFixed(1)}return q};
  s+=l(bue(-8),'#5b6070',5)+l(bue(8),'#5b6070',5);
  const lok=(k,m)=>r(-32,-16,64,28,k,6)+r(8,-38,26,50,m,5)+r(13,-32,16,16,'#dff3fb',3)+r(4,-43,34,9,'#3a3f55',4)+r(-25,-32,11,18,'#3a3f55',3)+c(-19,-44,8,'#fff')+hjul(-18,14,9)+hjul(2,14,9)+hjul(22,14,9),vg=(k)=>r(-20,-14,40,24,k,4)+hjul(-10,13,7)+hjul(10,13,7);
  s+=g(162,92,.95,vg('#ffd23f'),12)+g(112,86,1.05,lok('#e63b2e','#b8261c'),0)+g(36,150,.9,lok('#3d7fd9','#2b60ad'),0);
  s+=g(146,216,.95,[-32,-12,8,28].map(x=>r(x-4,-19,9,34,'#c98a4f',3)).join('')+r(-44,-13,86,6,'#7d8494',2)+r(-44,4,86,6,'#7d8494',2),-14);
  return s+g(146,130,.95,l('M0 0 L-28 38','#c9954f',11)+r(-22,-18,46,24,'#5b6070',5)+r(12,-18,12,24,'#8d93a1',4),16)},
 express:()=>sk(120,212,112)+r(4,204,232,7,'#5b6070',3)+c(56,46,15,'#fff')+c(34,28,19,'#fff')+c(74,24,12,'#fff','opacity=".85"')
  +p('M40 66 h32 l-6 34 h-20z','#3a3f55')+r(38,58,36,11,'#ffd23f',4)+r(28,98,106,66,'#1f9aa0',30)+r(28,98,106,18,'#4cc3c6',9)+r(62,98,9,66,'#ffd23f')+r(96,98,9,66,'#ffd23f')+e(30,131,12,31,'#3a3f55')+c(26,131,11,'#ffe680')+p('M88 98 q0 -22 14 -22 q14 0 14 22z','#ffd23f')
  +r(128,62,84,108,'#e63b2e',6)+r(196,62,16,108,'#b8261c',4)+r(140,74,58,56,'#ffe9c2',5)+r(118,48,104,18,'#3a3f55',7)+`<clipPath id="kk"><rect x="136" y="58" width="66" height="72"/></clipPath><g clip-path="url(#kk)">${g(169,106,.98,F.bjoern)}</g>`+p('M142 82 q27 -30 54 0z','#2f5fa8')+r(136,80,42,8,'#24487f',4)
  +r(20,160,196,14,'#ffd23f',4)+p('M20 172 l-18 32 h36z','#8d93a1')+hjul(62,186,20)+hjul(108,186,20)+hjul(174,178,29)+l('M62 186 H174','#c9ced8',8),
 fabrik:()=>{const bil=p('M-30 6 q0 -14 14 -14 l8 -16 h22 l10 16 q12 0 12 14z','#3da9fc')+p('M-5 -19 h14 l7 11 h-26z','#dff3fb')+hjul(-15,8,9)+hjul(17,8,9),
   rak=p('M-16 24 l-14 16 v-26z M16 24 l14 16 v-26z','#e63b2e')+p('M0 -48 q24 24 16 72 h-32 q-8 -48 16 -72z','#fff')+p('M0 -48 q14 14 17 32 h-34 q3 -18 17 -32z','#e63b2e')+c(0,0,9,'#3da9fc'),
   bam=e(0,24,23,22,'#a9714a')+c(-22,16,9,'#a9714a')+c(22,16,9,'#a9714a')+c(-12,42,10,'#8a5a3c')+c(12,42,10,'#8a5a3c')+g(0,-14,.85,F.bjoern)+p('M-13 10 l13 6 l13 -6 v13 l-13 -6 l-13 6z','#e63b2e');
  return sk(120,212,112)+r(6,76,74,118,'#ffb703',8)+r(62,76,18,118,'#d99400',6)+r(18,60,40,20,'#5b6070',4)+r(24,34,12,30,'#e63b2e',3)+c(32,22,11,'#fff')+c(46,8,9,'#fff','opacity=".85"')+c(38,106,18,'#fff')+Array.from({length:8},(_,k)=>g(38,106,1,r(-4,-22,8,10,'#5b6070',2),k*45)).join('')+c(38,106,14,'#5b6070')+c(38,106,6,'#ffd23f')+p('M44 178 v-30 q18 -16 36 0 v30z','#2f3340')
  +r(44,170,192,34,'#3a3f55',17)+r(44,166,192,15,'#6b7183',7)+[62,96,130,164,198,220].map(x=>c(x,190,8,'#c9ced8')).join('')+l('M76 173 l9 0 M118 173 h9 M160 173 h9 M204 173 h9','#ffd23f',4)
  +g(92,148,.95,bil)+g(151,116,1,bam)+g(209,124,1.02,rak)},
 dj:()=>{let s=sk(120,214,108);const f=['#ff4fa0','#ffd23f','#3da9fc','#4cd07d'];s+=p('M22 144 H218 L236 212 H4z','#2b2440');
  for(let a=0;a<2;a++)for(let b=0;b<4;b++){const y0=150+a*30,y1=y0+25,q=(y)=>(y-144)/68,x=(y,k)=>28-q(y)*16+(k)*(184+q(y)*32)/4;s+=p(`M${x(y0,b)+3} ${y0} L${x(y0,b+1)-3} ${y0} L${x(y1,b+1)-3} ${y1} L${x(y1,b)+3} ${y1}z`,f[(b+a*2+a)%4])}
  s+=l('M32 114 L18 82 M66 114 L82 88','#4aa83c',11)+e(48,122,24,28,'#5bbf4a')+g(48,82,.95,F.froe);
  s+=l('M174 116 L158 90 M210 116 L226 86','#f29ab0',11)+e(192,122,24,28,'#ffb6c8')+g(192,84,.95,F.gris);
  s+=l('M98 106 L78 60 M142 106 L164 60','#8a5a3c',13)+e(120,116,29,38,'#a9714a')+g(120,62,1.15,F.bjoern)+l('M84 60 Q84 18 120 18 Q156 18 156 60','#2b2440',9)+r(74,50,18,30,'#ff4fa0',8)+r(148,50,18,30,'#ff4fa0',8);
  return s+node(24,44,'#8b3fc0',1.15)+node(206,40,'#ff4fa0',1.15)},
 race:()=>{let s=sk(118,210,110);const fl=[];for(let a=0;a<5;a++)for(let b=0;b<4;b++)fl.push(r(a*15,b*14,15.3,14.3,(a+b)%2?'#fff':'#22252f'));
  s+=l('M136 126 L150 14','#5a3a24',7)+g(151,14,1,fl.join(''),6)
  +g(48,68,1.1,l('M-20 -24 q-24 2 -10 26 q6 9 16 9 M20 -24 q24 2 10 26 q-6 9 -16 9','#ffb703',7)+p('M-24 -34 h48 q0 46 -24 50 q-24 -4 -24 -50z','#ffd23f')+p('M6 -34 h18 q0 46 -24 50 q10 -20 6 -50z','#f0ae0a')+r(-5,12,10,16,'#f0ae0a')+r(-18,26,36,11,'#8a5a3c',3))
  +p('M10 184 q-2 -40 40 -44 l28 -6 h72 l70 24 q14 6 12 28z','#e63b2e')+p('M10 184 q0 -10 4 -20 h214 q4 8 4 22z','#b8261c')+p('M4 116 h46 v14 h-46z','#3a3f55')+r(20,128,8,22,'#3a3f55')+r(36,128,8,16,'#3a3f55')+p('M84 138 q4 -22 24 -22 h22 q16 6 26 24z','#2b2f3d')
  +c(112,112,23,'#ffd23f')+p('M108 100 h27 v17 h-23z','#2b2f3d')+r(112,103,20,5,'#8fd3f5',2)+l('M92 104 q16 -20 34 -14','#fff',5)+c(160,162,15,'#fff')+p('M160 151 l3 7 h8 l-6 5 l2 8 l-7 -5 l-7 5 l2 -8 l-6 -5 h8z','#e63b2e')
  +hjul(56,186,27)+hjul(194,188,24);return s},
 pizza:()=>{let s=sk(116,212,96)+e(112,142,100,68,'#d9954a')+e(112,136,96,63,'#e9ad5e')+e(112,135,82,53,'#e63b2e')+e(112,133,78,49,'#ffd666');
  [[70,118],[112,104],[150,120],[76,152],[116,144]].forEach(([x,y])=>s+=e(x,y,14,9.5,'#d8372b')+e(x-3,y-2,5,3,'#f27a6b'));[[92,126],[134,136],[98,166],[60,136]].forEach(([x,y])=>s+=e(x,y,7,4,'#3fa34d','transform="rotate(30 '+x+' '+y+')"'));
  return s+l('M112 134 L198 152 M112 134 L150 188','#c98a3a',6)+g(12,22,1,p('M112 112 L198 130 Q190 152 150 166z','#ffd666')+p('M198 130 Q190 152 150 166 l4 11 Q198 160 209 132z','#d9954a')+e(160,136,14,9.5,'#d8372b'))+g(180,66,1,l('M10 -12 L36 -50','#e63b2e',16)+l('M0 2 L12 -14','#5b6070',9)+c(-6,12,30,'#c9ced8')+c(-6,12,24,'#e8edf3')+c(-6,12,6,'#5b6070'))},
 // Stjær Mine: en muldvarp graver, og dinosauren kommer frem af jorden
 mine:()=>{const guld=(x,y,q=1)=>g(x,y,q,p('M-14 4 L-10 -9 L3 -13 L14 -4 L11 9 L-4 13z','#ffc21f')+p('M-10 -9 L3 -13 L4 -4 L-6 -1z','#ffe88a')),kul=(x,y,q=1)=>g(x,y,q,p('M-14 4 L-10 -9 L3 -13 L14 -4 L11 9 L-4 13z','#2f3340')+p('M-10 -9 L3 -13 L4 -4 L-6 -1z','#6b7183')),
   klo=(x,y,q)=>g(x,y,1,e(0,0,15,12,'#ffb0b8')+l(`M${8*q} -7 l${9*q} -5 M${12*q} 0 h${10*q} M${8*q} 7 l${9*q} 5`,'#fff',5));
  return sk(120,212,108)+p('M10 212 V84 Q10 62 32 62 H208 Q230 62 230 84 V212z','#a5673a')+p('M46 212 V128 Q50 96 96 98 Q120 78 160 92 Q206 92 208 132 V212z','#4a2e1c')+p('M8 78 Q6 48 34 48 H206 Q234 48 232 78 q-9 12 -19 0 q-9 12 -19 0 q-9 12 -19 0 q-9 12 -19 0 q-9 12 -18 0 q-9 12 -19 0 q-9 12 -19 0 q-9 12 -19 0 q-9 12 -19 0 q-9 12 -18 0 q-9 12 -19 0 q-9 12 -18 0z','#5bbf4a')
  +kul(28,112,.9)+guld(28,166,1)+guld(217,108,.8)+kul(219,170,.8)
  +p('M112 158 H198 q12 0 10 12 q-4 18 -26 18 H128 q-14 -6 -16 -30z','#e4d6b0')+p('M122 160 l5 13 l6 -13 l6 13 l6 -13 l6 13 l6 -13 l6 13 l6 -13 l6 13 l6 -13z','#fff')
  +p('M106 158 Q96 108 138 100 Q160 96 172 114 Q214 116 220 140 Q222 156 210 160z','#fff6dc')+p('M118 156 l6 14 l6 -14 l7 14 l6 -14 l7 14 l6 -14 l7 14 l6 -14 l7 14 l6 -14 l7 12 l5 -12z','#fff')+c(140,124,14,'#4a2e1c')+c(136,119,4.5,'#fff')+e(204,134,5,4,'#4a2e1c')+l('M160 128 q14 -4 24 0','#d9c79a',5)
  +e(66,176,42,40,'#4d4a63')+e(66,188,26,26,'#7d7896')+oeje(50,152,5)+oeje(78,152,5)+e(66,166,17,12,'#ffb0b8')+e(66,161,7,5.5,'#e2607a')+p('M30 142 q2 -34 36 -34 q34 0 36 34z','#ffc21f')+r(24,136,84,10,'#e09d00',5)+c(66,122,9,'#fff7c2')
  +klo(28,190,-1)+klo(106,190,1)},
 // Stjær Tivoli: vognen kører på den bane, barnet har tegnet, gennem loopet
 bane:()=>{const mx=154,my=112,q=72;let s=sk(122,212,108);
  s+=l('M20 118 V206 M50 176 V206 M222 188 V206 M190 188 V206 M118 190 V206','#9fb0c6',7)+l('M20 150 L50 190','#c3cfdf',5);
  let sv='';for(let k=0;k<20;k++){const a=k/20*6.283,x=Math.cos(a),y=Math.sin(a);sv+=`M${(mx+x*(q-7)).toFixed(1)} ${(my+y*(q-7)).toFixed(1)} L${(mx+x*(q+9)).toFixed(1)} ${(my+y*(q+9)).toFixed(1)}`}
  s+=l(sv,'#8a5a3c',6)+c(mx,my,q+6,'none','stroke="#e63b2e" stroke-width="7"')+c(mx,my,q-5,'none','stroke="#ff7466" stroke-width="5"');
  s+=l('M12 104 l16 -5 M20 134 l16 -7 M34 160 l13 -11 M58 180 l7 -15 M88 192 v-16 M116 194 v-16 M200 194 v-16 M224 194 v-16','#8a5a3c',6)+l('M8 78 Q14 190 100 190 H234','#e63b2e',8)+l('M22 76 Q30 178 100 178 H234','#ff7466',5);
  return s+g(76,140,1,l('M-22 -14 L-38 -46 M-2 -14 L-10 -30','#a9714a',11)+l('M22 -10 L16 -34 M42 -8 L56 -38','#f08fa8',10)+g(-13,-26,.86,F.bjoern)+g(32,-18,.76,F.gris)
   +p('M-44 -6 H58 Q74 4 70 26 Q68 34 56 34 H-34 Q-46 32 -46 18z','#3d7fd9')+p('M-46 16 H71 Q70 34 56 34 H-34 Q-46 32 -46 16z','#2b60ad')+l('M-40 5 H60','#ffd23f',7)+hjul(-24,36,10)+hjul(42,36,10),6)},
 // Eventyret: troldmanden kaster en ildkugle efter det klodsede skelet
 eventyr:()=>sk(116,212,104)
  +g(186,140,1,l('M-12 38 V62 M12 38 V62','#e8e2d0',11)+e(-14,66,12,7,'#c9c0a8')+e(14,66,12,7,'#c9c0a8')+p('M-26 6 h52 l6 36 h-64z','#b3262e')+p('M4 6 h22 l6 36 h-24z','#8c1b24')+l('M-26 14 L-44 2 M26 14 L44 -6','#e8e2d0',10)+c(-46,0,8,'#fff8e6')+c(46,-9,8,'#fff8e6')
   +p('M-38 6 Q-44 -56 0 -62 Q44 -56 38 6z','#d8372b')+c(0,-20,29,'#fff8e6')+r(-15,-2,30,17,'#fff8e6',6)+l('M-7 4 v10 M0 5 v10 M7 4 v10','#8d8570',3)+store(-11,-22,10,-2)+store(12,-22,10,-2)+p('M-4 -9 h8 l-4 -7z','#4a4334'))
  +g(62,150,1,p('M-26 -14 h52 l14 70 h-80z','#4b52b5')+p('M6 -14 h20 l14 70 h-26z','#373d8f')+r(-31,16,62,10,'#e8742a',4)+r(-7,14,14,14,'#ffd23f',3)+p('M-34 6 Q-44 -46 0 -52 Q44 -46 34 6z','#3a2a2a')+c(0,-24,27,'#f6c9a0')+oeje(-6,-20,4)+oeje(13,-20,4)+smil(4,-10,6)+c(-13,-10,4.5,'#ffa28a')+c(20,-10,4.5,'#ffa28a')
   +e(0,-41,52,14,'#5a4fc4')+p('M-32 -42 Q-22 -84 -14 -124 Q10 -108 14 -94 Q22 -68 32 -42 Q0 -30 -32 -42z','#6f63dc')+p('M4 -112 Q10 -102 14 -94 Q22 -68 32 -42 Q20 -36 8 -35z','#5a4fc4')+p('M-32 -47 Q0 -34 32 -47 l-3 -10 Q0 -46 -29 -57z','#e8742a')+r(-6,-53,13,13,'#ffd23f',3))
  +g(84,146,1,l('M-6 6 L20 -8','#4b52b5',15)+l('M20 42 L28 -52','#8a5a3c',8)+c(28,-56,10,'#7de0f5')+c(25,-59,3.5,'#fff')+c(22,-8,8,'#f6c9a0'))
  +g(136,64,1,p('M-46 12 Q-30 -6 -16 -18 Q8 -34 24 -10 Q34 12 12 24 Q-4 32 -18 20 Q-30 14 -46 12z','#ff5a1a')+p('M-28 8 Q-14 -14 4 -16 Q22 -12 20 4 Q14 20 -2 18 Q-14 12 -28 8z','#ff9f1a')+c(5,2,10,'#ffe680')),
 // Dyrefrisøren: fåret i salonens kappe får klippet pelsen, som er farvet på den ene side
 frisoer:()=>{const uld=(k,m,t)=>t.map(([x,y,q])=>c(x,y,q,m)).join('')+t.map(([x,y,q])=>c(x-3,y-4,q-5,k)).join('');
  return sk(104,212,88)
  +g(0,0,1,l('M78 190 V206 M126 190 V206','#4a4357',18)+p('M102 142 Q44 150 30 200 Q102 220 174 200 Q160 150 102 142z','#3da9fc')+p('M102 142 Q160 150 174 200 Q140 210 112 211 Q124 176 102 142z','#2b86d1')+l('M74 160 Q62 180 60 204 M102 156 V208 M130 160 Q142 180 144 204','#fff',6)+e(102,148,32,10,'#ffd23f'))
  +g(0,0,1,uld('#fff','#dfe3ec',[[40,112,19],[40,82,24],[62,54,27],[92,40,27]]))
  +g(0,0,1,uld('#ff8fc4','#e2609f',[[164,112,19],[164,82,24],[144,54,27],[116,44,26]]))
  +g(102,104,1,e(-58,10,27,13,'#d9bf9c','transform="rotate(-20 -58 10)"')+e(-60,11,17,7,'#ffb6c8','transform="rotate(-20 -60 11)"')+e(58,10,27,13,'#c9ac86','transform="rotate(20 58 10)"')+e(60,11,17,7,'#ff9db5','transform="rotate(20 60 11)"')+e(0,4,43,41,'#f3e9da')+c(-20,-34,17,'#fff')+c(4,-38,18,'#fff')+c(24,-32,15,'#ff8fc4')+oeje(-16,-2,6)+oeje(16,-2,6)+c(-29,14,7,'#ffa9b8')+c(29,14,7,'#ffa9b8')+e(0,17,20,15,'#fffaf0')+e(0,10,8,6,'#f0688c')+smil(0,20,8))
  +g(196,40,1,c(-7,3,10,'#ff8fc4')+c(7,4,9,'#e2609f')+c(1,-6,10,'#ffa9d2'))
  +g(200,112,1,l('M0 0 L-46 -20','#aab3c7',11)+l('M0 0 L18 28','#e63b2e',9)+c(24,42,14,'none','stroke="#e63b2e" stroke-width="9"'))
  +g(200,112,1,l('M0 0 L-34 -46','#d5dce6',11)+l('M0 0 L-6 30','#ff7466',9)+c(-10,46,14,'none','stroke="#ff7466" stroke-width="9"')+c(0,0,5,'#6b7386'))},
 trolde:()=>sk(120,212,100)+g(86,150,1,l('M-24 6 L-44 -12','#7cbb72',17)+e(0,16,37,42,'#b5623a')+p('M4 -26 q36 8 33 46 q-4 34 -30 38z','#964c2a')+r(-24,50,20,12,'#5f9a5a',6)+r(6,50,20,12,'#5f9a5a',6))+g(84,88,1.35,F.trold)+l('M112 148 L146 142','#7cbb72',17)+l('M144 144 L176 146','#5a3a24',9)+e(196,148,34,11,'#2b2f3d')+e(196,145,28,7,'#4a4f5e')
  +e(196,70,30,11,'#d9954a')+e(196,66,28,9.5,'#f2c878')+l('M178 96 q-6 12 0 24 M212 96 q6 12 0 24','#a9b8c9',5)+l('M170 210 L222 196 M170 196 L222 210','#7a4b2a',11)+p('M176 200 q-8 -22 10 -40 q2 12 10 14 q4 -8 2 -16 q24 18 16 42z','#ff7a1a')+p('M186 200 q-2 -12 8 -22 q12 10 10 22z','#ffd23f'),
 braet:()=>{let s=sk(116,212,92)+r(24,58,176,138,'#2f6fd0',12)+r(186,58,14,138,'#1f4f9c',7)+r(14,190,198,18,'#1f4f9c',7);const f=['.','.','.','g','.','g','r','r','r','g','g','r'];
  f.forEach((k,n)=>{const x=48+(n%4)*42,y=84+Math.floor(n/4)*42;s+=c(x,y,17,k=='r'?'#e63b2e':k=='g'?'#ffd23f':'#cfe6ff')+(k=='.'?'':c(x,y,10,k=='r'?'#ff7466':'#ffe99a'))});
  return s+c(132,30,20,'#e63b2e')+c(132,30,12,'#ff7466')+l('M132 54 v10','#fff',6)+g(212,172,1,p('M-22 36 q0 -12 8 -16 q2 -22 -6 -32 l-14 6 l-6 -10 q16 -26 34 -26 l4 -8 l8 10 q18 22 10 60 q8 4 8 16z','#fff')+p('M4 -40 q18 24 10 60 q8 4 8 16 h-16z','#cfd6e2')+oeje(-6,-20,3.4)+r(-26,34,52,11,'#cfd6e2',4))},
 hovedbrud:()=>{const bil=(x,y,b,h,k,m)=>r(x+3,y+4,b,h,'#17324a',11,'opacity=".25"')+r(x,y,b,h,k,11)+(b>h?r(x+b*.22,y+6,b*.5,h-12,m,6)+r(x+b*.62,y+7,b*.13,h-14,'#dff3fb',3)+r(x+b*.17,y+7,b*.1,h-14,'#dff3fb',3):r(x+6,y+h*.22,b-12,h*.5,m,6)+r(x+7,y+h*.18,b-14,h*.12,'#dff3fb',3)+r(x+7,y+h*.66,b-14,h*.1,'#dff3fb',3));
  return r(10,20,204,196,'#5b6070',16)+r(20,30,184,176,'#8d93a1',9)+r(200,96,30,46,'#8d93a1')+l('M66 34 V202 M112 34 V202 M158 34 V202','#a9aebb',3)+bil(118,84,40,58,'#3d7fd9','#2b60ad')+bil(24,34,86,38,'#ffd23f','#e0ab10')+bil(24,152,40,50,'#9d4edd','#7b34b8')+bil(72,160,126,38,'#3fae55','#2c8a40')+bil(164,34,36,56,'#ff8fab','#e46f8d')+bil(24,97,90,44,'#e63b2e','#b8261c')+g(66,119,.5,F.bjoern)+l('M174 119 H222 M208 104 L224 119 L208 134','#fff',9)},
 bank:()=>{const gem=(x,y,s,ro=0)=>g(x,y,s,p('M-13 -6 L-6 -15 H6 L13 -6 L0 13z','#8fe3ff')+p('M0 -15 H6 L13 -6 L0 13z','#4fb6e6')+l('M-12 -6 H12','#fff',2.4),ro);
  return sk(124,212,104)
  +g(84,214,1,p('M-72 0 L-60 -72 L-20 -116 L34 -104 L68 -50 L62 0z','#9aa3bf')+p('M34 -104 L68 -50 L62 0 H8 L22 -62z','#6f7890')+p('M-20 -116 L34 -104 L22 -62 L-32 -74z','#c3cadb')+gem(-34,-40,1.25,-12)+gem(30,-28,1,10)+gem(-2,-84,.85)+l('M-6 -60 l10 16 l-12 14 l8 16','#4a5166',4))
  +g(112,74,1,p('M0 -22 L5 -6 L22 -8 L9 3 L16 19 L0 10 L-16 19 L-9 3 L-22 -8 L-5 -6z','#ffd23f')+c(0,0,5,'#fff'))
  +g(120,34,1,c(0,0,25,'#e0a110')+c(0,0,20,'#ffc21f')+c(0,0,13,'#ffe06a')+l('M-10 -13 q6 -6 13 -6','#fff',3.5))
  +g(184,138,1.08,r(-18,24,36,46,'#3d7fd9',13)+F.barn+p('M-28 -6 Q-27 -36 0 -35 Q27 -36 28 -6z','#ffc21f')+r(-33,-10,66,8,'#e0a110',4))
  +g(160,150,1,l('M0 0 L-34 -62','#8a5a2b',10)+l('M-62 -52 Q-44 -74 -10 -74','#6b7386',13)+l('M-58 -53 Q-44 -69 -16 -71','#aab3c7',4)+c(0,0,9,'#f6c9a0'))},
 rydop:()=>sk(124,212,90)+e(124,122,90,27,'#7a4b26')
  +g(82,98,1.25,F.bjoern)+g(166,98,1,p('M-24 -44 h44 q6 0 6 6 v74 h-50z','#3d7fd9')+p('M-24 -44 h9 v80 h-9z','#2b60ad')+c(6,-10,12,'#ffd23f'),12)
  +g(136,34,1,c(0,0,29,'#fff')+p('M0 0 L-29 0 A29 29 0 0 1 -14.5 -25.1z','#e63b2e')+p('M0 0 L14.5 -25.1 A29 29 0 0 1 29 0z','#3da9fc')+p('M0 0 L14.5 25.1 A29 29 0 0 1 -14.5 25.1z','#ffd23f')+c(0,0,6,'#fff')+l('M-16 -14 q5 -7 12 -9','#fff',4),-12)
  +g(212,44,.9,c(-8,4,17,'#e63b2e')+c(8,4,17,'#d8302a')+l('M0 -8 q0 -10 6 -15','#6b4226',5)+e(14,-19,10,5,'#4caf50')+c(-13,-3,4.5,'#ff9c90'))
  +g(0,0,1,p('M34 122 Q124 166 214 122 L196 204 Q124 224 52 204z','#d99a4e')+p('M124 144 Q176 143 214 122 L196 204 Q164 214 124 214z','#c4853c')+l('M43 156 Q124 192 205 156 M48 180 Q124 212 200 180','#a86a2c',5)+l('M80 142 L88 210 M124 147 V213 M168 142 L160 210','#a86a2c',5)+l('M34 122 Q124 166 214 122','#efb972',12)),
 rundt:()=>{let s=sk(116,206,106)+p('M116 74 L228 134 L116 200 L4 134z','#e9f4e4')+p('M4 134 L116 200 V212 L4 146z','#c9b48a')+p('M228 134 L116 200 V212 L228 146z','#a8936a')+p('M116 104 L172 134 L116 168 L60 134z','#7fcf6a');const f=['#e63b2e','#ffd23f','#3da9fc','#ff8fab','#3fae55','#ff8c1a'];
  const k=(ax,ay,bx,by,cx,cy,dx,dy,o)=>{for(let n=0;n<4;n++){const a=n/4+.02,b=(n+1)/4-.02,L=(u,v,t)=>(u+(v-u)*t).toFixed(1);s+=p(`M${L(ax,bx,a)} ${L(ay,by,a)} L${L(ax,bx,b)} ${L(ay,by,b)} L${L(cx,dx,b)} ${L(cy,dy,b)} L${L(cx,dx,a)} ${L(cy,dy,a)}z`,f[(n+o)%6])}};
  k(12,134,116,79,56,134,116,102,0);k(116,79,220,134,116,102,176,134,3);k(220,134,116,195,176,134,116,170,1);k(116,195,12,134,116,170,56,134,4);
  s+=g(70,112,1,e(0,38,20,9,'#1f4f9c')+p('M-18 36 q14 -20 9 -44 h18 q-5 24 9 44z','#3d7fd9')+c(0,-20,20,'#3d7fd9')+c(-6,-26,6,'#9cc6fa'));
  const t=(x,y,q,ro)=>g(x,y,1,r(-27,-27,54,54,'#fff',11)+r(-27,17,54,10,'#d5dce6',5)+q.map(([a,b])=>c(a,b,5.6,'#2a2433')).join(''),ro);
  return s+t(146,56,[[-13,-13],[13,-13],[0,0],[-13,13],[13,13]],-14)+t(182,102,[[-12,-12],[0,0],[12,12]],12)},
};
// arbejderen: en muldvarp... gravende bæver med hjelm og pensel, og det lave hegn
const BAEVER_KROP=()=>e(-28,46,20,11,'#6b4226','transform="rotate(-24 -28 46)"')+l('M-20 18 L-32 36','#a9714a',13)+e(0,30,25,30,'#a9714a')+e(0,36,15,20,'#e2b783')+r(-20,54,18,10,'#6b4226',5)+r(4,54,18,10,'#6b4226',5)+c(0,-10,25,'#a9714a')+e(0,0,14,10,'#e2b783')+oeje(-9,-11,4)+oeje(9,-11,4)+e(0,-4,6,4,'#2a2433')+r(-5,5,10,9,'#fff',2)+l('M0 6 v7','#c9ced8',1.6)+p('M-27 -18 q0 -28 27 -28 q27 0 27 28z','#ffc21f')+r(-31,-21,62,8,'#e09d00',4)+r(-5,-47,10,28,'#ffe08a',4);
const HEGN=()=>{let s='';[14,112,210].forEach(x=>s+=r(x,176,12,40,'#6b7183',4)+c(x+6,172,8,'#ffc21f'));s+=r(8,184,222,19,'#fff',5);for(let k=0;k<7;k++)s+=p(`M${14+k*32} 203 l12 -19 h15 l-12 19z`,'#e8584c');return s};
const BAEVER_MALER=()=>l('M20 18 L42 8','#a9714a',13)+l('M34 24 L58 -26','#c9954f',7)+l('M56 -22 L62 -34','#c9ced8',12)+p('M50 -30 q2 -22 20 -24 q6 14 -6 28z','#ff5fa2');
const BAEVER_VINK=()=>l('M20 16 L44 -18','#a9714a',13)+c(46,-22,8,'#a9714a');

/* ---------- De fire første er tegnet i dele fra begyndelsen ---------- */
const del=(tegning,o,ned,gor,x={})=>({tegning,o,ned,gor,...x});
const DELE={
 orm(){const f=['#e63b2e','#ff8c1a','#ffd23f','#4caf50','#3da9fc','#8a63d2'],n=46,pt=[],ud=[];
  for(let k=0;k<n;k++){const t=k/(n-1);pt.push([24+t*138,150+Math.sin(t*7.6+2.2)*44*(1-t*.25),11+t*17])}
  // ét stykke pr. farve, så bulen kan løbe gennem ormen
  for(let k=0;k<n;k+=4){const q=pt.slice(k,k+4),i=k/4,[mx,my]=q[Math.floor(q.length/2)];
    ud.push(del(q.map(([x,y,r0])=>c(x.toFixed(1),y.toFixed(1),r0.toFixed(1),f[i%6])+c((x-r0*.25).toFixed(1),(y-r0*.4).toFixed(1),(r0*.3).toFixed(1),'#fff','opacity=".28"')).join(''),[mx,my],'','0%,100%{transform:none}45%{transform:scale(1.22)}',{ms:.42,d:.2+(11-i)*.052}))}
  const [hx,hy]=pt[n-1],dx=hx+26-204,dy=hy+14-88;
  ud.push(del([c(hx+8,hy-4,36,'#e63b2e')+store(hx-2,hy-24,13,4)+store(hx+25,hy-20,13,4),
    del(p(`M${hx+12} ${hy+4} q22 4 32 -8 q2 30 -20 32 q-14 -4 -12 -24z`,'#7a1420')+p(`M${hx+20} ${hy+22} q8 -9 18 -3 q-7 9 -18 3z`,'#ff8fab'),[hx+28,hy+4],'scale(1.35)','0%,100%{transform:none}15%{transform:scale(1.35)}28%{transform:scaleY(.15)}40%{transform:scaleY(.8)}52%{transform:scaleY(.2)}66%{transform:none}',{ms:.8})],
    [hx,hy],'translate(7px,-9px) scale(1.12)','0%,100%{transform:none}18%{transform:translate(7px,-9px) scale(1.12)}34%{transform:scale(.97,1.04)}50%{transform:scale(1.05,.95)}66%{transform:none}',{ms:.8}));
  ud.push(del(g(204,88,1,c(0,0,25,'#d9954a')+c(0,-1,22,'#ff7fb8')+c(0,0,8,'#5a2a3a')+l('M-13 -8 l4 -3 M5 -15 l4 3 M13 3 l-1 5 M-9 12 l5 2 M-16 3 l1 5','#fff',3.4)+l('M-4 -15 l-3 -2 M14 -6 l3 -3','#ffd23f',3.4)),[204,88],
    `translate(${dx*.6}px,${dy*.6}px) scale(.6)`,`0%{transform:none;opacity:1}22%{transform:translate(${dx}px,${dy}px) scale(.35);opacity:1}24%,74%{transform:translate(${dx}px,${dy}px) scale(.2);opacity:0}75%{transform:scale(0);opacity:1}92%{transform:scale(1.15)}100%{transform:none;opacity:1}`,{ms:1,blidt:[.42,0,1,1]}));
  return [sk(120,206,86,16),[...ud,slik(64,56,'#3da9fc',1.15,-20)+slik(122,40,'#ffd23f',1.15,15)]]},
 klokker(){const k=(x,y,s,f,m,i,ro=0)=>del(g(x,y,s,c(0,74,10,'#ffd23f')+p('M-10 0 h20 q14 10 15 38 q2 18 13 30 h-76 q11 -12 13 -30 q1 -28 15 -38z',f)+p('M4 0 h6 q14 10 15 38 q2 18 13 30 h-26 q-4 -40 -8 -68z',m)+r(-40,64,80,10,m,5)+r(-5,-12,10,14,'#5a3a24',3)),[x,y],
    `rotate(${i%2?-20:20}deg)`,`0%,100%{transform:rotate(${ro}deg)}15%{transform:rotate(-26deg)}38%{transform:rotate(22deg)}58%{transform:rotate(-14deg)}78%{transform:rotate(8deg)}`,{ms:.9,d:i*.09,hvil:`rotate(${ro}deg)`});
  const n=(x,y,s,i)=>del(node(x,y,'#2a2e55',s),[x,y],'translateY(-16px)','0%{transform:none;opacity:1}55%{transform:translateY(-46px);opacity:1}72%{transform:translateY(-58px);opacity:0}73%{transform:translateY(10px);opacity:0}100%{transform:none;opacity:1}',{ms:.95,d:i*.15,blidt:[0,0,.58,1]});
  return [sk(120,212,100),[r(16,34,14,176,'#8a5a3c',4)+r(210,34,14,176,'#6f4629',4)+l('M30 72 L58 42 M210 72 L182 42','#8a5a3c',8),
    k(66,52,1.02,'#e63b2e','#b8261c',0,10),k(118,52,.82,'#ffb703','#d99400',1),k(162,52,.68,'#3fae55','#2c8a40',2),k(195,52,.52,'#3d7fd9','#2b60ad',3),r(6,24,228,18,'#a9785a',5),n(110,178,1.1,0),n(164,196,.95,1)]]},
 hul(){const f=(x,y,i,s)=>{const a=`translate(${120-x}px,${174-y}px)`;return del(s,[x,y],`translate(${(120-x)*.6}px,${(174-y)*.6}px) rotate(50deg) scale(.55)`,
    `0%{transform:none;opacity:1}10%{transform:translateY(-10px)}36%{transform:${a} rotate(200deg) scale(.12);opacity:1}37%{transform:${a} rotate(200deg) scale(0);opacity:0}72%{transform:${a} scale(0);opacity:0}73%{transform:translateY(-30px) scale(.3);opacity:0}88%{transform:translateY(4px) scale(1.06);opacity:1}100%{transform:none;opacity:1}`,{ms:1.15,d:i*.07,blidt:[.5,0,.8,.6]})};
  return ['',[del(e(120,166,102,42,'#3a3f55')+e(120,170,94,36,'#0c0a14')+l('M44 176 q36 26 90 25','#8b5cf6',5)+l('M196 164 q-10 -16 -34 -22','#8b5cf6',5),[120,168],'scale(1.08,1.12)','0%,100%{transform:none}12%{transform:scale(.95)}42%{transform:scale(1.1,1.16)}58%{transform:scale(1.04)}',{ms:1.15}),
    f(140,46,2,g(140,46,1,p('M-26 -4 h52 v38 h-52z','#e8584c')+r(10,-4,16,38,'#c23b31')+p('M-34 -2 L0 -34 L34 -2z','#5a3a24')+r(-16,8,14,14,'#dff3fb',2),18)),
    f(74,92,0,g(74,92,1.05,r(-44,-24,88,46,'#ffb703',9)+r(-44,-24,88,8,'#ffd96a',5)+[-36,-15,6,27].map(x=>r(x,-12,15,15,'#dff3fb',3)).join('')+hjul(-24,24,11)+hjul(24,24,11),40)),
    f(170,112,1,g(170,112,.92,ko.replace(/<ellipse[^>]*opacity=".18"[^>]*>/,''),-28)),
    f(116,154,3,g(116,154,.8,c(0,-16,18,'#3fa34d')+c(-6,-22,8,'#6fcf7c')+r(-4,0,8,22,'#7a4b2a',2),-24))]]},
 trampolin(){const st=(x,y,s,i)=>del(g(x,y,s,p('M0 -14 L4 -5 L14 -4 L6 3 L9 13 L0 8 L-9 13 L-6 3 L-14 -4 L-4 -5z','#ffd23f')),[x,y],'scale(1.35)','0%,100%{transform:none}40%{transform:scale(1.55) rotate(40deg)}',{ms:.7,d:.22+i*.05,blidt:[0,0,.58,1]});
  return [sk(120,214,88),[l('M52 184 L42 212 M188 184 L198 212 M96 192 L92 214 M144 192 L148 214','#5b6070',8)+e(120,180,88,25,'#ffd23f'),
    del(e(120,177,74,19,'#2f6fd0')+e(120,181,48,10,'#1f4f9c'),[120,170],'translateY(7px) scaleY(1.35)','0%,30%,60%,100%{transform:none}16%,78%{transform:translateY(7px) scaleY(1.35)}22%{transform:translateY(-3px) scaleY(.8)}',{ms:.95}),
    del(l('M106 108 L78 132 L92 146 M134 108 L162 132 L148 146','#f6c9a0',14)+l('M98 70 L62 36 M142 70 L178 36','#f6c9a0',13)+p('M97 62 h46 l-4 52 q-19 10 -38 0z','#9d4edd')+l('M99 88 h42','#ffd23f',7)+g(120,40,1.05,F.barn)+c(96,20,9,'#6b3f24')+c(144,20,9,'#6b3f24'),[120,150],'translateY(14px) scale(1.1,.78)',
      '0%{transform:none}16%{transform:translateY(12px) scale(1.08,.84)}48%{transform:translateY(-62px) scale(.96,1.06)}78%{transform:translateY(8px) scale(1.05,.9)}90%{transform:translateY(-6px)}100%{transform:none}',{ms:.95,blidt:[.3,.3,.6,.8]}),
    st(38,86,1.3,0),st(204,86,1.3,1),st(30,34,.9,2),st(212,34,.9,3)]]},
};

/* ---------- Bevægelsen i resten: dele er numre på motivets yderste elementer, i den rækkefølge de tegnes ---------- */
const K=(navn,ix,o,ned,gor,x={})=>({navn,ix,o,ned,gor,...x});
const hop=(h,r=0)=>`0%,100%{transform:none}14%{transform:translateY(4px) scale(1.05,.9)}38%{transform:translateY(-${h}px) rotate(${r}deg)}62%{transform:translateY(3px) scale(1.04,.93)}80%{transform:translateY(-${h/4}px)}`;
const roeg='0%{transform:none;opacity:1}55%{transform:translate(8px,-26px) scale(1.35);opacity:0}56%{transform:translateY(12px) scale(.4);opacity:0}100%{transform:none;opacity:1}';
const vift=(a)=>`0%,100%{transform:none}18%{transform:rotate(${-a}deg)}40%{transform:rotate(${a}deg)}62%{transform:rotate(${-a*.6}deg)}82%{transform:rotate(${a*.3}deg)}`;
const pop='0%,100%{transform:none}35%{transform:scale(1.4)}65%{transform:scale(.92)}';
const BEVAEGELSE={
 bank:{dele:[K('klump','1',[84,214],'scale(1.05,.94)','0%,34%,100%{transform:none}42%{transform:scale(1.06,.93)}56%{transform:scale(.98,1.02)}'),K('gnist','2',[112,74],'scale(1.6) rotate(20deg)','0%,100%{transform:none}30%{transform:scale(.3)}42%{transform:scale(1.7) rotate(25deg)}60%{transform:scale(.9)}'),
  K('moent','3',[120,34],'scale(1.28)',pop,{d:.45}),K('barn','4',[184,214],'translateY(-5px) scale(1.04)',hop(8,-3),{d:.1}),K('hakke','5',[160,150],'rotate(-24deg)','0%,100%{transform:none}20%{transform:rotate(36deg)}38%{transform:rotate(-26deg)}52%{transform:rotate(8deg)}')]},
 rydop:{dele:[K('bamse','2',[82,130],'translateY(-7px) scale(1.06)',hop(12,-5),{d:.3}),K('bold','4',[136,34],'translate(-10px,62px)','0%{transform:none;opacity:1}12%{transform:translateY(-8px)}42%{transform:translate(-12px,118px) scale(.9);opacity:1}43%,70%{transform:translate(-12px,118px) scale(0);opacity:0}71%{transform:translateY(-14px) scale(0);opacity:1}88%{transform:scale(1.12)}100%{transform:none;opacity:1}'),K('aeble','5',[212,44],'translate(-40px,50px)','0%{transform:none;opacity:1}12%{transform:translateY(-8px)}42%{transform:translate(-56px,112px) scale(.9);opacity:1}43%,70%{transform:translate(-56px,112px) scale(0);opacity:0}71%{transform:translateY(-14px) scale(0);opacity:1}88%{transform:scale(1.12)}100%{transform:none;opacity:1}',{d:.12}),
  K('kurv','6',[124,212],'scale(1.05,.94)','0%,34%{transform:none}46%{transform:scale(1.06,.92)}60%{transform:scale(.98,1.03)}74%,100%{transform:none}')]},
 dog:{sky:'1',dele:[K('mand','0',[46,190],'translateY(-12px) rotate(-8deg)',hop(16,-8)),
  K('hund','2-16',[140,206],'translate(9px,-5px) rotate(-5deg)','0%,100%{transform:none}15%{transform:translate(-8px,3px)}40%{transform:translate(12px,-14px) rotate(-7deg)}60%{transform:translate(8px,2px) rotate(4deg)}78%{transform:translate(4px,-6px)}',{i:[K('hale','2',[96,146],'rotate(-24deg)',vift(26)),K('oere','9',[146,92],'rotate(26deg)',vift(-18))]})]},
 pixel:{saet:d=>d.splice(12,0,'<rect x="138" y="142" width="44" height="44" rx="4" fill="#4caf50"/>'),dele:[K('felt','12',[160,164],'opacity:1','0%,22%{opacity:0;transform:scale(.2)}48%,86%{opacity:1;transform:none}100%{opacity:0;transform:none}',{skjult:1}),
  K('pensel','13',[186,120],'translate(-14px,30px) rotate(-8deg)','0%,100%{transform:none}20%{transform:translate(-26px,24px)}32%{transform:translate(-4px,30px)}44%{transform:translate(-24px,38px)}58%{transform:translate(-8px,34px)}')]},
 saft:{dele:[K('hoved','2',[120,116],'translateY(4px) scale(1.05,.95)',vift(6)),K('fv','4',[58,108],'rotate(20deg)','0%,100%{transform:none}20%,60%{transform:rotate(22deg)}40%{transform:rotate(10deg)}'),K('fh','5',[184,108],'rotate(-20deg)','0%,100%{transform:none}20%,60%{transform:rotate(-22deg)}40%{transform:rotate(-10deg)}'),
  K('saft','12',[120,174],'scaleY(1.28)','0%{transform:none}14%{transform:scaleY(.08)}65%{transform:scaleY(1.25)}100%{transform:none}')]},
 hule:{dele:[K('raev','8-9',[108,206],'translateY(-5px) scale(1.12)',hop(12)),K('brik','10',[196,86],'translate(-64px,48px) rotate(-14deg) scale(1.29)','0%,100%{transform:none}12%{transform:translate(6px,-8px) rotate(6deg)}38%,78%{transform:translate(-64px,48px) rotate(-14deg) scale(1.29)}46%{transform:translate(-64px,48px) rotate(-14deg) scale(1.36)}')]},
 regn:{dele:[K('bler','7-12,16-24',[78,20],'translateY(3px)',vift(3)),K('fald','13-15',[118,82],'translate(50px,52px)','0%{transform:none;opacity:1}14%{transform:translateY(-5px)}40%{transform:translate(50px,56px);opacity:1}60%{transform:translate(50px,62px);opacity:0}61%{transform:scale(0);opacity:0}100%{transform:none;opacity:1}'),K('svar','30',[208,54],'scale(1.6)',pop,{d:.35}),K('ugle','38',[36,206],'translateY(-6px) rotate(-8deg) scale(1.08)',hop(14,-6),{d:.2}),K('kurv','31-36',[172,208],'scale(1.06,.94)','0%,34%,100%{transform:none}46%{transform:scale(1.08,.9)}66%{transform:scale(.97,1.05)}')]},
 indkoeb:{alt:K('vogn','',[122,210],'translateX(7px) rotate(3deg)','0%,100%{transform:none}18%{transform:translateX(-10px) rotate(-5deg)}48%{transform:translateX(12px) rotate(4deg)}72%{transform:translateX(-3px) rotate(-1deg)}'),dele:[K('a','1',[88,100],'translateY(-14px) rotate(-10deg)',hop(22,-14)),K('b','2',[140,100],'translateY(-16px) rotate(10deg)',hop(26,16),{d:.1}),K('c','3',[172,100],'translateY(-12px) rotate(14deg)',hop(20,20),{d:.18}),K('e','4',[116,96],'translateY(-18px)',hop(30,-8),{d:.05})]},
 fisk:{dele:[K('stang','2-4',[112,112],'rotate(-9deg)','0%,100%{transform:none}22%{transform:rotate(13deg)}48%{transform:rotate(-12deg)}72%{transform:rotate(4deg)}',{i:[K('fisk','4',[197,72],'rotate(24deg)',vift(24))]}),K('svane','5',[74,142],'rotate(-7deg)','0%,100%{transform:none}22%{transform:rotate(6deg)}48%{transform:rotate(-8deg)}'),K('boelge','9',[116,196],'translateX(8px)','0%,100%{transform:none}30%{transform:translateX(-10px)}70%{transform:translateX(10px)}')]},
 gaard:{sky:'1',dele:[K('traktor','2-20',[48,184],'rotate(-7deg)','0%,100%{transform:none}14%{transform:translateX(-5px)}32%{transform:translateX(4px) rotate(-7deg)}50%{transform:none}64%{transform:translateY(-3px)}78%{transform:none}88%{transform:translateY(-2px)}',{i:[K('roeg','8-9',[126,50],'translateY(-9px) scale(1.25)',roeg)]}),K('ko','21',[182,180],'translateY(-12px)',hop(18),{d:.12}),K('gulerod','26-27',[106,220],'translateY(-22px) rotate(-8deg)','0%,100%{transform:none}18%{transform:scale(1.05,.92)}42%{transform:translateY(-34px) rotate(-14deg)}66%{transform:translateY(-28px) rotate(12deg)}',{d:.1})]},
 borg:{saet:d=>d.splice(17,0,'<path d="M88 212 v-38 q18 -26 36 0 v38z" fill="#24160d"/>'),dele:[K('port','18-19',[106,160],'scaleY(.3)','0%,100%{transform:none}25%,70%{transform:scaleY(.25)}'),K('flag','24',[108,18],'scaleX(1.2) skewY(-10deg)','0%,100%{transform:none}20%{transform:skewY(-12deg) scaleX(1.1)}40%{transform:skewY(10deg) scaleX(.9)}60%{transform:skewY(-8deg)}80%{transform:skewY(5deg)}'),K('vagt','25',[192,206],'translateY(-9px) rotate(6deg)',hop(16,7)),K('guld','32-35',[108,214],'scale(1.28)',pop,{d:.25})]},
 aos:{dele:[K('taarn','1-10',[42,212],'rotate(-4deg)','0%,28%,100%{transform:none}38%{transform:rotate(-4deg)}50%{transform:rotate(2deg)}64%{transform:rotate(-2deg)}'),K('vinge','11-12',[152,92],'rotate(-20deg)','0%,100%{transform:none}18%{transform:rotate(-22deg)}38%{transform:rotate(12deg)}58%{transform:rotate(-18deg)}78%{transform:rotate(6deg)}'),K('hale','13-14',[200,190],'rotate(10deg)',vift(8)),K('hoved','20-31',[138,112],'rotate(-7deg)','0%,100%{transform:none}18%{transform:rotate(9deg)}38%,66%{transform:rotate(-7deg)}',{i:[K('ild','30-31',[86,97],'scale(1.4)','0%,100%{transform:none}14%{transform:scale(0)}36%{transform:scale(1.55,1.4)}48%{transform:scale(1.3)}60%{transform:scale(1.5)}')]})]},
 tog:{dele:[K('roedt','32-33',[130,100],'translateX(-9px)','0%,100%{transform:none}50%{transform:translateX(-12px)}70%{transform:translateX(-10px) translateY(-2px)}'),K('blaat','34',[36,150],'translateY(9px)','0%,100%{transform:none}50%{transform:translateY(12px)}'),K('skinne','35',[146,216],'translate(4px,-22px) rotate(4deg)','0%,100%{transform:none}26%,80%{transform:translate(4px,-22px) rotate(4deg)}'),K('hammer','36',[120,166],'translateY(18px)','0%,24%,100%{transform:none}36%{transform:translateY(20px)}48%{transform:translateY(-8px)}60%{transform:translateY(20px)}74%{transform:translateY(-4px)}')]},
 express:{alt:K('lok','',[120,204],'translateX(-8px) scale(1.02,.97)','0%,100%{transform:none}14%{transform:translateX(6px)}34%{transform:translate(-8px,-3px)}46%{transform:translate(-9px,0)}58%{transform:translate(-9px,-3px)}72%{transform:translate(-6px,0)}'),dele:[K('roeg','2-4',[56,56],'translateY(-8px) scale(1.2)',roeg),K('skorsten','5-6',[56,98],'scale(1.12,.84)','0%,100%{transform:none}15%,45%{transform:scale(1.14,.8)}30%,60%{transform:scale(.95,1.08)}'),K('stang','33',[118,186],'translate(-6px,-5px)','0%,100%{transform:none}12%,62%{transform:translate(-6px,-5px)}25%,75%{transform:translate(0,-7px)}37%,87%{transform:translate(6px,3px)}50%{transform:none}')]},
 fabrik:{dele:[K('roeg','5-6',[38,30],'translateY(-7px) scale(1.25)',roeg),K('hjul','8-15',[38,106],'rotate(32deg)','0%{transform:none}100%{transform:rotate(180deg)}'),K('bil','28',[92,160],'translateX(9px)','0%,100%{transform:none}30%{transform:translateX(12px)}60%{transform:translate(12px,-5px)}'),K('bamse','29',[151,160],'translateY(-9px) scale(1.05)',hop(16,8),{d:.08}),K('raket','30',[209,164],'translateY(-16px)','0%{transform:none;opacity:1}16%{transform:translateY(4px) scale(1.08,.9)}48%{transform:translateY(-78px);opacity:1}56%{transform:translateY(-92px);opacity:0}57%{transform:translateX(26px);opacity:0}100%{transform:none;opacity:1}')]},
 dj:{dele:[K('lysa','2,4,7,9',[120,180],'opacity:.35','0%,40%,80%,100%{opacity:1}20%,60%{opacity:.3}'),K('lysb','3,5,6,8',[120,180],'','0%,20%,60%,100%{opacity:1}40%,80%{opacity:.3}'),K('froe','10-12',[48,150],'translateY(-13px) rotate(-7deg)',hop(20,-8)),K('gris','13-15',[192,150],'translateY(-13px) rotate(7deg)',hop(20,8),{d:.2}),K('bjoern','16-21',[120,154],'translateY(5px) scale(1.06,.92)',hop(14),{d:.1}),K('n1','22',[24,44],'translateY(-9px) rotate(-12deg)',vift(18)),K('n2','23',[206,40],'translateY(-9px) rotate(12deg)',vift(-18))]},
 race:{dele:[K('flag','1-2',[136,126],'rotate(13deg)',vift(13)),K('pokal','3',[48,112],'translateY(-9px) scale(1.12)',hop(16)),K('bil','4-21',[56,206],'translateX(-7px) rotate(-6deg)','0%,100%{transform:none}18%{transform:translateX(-14px)}40%{transform:translateX(9px) rotate(-7deg)}60%{transform:translateX(8px)}72%{transform:translate(5px,-3px)}84%{transform:translateX(2px)}')]},
 pizza:{dele:[K('stykke','20',[124,156],'translate(13px,11px) rotate(5deg)','0%,45%,100%{transform:none}66%,82%{transform:translate(20px,15px) rotate(7deg)}'),K('hjul','21',[174,78],'translate(-34px,34px)','0%,100%{transform:none}14%{transform:translate(-62px,54px)}30%{transform:translate(12px,72px)}40%{transform:translate(-62px,54px)}54%{transform:translate(-20px,104px)}')]},
 mine:{dele:[K('guld','5',[28,166],'scale(1.25)',pop,{d:.45}),K('guldh','6',[217,108],'scale(1.25)',pop,{d:.55}),K('dino','8-15',[150,190],'translateY(-16px) scale(1.08)','0%,24%,100%{transform:none}44%{transform:translateY(-22px) scale(1.1)}60%{transform:translateY(-14px) scale(1.06)}78%{transform:translateY(-20px) scale(1.08)}',{i:[K('kaebe','8-9',[116,164],'rotate(16deg)','0%,40%,100%{transform:none}52%,76%{transform:rotate(18deg)}64%{transform:rotate(2deg)}')]}),
  K('krop','16-26',[66,212],'translateY(4px) scale(1.05,.93)','0%,100%{transform:none}14%,40%,66%{transform:translateY(4px) rotate(-4deg)}27%,53%,80%{transform:rotate(4deg)}'),K('kv','27',[44,190],'translate(-6px,-14px)','0%,100%{transform:none}14%,40%,66%{transform:translate(-4px,-26px)}27%,53%,80%{transform:translate(4px,6px)}'),K('kh','28',[90,190],'translate(8px,-20px)','0%,100%{transform:none}14%,40%,66%{transform:translate(6px,6px)}27%,53%,80%{transform:translate(4px,-28px)}')]},
 bane:{dele:[K('vogn','9',[76,150],'translate(-8px,-12px) rotate(14deg)','0%{transform:none;opacity:1}10%{transform:translate(-14px,-16px) rotate(16deg)}26%{transform:translate(66px,8px) scale(.78)}35%{transform:translate(114px,-32px) rotate(-90deg) scale(.7)}44%{transform:translate(78px,-76px) rotate(-180deg) scale(.7)}53%{transform:translate(38px,-32px) rotate(-270deg) scale(.7)}62%{transform:translate(80px,8px) rotate(-360deg) scale(.78);opacity:1}72%{transform:translate(150px,8px) rotate(-360deg) scale(.8);opacity:0}73%{transform:translate(-40px,-60px) rotate(40deg) scale(.7);opacity:0}80%{opacity:1}100%{transform:none;opacity:1}',{ms:1.5,blidt:[0,0,1,1]})]},
 eventyr:{dele:[K('skelet','1',[186,206],'rotate(9deg) translateX(3px)','0%,40%,100%{transform:none}50%{transform:translate(8px,-14px) rotate(20deg)}62%{transform:translate(4px,0px) rotate(-12deg)}76%{transform:rotate(9deg)}88%{transform:rotate(-4deg)}'),K('trold','2',[62,206],'translate(-3px,3px) rotate(-6deg)','0%,100%{transform:none}14%{transform:rotate(-8deg)}30%{transform:translateX(4px) rotate(6deg)}52%{transform:none}'),
  K('stav','3',[84,150],'rotate(-22deg)','0%,100%{transform:none}14%{transform:rotate(-26deg)}30%{transform:rotate(24deg)}54%{transform:none}'),K('ild','4',[136,64],'translate(-14px,-4px) scale(1.3)','0%{transform:none;opacity:1}14%{transform:translate(-16px,-4px) scale(1.25)}40%{transform:translate(42px,48px) scale(1.1);opacity:1}47%{transform:translate(46px,52px) scale(1.7);opacity:0}48%,68%{transform:translate(-20px,8px) scale(0);opacity:0}69%{transform:translate(-20px,8px) scale(0);opacity:1}88%{transform:scale(1.15)}100%{transform:none;opacity:1}')]},
 frisoer:{dele:[K('hoved','1-4',[102,206],'translateY(3px) scale(1.03,.95)','0%,100%{transform:none}20%,52%{transform:rotate(-3deg)}36%,70%{transform:rotate(3deg)}'),K('tot','5',[196,40],'translate(4px,-12px) scale(1.2)','0%{transform:none;opacity:1}30%{transform:translate(6px,-14px) rotate(60deg)}62%{transform:translate(18px,60px) rotate(200deg);opacity:1}74%{transform:translate(20px,90px) rotate(240deg);opacity:0}75%{transform:translate(-30px,30px) scale(.3);opacity:0}100%{transform:none;opacity:1}'),
  K('klingen','6',[200,112],'rotate(13deg)','0%,28%,56%,100%{transform:none}14%,42%,70%{transform:rotate(13deg)}'),K('klinge','7',[200,112],'rotate(-13deg)','0%,28%,56%,100%{transform:none}14%,42%,70%{transform:rotate(-13deg)}')]},
 trolde:{dele:[K('trold','1-2',[86,212],'scale(1.05,.94)','0%,100%{transform:none}18%{transform:scale(1.05,.93)}42%{transform:scale(.97,1.05)}70%{transform:none}'),K('pande','3-6',[112,148],'rotate(5deg)','0%,100%{transform:none}22%{transform:rotate(7deg)}40%{transform:rotate(-9deg)}60%{transform:none}'),K('kage','7-8',[196,68],'translateY(75px)','0%,100%{transform:none}20%{transform:translateY(80px)}30%{transform:translateY(68px)}62%{transform:translateY(-34px) scaleY(-1)}'),K('damp','9',[196,108],'opacity:0','0%,100%{opacity:1}14%,60%{opacity:0}'),K('ild','11-12',[194,202],'scale(1.1,1.3)','0%,100%{transform:none}20%,60%{transform:scale(1.12,1.3)}40%,80%{transform:scale(.94,.9)}')]},
 braet:{dele:[K('streg','26',[132,60],'opacity:0','0%,100%{opacity:1}12%,80%{opacity:0}'),K('brik','24-25',[132,30],'translateY(54px)','0%{transform:none;opacity:1}10%{transform:translateY(-6px)}34%{transform:translateY(54px)}44%{transform:translateY(42px)}54%,74%{transform:translateY(54px);opacity:1}82%{transform:translateY(54px);opacity:0}83%{transform:translateY(-16px);opacity:0}100%{transform:none;opacity:1}'),K('hest','27',[212,214],'translateY(-9px) rotate(-10deg)',hop(20,-10),{d:.2})]},
 hovedbrud:{dele:[K('blaa','4-8',[138,113],'translateY(-48px)','0%,100%{transform:none}22%,78%{transform:translateY(-48px)}'),K('pil','35',[198,119],'translateX(7px)','0%,100%{transform:none;opacity:1}30%,80%{opacity:0}'),K('roed','29-34',[69,119],'translateX(5px)','0%,20%{transform:none;opacity:1}28%{transform:translateX(-4px)}58%{transform:translateX(112px);opacity:1}70%{transform:translateX(126px);opacity:0}80%{transform:translateX(-10px);opacity:0}100%{transform:none;opacity:1}')]},
 rundt:{dele:[K('brik','21',[70,150],'translateY(4px) scale(1.12,.84)','0%,100%{transform:none}16%{transform:translate(13px,-26px)}28%{transform:translate(24px,-13px)}44%{transform:translate(37px,-40px)}56%,76%{transform:translate(48px,-27px)}'),K('t1','22',[146,56],'rotate(38deg) scale(.88)','0%,100%{transform:none}14%{transform:scale(1.08,.9)}48%{transform:translateY(-34px) rotate(200deg)}84%{transform:rotate(360deg) scale(1.06,.92)}99.9%{transform:rotate(360deg)}'),K('t2','23',[182,102],'rotate(-38deg) scale(.88)','0%,100%{transform:none}14%{transform:scale(1.08,.9)}48%{transform:translateY(-30px) rotate(-200deg)}84%{transform:rotate(-360deg) scale(1.06,.92)}99.9%{transform:rotate(-360deg)}',{d:.1})]},
};
/* ---------- Pladserne. Stederne beholder deres id, så et ikon hører til et sted i verden.js ---------- */
const PLADS={haven:['orm',-12.2,17.2],gaasedammen:['dog',-18.5,10],bakkegaarden:['pixel',13.8,20.3],tavernaen:['saft',-1,12.9],hallen:['trampolin',8,4.7],boernehaven:['hule',-.3,4.7],
 skolen:['regn',.9,-2.5],kirken:['klokker',14.4,13.1],brugsen:['indkoeb',17.9,8.3],soeen:['fisk',6.7,12.5],bondegaarden:['gaard',-12.9,7.6],borgen:['borg',-10.5,-4.3],ridderlejren:['aos',-7,5.2],
 stationen:['tog',1.2,20],remisen:['express',9.8,25.7],fabrikken:['fabrik',-4.1,24.3],hullet:['hul',-2.3,-12.3],scenen:['dj',21,-10.1],racerbanen:['race',25.9,.3],
 pizzeriaet:['pizza',23,18.5],minen:['mine',-17.8,-2.8],baalhytten:['rydop',7.1,-3.5],legepladsen:['braet',18.1,30],brandstationen:['hovedbrud',15.8,-3.6],gamleskole:['rundt',25.2,12.3],vulkanen:['bank',1.5,-17.3],
 // Under udvikling: ses kun i developer mode
 tivoli:['bane',16.2,-20.6],moellen:['eventyr',-7.4,14],engsoeen:['frisoer',9.6,-9.8]};

/* ---------- Fra tegning og bevægelse til et træ af dele, som ark.js kan måle ---------- */
const splitDele=s=>{const ud=[];let i=0;while(i<s.length){if(s[i]!=='<'){i++;continue}let d=0,j=i;do{const a=s.indexOf('<',j),k=s.indexOf('>',j),t=s.slice(a,k+1);if(t[1]==='/')d--;else if(!t.endsWith('/>'))d++;j=k+1}while(d>0);ud.push(s.slice(i,j));i=j}return ud};
const numre=s=>s?s.split(',').flatMap(x=>{const [a,b=a]=x.split('-').map(Number);return Array.from({length:b-a+1},(_,k)=>a+k)}):[];
const saml=(d,r,ks)=>{const ud=[];let nu,run=[];const slut=()=>{if(run.length){const s=run.map(i=>d[i]).join('');ud.push(nu?{...nu,tegning:nu.i?saml(d,run,nu.i):s}:s)}run=[]};
  r.forEach(i=>{const k=ks.find(q=>numre(q.ix).includes(i));if(k!==nu)slut();nu=k;run.push(i)});slut();return ud};
function ikon(navn){
  if(DELE[navn]){const [skygge,dele]=DELE[navn]();return {skygge,dele}}
  const sp=BEVAEGELSE[navn],d=splitDele(MOTIV[navn]()),nr=sp.sky?+sp.sky:d[0].includes('opacity=".18"')?0:-1;
  if(sp.saet)sp.saet(d);
  const dele=saml(d,d.map((_,i)=>i).filter(i=>i!==nr),sp.dele);
  return {skygge:nr<0?'':d[nr],dele:sp.alt?[{...sp.alt,tegning:dele}]:dele};
}
const baever=()=>[del(BAEVER_MALER(),[20,18],'opacity:0','0%,100%{opacity:0}'),del(BAEVER_VINK(),[20,16],'opacity:1;transform:rotate(18deg)','0%,25%,50%,75%,100%{transform:rotate(-16deg);opacity:1}12.5%,37.5%,62.5%,87.5%{transform:rotate(22deg);opacity:1}',{skjult:1,ms:1.45}),BAEVER_KROP()];
// hele motivet i ét stykke, til den låste udgave
const flad=d=>typeof d==='string'?d:d.skjult?'':`<g transform="${d.hvil?d.hvil.replace('deg)',` ${d.o})`):''}">${Array.isArray(d.tegning)?d.tegning.map(flad).join(''):d.tegning}</g>`;
// Figurerne, der går rundt på kortet: små, med fødderne i nulpunktet og en hvid kant som ikonerne. Ansigterne er de samme som i ikonerne
const hvidKant=s=>`<g stroke="#fff" stroke-width="9" stroke-linejoin="round" stroke-linecap="round">${s}</g>${s}`;
const VANDRER={
 bamse:()=>r(-17,50,15,12,'#8a5a3c',6)+r(2,50,15,12,'#8a5a3c',6)+e(0,30,23,27,'#a9714a')+e(0,36,13,17,'#e9c9a6')+p('M-21 12 q21 12 42 0 v9 q-21 11 -42 0z','#e63b2e')+g(0,-12,.86,F.bjoern)+p('M-25 -24 q25 -30 50 0 l3 6 h-56z','#2f5fb0')+r(-29,-21,58,7,'#1d3f7a',3.5),
 trold:()=>r(-17,50,15,12,'#5f9a5a',6)+r(2,50,15,12,'#5f9a5a',6)+e(0,30,23,27,'#7cbb72')+p('M-19 16 q19 9 38 0 v24 q-19 10 -38 0z','#8a5a3c')+g(0,-12,.86,F.trold),
 bella:()=>l('M18 34 q20 -6 16 -26','#f4e3c1',9)+r(-16,50,14,12,'#e3cda3',6)+r(2,50,14,12,'#e3cda3',6)+e(0,32,22,24,'#f4e3c1')+e(-24,-10,8,17,'#a5683a','transform="rotate(12 -24 -10)"')+e(24,-10,8,17,'#a5683a','transform="rotate(-12 24 -10)"')+c(0,-12,24,'#f4e3c1')+c(11,-16,9,'#d9a066')+oeje(-10,-15,3.6)+oeje(11,-15,3.6)+e(0,-5,5.5,4,'#2a2433')+p('M-4 1 h8 v7 a4 4 0 0 1 -8 0z','#f06a8a')+r(-17,9,34,7,'#e63b2e',3.5)+c(0,17,4,'#ffc21f'),
 baever:()=>BAEVER_KROP()+BAEVER_VINK(),
};
const vandrer=n=>g(0,-45,.72,hvidKant(VANDRER[n]()));
return {PLADS,ikon,motiv:n=>MOTIV[n]?MOTIV[n]():DELE[n]().flat().map(flad).join(''),hegn:HEGN,baever,sat:g,vandrer};
})();

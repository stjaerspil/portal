/* Flere former til kortets ting: runde ting, hegn, blomster, dyr og andet småt. Bygger på motor.js. */
'use strict';
const E=(x,y,rx,ry,c,x2='')=>`<ellipse cx="${f(x)}" cy="${f(y)}" rx="${f(+rx)}" ry="${f(+ry)}" fill="${c}" ${x2}/>`;
const Ci=(x,y,r,c,x2='')=>`<circle cx="${f(x)}" cy="${f(y)}" r="${f(+r)}" fill="${c}" ${x2}/>`;
const gr=(x,y,s,x2='')=>`<g transform="translate(${f(x)},${f(y)})" ${x2}>${s}</g>`;
const paa=(i,j,z,s,x2='')=>{const [x,y]=P(i,j,z);return gr(x,y,s,x2)};          // tegn noget fladt (skærmmål) på et sted på kortet
const sti=a=>'M'+a.map(p=>P(p[0],p[1],p[2]||0).map(f).join(' ')).join('L');
const streg=(a,c,w=3,x2='')=>`<path d="${sti(a)}" fill="none" stroke="${c}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round" ${x2}/>`;
// røg: kun et mærke; kortet tegner selv røgen, der stiger op herfra
const puff=(x,y,sc=1,c='#ffffff')=>`<circle class="roeg" cx="${f(x)}" cy="${f(y)}" r="${f(9*sc)}" fill="${c}"/>`;
const roeg=(i,j,z,sc=1,c='#ffffff')=>{const [x,y]=P(i,j,z);return puff(x,y,sc,c)};
const skygge=(i,j,r=.3)=>{const [x,y]=P(i,j);return E(x,y,r*49,r*28,'#000','opacity=".12"')};

/* Runde ting set skråt fra oven. r er radius i fliser. */
const RX=1.414*C*T,RY=1.414*.5*T;
const skive=(i,j,r,c,z=0,x2='')=>{const [x,y]=P(i,j,z);return E(x,y,r*RX,r*RY,c,x2)};
function cyl(i,j,r,h,c,z=0,top){const [x,y]=P(i,j,z),rx=r*RX,ry=r*RY,H=h*T;
  return `<path d="M${f(x-rx)} ${f(y)} A${f(rx)} ${f(ry)} 0 0 0 ${f(x+rx)} ${f(y)} V${f(y-H)} H${f(x-rx)}Z" fill="${c}"/>`+
    `<path d="M${f(x)} ${f(y+ry)} A${f(rx)} ${f(ry)} 0 0 0 ${f(x+rx)} ${f(y)} V${f(y-H)} H${f(x)}Z" fill="${shade(c,-.2)}"/>`+E(x,y-H,rx,ry,top||shade(c,.25))}
function kegle(i,j,r,h,c,z=0){const [x,y]=P(i,j,z),rx=r*RX,ry=r*RY,H=h*T;
  return `<path d="M${f(x-rx)} ${f(y)} A${f(rx)} ${f(ry)} 0 0 0 ${f(x)} ${f(y+ry)} L${f(x)} ${f(y-H)}Z" fill="${c}"/>`+
    `<path d="M${f(x)} ${f(y+ry)} A${f(rx)} ${f(ry)} 0 0 0 ${f(x+rx)} ${f(y)} L${f(x)} ${f(y-H)}Z" fill="${shade(c,-.22)}"/>`}
// stribet kegle (telttag): n striber i to farver
function stribekegle(i,j,r,h,c1,c2,z=0,n=10){const [x,y]=P(i,j,z),rx=r*RX,ry=r*RY,H=h*T;let s='';
  for(let k=0;k<n;k++){const a0=Math.PI*k/n,a1=Math.PI*(k+1)/n,c=k%2?c2:c1;   // kun forsiden (nederste halvbue) ses
    s+=`<path d="M${f(x-rx*Math.cos(a0))} ${f(y+ry*Math.sin(a0))} L${f(x-rx*Math.cos(a1))} ${f(y+ry*Math.sin(a1))} L${f(x)} ${f(y-H)}Z" fill="${k>=n/2?shade(c,-.18):c}"/>`}
  return s}
const kugle=(i,j,z,r,c)=>{const [x,y]=P(i,j,z);return Ci(x,y,r,c)+Ci(x-r*.3,y-r*.3,r*.4,shade(c,.35))};

/* Småting */
const busk=(i,j,c='#3fa34d',s=1)=>{const [x,y]=P(i,j);return E(x,y,13*s,6*s,'#000','opacity=".12"')+Ci(x-6*s,y-7*s,9*s,c)+Ci(x+6*s,y-8*s,10*s,shade(c,-.08))+Ci(x,y-13*s,9*s,shade(c,.12))};
const blomst=(i,j,c,h=9)=>{const [x,y]=P(i,j);return `<line x1="${f(x)}" y1="${f(y)}" x2="${f(x)}" y2="${f(y-h)}" stroke="#3f8f3f" stroke-width="2"/>`+Ci(x,y-h,3.6,c)+Ci(x,y-h,1.4,'#fff6c2')};
const BLOMSTER=['#ff5fa2','#ffd23f','#ffffff','#ff8c1a','#9d8df1','#e63b2e'];
function bed(i0,j0,i1,j1,jord='#8a5a3c',farver=BLOMSTER){let s=flat(i0,j0,i1,j1,jord),n=0;
  for(let a=i0+.12;a<i1;a+=.22)for(let b=j0+.12;b<j1;b+=.22)s+=blomst(a,b,farver[(n++*7+3)%farver.length],7);return s}
function hegn(i0,j0,i1,j1,c='#ffffff',h=.32,trin=.4){let s='';const L=Math.hypot(i1-i0,j1-j0),n=Math.max(1,Math.round(L/trin));
  s+=ln([i0,j0,h*.9],[i1,j1,h*.9],c,2.5)+ln([i0,j0,h*.45],[i1,j1,h*.45],c,2.5);
  for(let k=0;k<=n;k++){const a=i0+(i1-i0)*k/n,b=j0+(j1-j0)*k/n;s+=ln([a,b,0],[a,b,h],c,3)}return s}
const lygte=(i,j,h=1.1)=>{const [x,y]=P(i,j,h);return ln([i,j,0],[i,j,h],'#3a3f55',3)+`<rect x="${f(x-5)}" y="${f(y-9)}" width="10" height="10" rx="2" fill="#3a3f55"/>`+`<rect class="tw" x="${f(x-3.5)}" y="${f(y-7.5)}" width="7" height="7" rx="1.5" fill="#ffe680"/>`};
const baenk=(i,j,langsI=true)=>langsI?box(i,j,.6,.16,.05,'#a9785a',.14)+box(i,j-.02,.6,.05,.2,'#8a5a3c',.19)+ln([i+.06,j+.14,0],[i+.06,j+.14,.14],'#5a3a24',2.5)+ln([i+.54,j+.14,0],[i+.54,j+.14,.14],'#5a3a24',2.5)
  :box(i,j,.16,.6,.05,'#a9785a',.14)+box(i-.02,j,.05,.6,.2,'#8a5a3c',.19)+ln([i+.14,j+.06,0],[i+.14,j+.06,.14],'#5a3a24',2.5)+ln([i+.14,j+.54,0],[i+.14,j+.54,.14],'#5a3a24',2.5);
const toende=(i,j,c='#a9785a',z=0)=>cyl(i,j,.14,.36,c,z)+(()=>{const [x,y]=P(i,j,z+.12);return `<path d="M${f(x-6.9)} ${f(y)} a6.9 4 0 0 0 13.8 0" stroke="#5a3a24" stroke-width="2" fill="none"/>`})();
const kasse=(i,j,s=.4,c='#c9a36a',z=0)=>box(i,j,s,s,s*.8,c,z)+wL(i,j,s,0,s*.36+z,s,.03,shade(c,-.3))+wR(i,j,s,0,s*.36+z,s,.03,shade(c,-.4));
// et skilt på en pæl med et hvidt ikon (ICON) på farvet bund
const skilt=(i,j,ikon,c='#3d7fd9',h=1)=>{const [x,y]=P(i,j,h);return ln([i,j,0],[i,j,h],'#5a3a24',3.5)+`<rect x="${f(x-13)}" y="${f(y-20)}" width="26" height="22" rx="4" fill="${c}" stroke="#fff" stroke-width="2.5"/><g transform="translate(${f(x)},${f(y-9)}) scale(.5)">${ICON[ikon]}</g>`};
const flag=(i,j,z,c,h=.9,x2='')=>{const [x,y]=P(i,j,z);return `<line x1="${f(x)}" y1="${f(y)}" x2="${f(x)}" y2="${f(y-h*T)}" stroke="#5a3a24" stroke-width="3"/><polygon class="vaj" points="${f(x)},${f(y-h*T)} ${f(x+20)},${f(y-h*T+6)} ${f(x)},${f(y-h*T+13)}" fill="${c}" ${x2}/>`};
const vimpel=flag;
// Dannebrog på en hvid stang
const dannebrog=(i,j,z=0,h=1.8)=>{const [x,y]=P(i,j,z),t=y-h*T;return `<line x1="${f(x)}" y1="${f(y)}" x2="${f(x)}" y2="${f(t-3)}" stroke="#fff" stroke-width="3.5"/>`+Ci(x,t-4,3,'#ffd23f')+
  `<g class="vaj"><rect x="${f(x+1)}" y="${f(t)}" width="30" height="20" fill="#d8232a"/><rect x="${f(x+9)}" y="${f(t)}" width="4.5" height="20" fill="#fff"/><rect x="${f(x+1)}" y="${f(t+7.7)}" width="30" height="4.5" fill="#fff"/></g>`};
// kulørte lamper på en snor mellem to punkter
function lyskaede(a,b,n=6,haeng=8){const [x1,y1]=P(...a),[x2,y2]=P(...b),fv=['#ff5fa2','#ffd23f','#3da9fc','#7bd389','#ff8c1a'];
  let s=`<path d="M${f(x1)} ${f(y1)} Q${f((x1+x2)/2)} ${f((y1+y2)/2+haeng*2)} ${f(x2)} ${f(y2)}" stroke="#3a3f55" stroke-width="1.5" fill="none"/>`;
  for(let k=1;k<n;k++){const t=k/n,x=x1+(x2-x1)*t,y=(1-t)*(1-t)*y1+2*t*(1-t)*((y1+y2)/2+haeng*2)+t*t*y2;s+=`<circle class="blink" cx="${f(x)}" cy="${f(y+3)}" r="4.5" fill="${fv[k%5]}"/>`}
  return s}

/* Dyr (skærmmål, ca. 20-30 punkter brede). v = -1 vender dem mod venstre. */
const dyr=(i,j,s,v=1,x2='')=>{const [x,y]=P(i,j);return `<g transform="translate(${f(x)},${f(y)}) scale(${v},1)" ${x2}>${s}</g>`};
const FAAR=E(0,2,13,5,'#000','opacity=".12"')+`<path d="M-6 -2 v8 M5 -2 v8" stroke="#3a3f55" stroke-width="3"/>`+E(0,-8,12,9,'#fff')+Ci(-7,-12,5,'#fff')+Ci(5,-13,5,'#fff')+E(11,-10,5,4.5,'#3a3f55')+Ci(12,-11,1.2,'#fff');
const KO=E(0,2,16,6,'#000','opacity=".12"')+`<path d="M-9 -4 v10 M8 -4 v10" stroke="#fff" stroke-width="4"/>`+`<rect x="-14" y="-19" width="27" height="15" rx="6" fill="#fff"/>`+E(-5,-13,5,4,'#3a3f55')+E(6,-9,4,3,'#3a3f55')+`<rect x="10" y="-22" width="11" height="11" rx="4" fill="#fff"/>`+E(17,-13,4,3,'#ffb6c8')+Ci(14,-18,1.3,'#222')+`<path d="M11 -22 l-2 -4 M19 -22 l2 -4" stroke="#c9a36a" stroke-width="2.5"/>`;
const GRIS=E(0,2,12,5,'#000','opacity=".12"')+`<path d="M-5 -2 v6 M5 -2 v6" stroke="#f08fa8" stroke-width="3.5"/>`+E(0,-7,12,8,'#ffb6c8')+Ci(10,-9,6,'#ffb6c8')+E(15,-8,3,2.5,'#f08fa8')+Ci(10,-11,1.2,'#222')+`<path d="M-12 -8 q-5 -2 -3 -6" stroke="#f08fa8" stroke-width="2" fill="none"/>`;
const HOENE=E(0,1,7,3,'#000','opacity=".12"')+E(0,-6,7,6,'#fff')+Ci(5,-11,4,'#fff')+`<path d="M8 -11 l5 1 l-5 2z" fill="#ff8c1a"/><path d="M3 -15 q2 -4 4 0z" fill="#e63b2e"/><path d="M-1 0 v3 M2 0 v3" stroke="#ff8c1a" stroke-width="1.5"/>`;
const AND=E(0,0,9,5,'#fff')+Ci(8,-6,4,'#fff')+`<polygon points="11,-7 16,-6 11,-4" fill="#ffb703"/>`;
const GAAS=E(0,2,11,4,'#000','opacity=".12"')+E(0,-5,11,7,'#fff')+`<path d="M8 -7 q5 -14 1 -18" stroke="#fff" stroke-width="5" fill="none" stroke-linecap="round"/><path d="M10 -27 l8 2 l-7 3z" fill="#ff8c1a"/><path d="M-2 1 v4 M3 1 v4" stroke="#ff8c1a" stroke-width="2"/>`+Ci(9,-25,1,'#222');
const KAT=c=>E(0,1,9,3.5,'#000','opacity=".12"')+E(0,-4,8,5,c)+Ci(8,-9,5,c)+`<path d="M4 -12 l1 -5 l3 3z M9 -13 l3 -4 l1 5z" fill="${c}"/><path d="M-8 -4 q-6 -2 -4 -10" stroke="${c}" stroke-width="3" fill="none" stroke-linecap="round"/>`+Ci(7,-10,1,'#222')+Ci(10,-10,1,'#222');
const HUND=c=>E(0,1,11,4,'#000','opacity=".12"')+`<path d="M-6 -3 v7 M6 -3 v7" stroke="${c}" stroke-width="3.5"/>`+`<rect x="-10" y="-13" width="20" height="10" rx="5" fill="${c}"/>`+Ci(11,-14,6,c)+E(16,-12,3.5,2.5,shade(c,-.25))+`<path d="M8 -19 l-3 8" stroke="${shade(c,-.3)}" stroke-width="4" stroke-linecap="round"/><path d="M-10 -10 q-5 -4 -3 -9" stroke="${c}" stroke-width="3" fill="none" stroke-linecap="round"/>`+Ci(11,-15,1.2,'#222');
const KRABBE=E(0,0,8,5,'#e63b2e')+`<path d="M-7 -2 l-6 -5 M7 -2 l6 -5 M-7 2 l-5 3 M7 2 l5 3" stroke="#e63b2e" stroke-width="2.5" stroke-linecap="round"/>`+Ci(-13,-8,3,'#e63b2e')+Ci(13,-8,3,'#e63b2e')+Ci(-3,-5,1.6,'#fff')+Ci(3,-5,1.6,'#fff');
const MAAGE=`<path d="M-11 0 Q-5 -8 0 0 Q5 -8 11 0" stroke="#fff" stroke-width="3.5" fill="none" stroke-linecap="round"/>`;
const SVAMP=`<rect x="-3" y="-8" width="6" height="8" rx="2" fill="#fff3d6"/><path d="M-10 -7 a10 9 0 0 1 20 0z" fill="#e63b2e"/>`+Ci(-4,-11,1.8,'#fff')+Ci(3,-12,1.6,'#fff')+Ci(6,-9,1.2,'#fff');

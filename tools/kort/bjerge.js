/* Bjergene mod nordvest: Minen, Borgen, Ridderlejren, Vulkanen og selve bjergkæden. Fantasi, tegnet med motor.js og former.js. */
'use strict';
const EGNE_TEGNER={};
// et bjerg som en pyramide med klippeflader, græs ved foden og sne med takket kant
function bjerg(i,j,w,h,c='#9a958c',sne=true){
  const a=[i+w/2,j+w/2,h],A=[i,j+w,0],B=[i+w,j+w,0],D=[i+w,j,0];
  const pa=(X,Y,u,t)=>X.map((v,k)=>{const m=v+(Y[k]-v)*u;return m+(a[k]-m)*t});
  let s=pg([A,B,a],c)+pg([B,D,a],shade(c,-.25));
  // klippeflader og revner
  s+=pg([pa(A,B,.12,0),pa(A,B,.34,0),pa(A,B,.3,.5)],shade(c,-.1))+pg([pa(A,B,.55,0),pa(A,B,.8,0),pa(A,B,.62,.42)],shade(c,.1))+pg([pa(A,B,.7,.1),pa(A,B,.92,.05),pa(A,B,.74,.5)],shade(c,-.08));
  s+=pg([pa(B,D,.2,0),pa(B,D,.45,0),pa(B,D,.38,.5)],shade(c,-.34))+pg([pa(B,D,.6,0),pa(B,D,.85,0),pa(B,D,.66,.4)],shade(c,-.17));
  // græs ved foden
  s+=pg([A,pa(A,B,.3,0),pa(A,B,.18,.1),pa(A,B,.04,.07)],'#8fbf62')+pg([pa(A,B,.62,0),B,pa(A,B,.95,.1),pa(A,B,.74,.06)],'#8fbf62')+pg([B,pa(B,D,.3,0),pa(B,D,.16,.09)],'#6f9f4c');
  if(sne){const t=.58;
    s+=pg([pa(A,B,0,t),pa(A,B,.2,t-.08),pa(A,B,.38,t+.03),pa(A,B,.58,t-.09),pa(A,B,.8,t+.02),pa(A,B,1,t-.05),a],'#ffffff');
    s+=pg([pa(B,D,0,t-.05),pa(B,D,.25,t+.04),pa(B,D,.5,t-.08),pa(B,D,.75,t+.03),pa(B,D,1,t),a],'#dbe6f2')}
  return s}
// en grotte i bjergsiden med to øjne, der glimter i mørket
const grotte=(i,j,oejne='#ffd23f')=>{const [x,y]=P(i,j);return `<path d="M${f(x-22)} ${f(y+6)} Q${f(x-24)} ${f(y-30)} ${f(x)} ${f(y-32)} Q${f(x+24)} ${f(y-30)} ${f(x+22)} ${f(y+6)}Z" fill="#17121c"/>`+
  `<g class="tw">${Ci(x-7,y-12,3,oejne)}${Ci(x+6,y-12,3,oejne)}</g>`};
const snemand=(i,j)=>{const [x,y]=P(i,j);return E(x,y,11,5,'#000','opacity=".12"')+Ci(x,y-8,9,'#fff')+Ci(x,y-20,6.5,'#fff')+Ci(x-2,y-21,1,'#222')+Ci(x+2,y-21,1,'#222')+`<path d="M${f(x)} ${f(y-19)} l7 2 l-7 1z" fill="#ff8c1a"/><rect x="${f(x-5)}" y="${f(y-31)}" width="10" height="6" fill="#3a3f55"/><rect x="${f(x-7)}" y="${f(y-26)}" width="14" height="2" fill="#3a3f55"/><path d="M${f(x-8)} ${f(y-12)} l-8 -6 M${f(x+8)} ${f(y-12)} l8 -6" stroke="#7a4b2a" stroke-width="2"/><rect x="${f(x-6)}" y="${f(y-16)}" width="12" height="3" fill="#e63b2e"/>`};
const GED=E(0,2,10,4,'#000','opacity=".12"')+`<path d="M-5 -3 v7 M5 -3 v7" stroke="#8a8378" stroke-width="3"/><rect x="-9" y="-13" width="18" height="10" rx="4" fill="#efe9dc"/>`+Ci(10,-15,5,'#efe9dc')+`<path d="M8 -19 q-2 -7 -6 -7 M11 -19 q0 -7 -3 -8" stroke="#8a8378" stroke-width="2" fill="none"/><path d="M12 -11 v5" stroke="#efe9dc" stroke-width="2"/>`+Ci(11,-16,1.1,'#222');

Object.assign(EGNE_TEGNER,{
  /* Minen: tømret indgang i bjerget, skinner med tipvogne fulde af guld og ædelsten, og et skakttårn med hjul. */
  mine(i,j){const w=6,h=4.6;let s=bjerg(i,j,w,h,'#8f8a80');
    const e=i+2.3,n=j+w-.55,tr='#6b4a2f';
    // en lille grotte højere oppe med øjne i mørket
    s+=grotte(i+1.3,j+w-1.5);
    // indgangen: tømmer, mørkt hul, lygter
    s+=box(e,n,1.5,.6,1.15,tr)+wL(e,n,.6,.22,0,1.06,.95,'#17121c')+wL(e,n,.6,.22,0,.1,.95,'#8a5a3c')+wL(e,n,.6,1.18,0,.1,.95,'#8a5a3c')+wL(e,n,.6,.18,.92,1.14,.12,'#8a5a3c');
    s+=box(e-.1,n-.05,1.7,.7,.14,'#8a5a3c',1.15);
    {const [x,y]=P(e+.75,n+.6,1.02);s+=`<rect x="${f(x-15)}" y="${f(y-2)}" width="30" height="15" rx="3" fill="#c9a36a" stroke="#5a3a24" stroke-width="2" transform="skewY(30)" transform-origin="${f(x)} ${f(y)}"/><g transform="translate(${f(x)},${f(y+6)}) skewY(30) scale(.4)">${ICON.hakke.replace(/#fff/g,'#5a3a24')}</g>`}
    {const [lx,ly]=P(e-.02,n+.62,.8),[mx,my]=P(e+1.52,n+.62,.8);s+=`<circle class="blink" cx="${f(lx)}" cy="${f(ly)}" r="5.5" fill="#ffd23f"/><circle class="blink" cx="${f(mx)}" cy="${f(my)}" r="5.5" fill="#ffd23f"/>`}
    // skinner ud af minen, med et sidespor
    const sv=(a,b,L)=>{let q=flat(a-.06,b,a+.66,b+L,'#b7a58a');for(let k=.12;k<L;k+=.36)q+=flat(a-.1,b+k,a+.7,b+k+.1,tr);return q+ln([a+.1,b],[a+.1,b+L],'#555',3)+ln([a+.5,b],[a+.5,b+L],'#555',3)};
    s+=sv(e+.45,n+.6,3.1);
    s+=flat(e+1.2,n+2.2,e+2.9,n+2.86,'#b7a58a');for(let k=.1;k<1.6;k+=.36)s+=flat(e+1.25+k,n+2.16,e+1.35+k,n+2.9,tr);
    s+=ln([e+1.1,n+2.32],[e+2.9,n+2.32],'#555',3)+ln([e+1.1,n+2.72],[e+2.9,n+2.72],'#555',3);
    // stenbunker og ædelsten
    const aedel=(a,b,c)=>{const [x,y]=P(a,b);return `<path d="M${f(x)} ${f(y-11)} l6 5 l-6 7 l-6 -7z" fill="${c}"/><path d="M${f(x)} ${f(y-11)} l6 5 h-12z" fill="${shade(c,.4)}"/>`};
    const bunke=(a,b)=>{const [x,y]=P(a,b);return E(x,y,16,8,'#7b766c')+E(x-4,y-5,9,6,'#8f8a80')+E(x+6,y-3,7,5,'#a39d92')};
    s+=bunke(e-.5,n+1.5)+aedel(e-.6,n+1.5,'#3ad1c5')+aedel(e-.3,n+1.7,'#ff5fa2');
    // skakttårnet med hjul
    {const ti=e-1.6,tj=n+2.3;s+=ln([ti,tj,0],[ti+.35,tj+.35,2.1],tr,5)+ln([ti+.7,tj,0],[ti+.35,tj+.35,2.1],tr,5)+ln([ti,tj+.7,0],[ti+.35,tj+.35,2.1],tr,5)+ln([ti+.7,tj+.7,0],[ti+.35,tj+.35,2.1],tr,5);
      s+=ln([ti+.1,tj+.4,.9],[ti+.6,tj+.4,.9],tr,4)+flat(ti+.1,tj+.1,ti+.6,tj+.6,'#17121c')+ln([ti+.35,tj+.35,2.1],[ti+.35,tj+.35,.2],'#333',1.5)+box(ti+.22,tj+.22,.26,.26,.22,'#c9a36a',.2);
      const [x,y]=P(ti+.35,tj+.35,2.15);let hj=`<circle r="15" fill="none" stroke="#3a3f55" stroke-width="4"/>`;for(let k=0;k<4;k++)hj+=`<line x1="-15" x2="15" stroke="#3a3f55" stroke-width="2.5" transform="rotate(${k*45})"/>`;
      s+=gr(x,y,`<g class="spin">${hj}</g>`+Ci(0,0,4,'#8a5a3c'))}
    // tipvogn på sporet med guld, og en væltet med ædelsten
    const vogn=(a,b)=>box(a,b,.6,.8,.1,'#3a3f55',.1)+box(a-.03,b,.66,.8,.34,'#7b7f8c',.2)+(()=>{const [x,y]=P(a+.12,b+.8,.1),[x2,y2]=P(a+.48,b+.8,.1);return Ci(x,y,5,'#222')+Ci(x2,y2,5,'#222')})();
    s+=vogn(e+.45,n+1.5);{const [gx,gy]=P(e+.75,n+1.9,.6);s+=Ci(gx-7,gy,7,'#ffd23f')+Ci(gx+5,gy-2,7,'#ffb703')+Ci(gx-1,gy-8,6.5,'#ffe680')+Ci(gx+2,gy-3,2.5,'#fff')}
    s+=box(e+1.9,n+2.3,.8,.6,.34,'#7b7f8c',.12)+aedel(e+2.3,n+3,'#9d8df1')+aedel(e+2.05,n+3.15,'#3ad1c5')+aedel(e+2.6,n+3.2,'#ffd23f');
    // hakke og skovl op ad en kasse, og en muldvarp, der kigger op
    s+=kasse(e-.7,n+2.9,.45)+ln([e-.2,n+3.4,0],[e-.3,n+3.1,.7],'#8a5a3c',3)+ln([e-.42,n+3.1,.66],[e-.16,n+3.1,.72],'#555',4);
    {const [x,y]=P(e+1.9,n+1.2);s+=E(x,y,13,7,'#6b4a2f')+`<g class="hop">${Ci(x,y-7,6.5,'#3a2a20')}${Ci(x+1,y-6,2,'#ff8fab')}${Ci(x-3,y-9,1,'#fff')}${Ci(x+3,y-9,1,'#fff')}</g>`}
    s+=toende(e+1.75,n+.5)+toende(e+2.05,n+.75,'#8a5a3c');
    return {s,w,d:w+3,h:2.2,top:P(e+.75,n+.3,2.6),dybde:i+j+w+2}},

  /* Borgen: en rigtig ridderborg på en klippe med fire runde tårne, port med faldgitter, vindebro og faner. */
  borg(i,j){const w=4,kl='#8f8a80',mur='#d5d0c4',tag='#7d6bd6';let s='';
    // klippen og voldgraven foran
    s+=box(i-.3,j-.3,w+.6,w+.6,.5,kl)+wL(i-.3,j-.3,w+.6,.4,.05,.5,.25,shade(kl,-.15))+wL(i-.3,j-.3,w+.6,2.8,.15,.7,.2,shade(kl,.12))+wR(i-.3,j-.3,w+.6,1,.1,.6,.25,shade(kl,-.3));
    const z=.5,taarn=(a,b,hh=2.3)=>cyl(a,b,.42,hh,mur,z)+(()=>{let q='';for(let k=0;k<5;k++){const v=Math.PI*(k+.5)/5,[x,y]=P(a,b,z+hh);q+=`<rect x="${f(x-Math.cos(v)*20-3.5)}" y="${f(y+Math.sin(v)*11.5-7)}" width="7" height="8" fill="${k>2?shade(mur,-.2):mur}"/>`}return q})()+kegle(a,b,.5,.95,tag,z+hh+.12)+(()=>{const [x,y]=P(a,b,z+hh*.55);return `<rect x="${f(x-9)}" y="${f(y+6)}" width="4" height="10" rx="2" fill="#3b4a6b"/>`})();
    // bagerste tårne og mure
    s+=taarn(i+.4,j+.4,2.6)+flag(i+.4,j+.4,z+3.6,'#e63b2e',.6);
    s+=box(i+.4,j+.3,w-.8,.3,1.5,mur,z)+taarn(i+w-.4,j+.4);
    s+=box(i+.3,j+.4,.3,w-.8,1.5,mur,z);
    // gårdens hovedtårn
    s+=box(i+1.2,j+1.1,1.6,1.4,2.4,shade(mur,.06),z)+pyr(i+1.1,j+1,1.8,1.6,z+2.4,1.1,tag)+wL(i+1.2,j+1.1,1.4,.3,z+1.3,.22,.45,'#3b4a6b')+wL(i+1.2,j+1.1,1.4,1.05,z+1.3,.22,.45,'#3b4a6b')+wR(i+1.2,j+1.1,1.6,.55,z+1.3,.22,.45,'#3b4a6b')+wL(i+1.2,j+1.1,1.4,.62,z+.2,.36,.6,'#7a4b2a');
    s+=dannebrog(i+2,j+1.8,z+3.5,.9);
    // forreste mure med tinder
    const tinder=(a,b,L,langsI)=>{let q='';for(let k=0;k<L-.05;k+=.4)q+=langsI?box(a+k,b,.2,.3,.16,mur,z+1.5):box(a,b+k,.3,.2,.16,mur,z+1.5);return q};
    s+=box(i+w-.6,j+.4,.3,w-.8,1.5,mur,z)+tinder(i+w-.6,j+.4,w-.8,false);
    s+=taarn(i+.4,j+w-.4);
    s+=box(i+.4,j+w-.6,w-.8,.3,1.5,mur,z)+tinder(i+.4,j+w-.6,w-.8,true);
    for(let k=0;k<5;k++)s+=wL(i+.4,j+w-.6,.3,.25+k*.62+(k>2?.2:0),z+.2+(k%2)*.5,.3,.14,shade(mur,-.12));
    // porten med faldgitter og faner
    {const pi=i+1.55,pj=j+w-.6;s+=box(pi-.12,pj,1.14,.42,1.9,shade(mur,.05),z)+wL(pi-.12,pj,.42,.2,z,.74,1.05,'#2b2233');
      for(let k=0;k<4;k++)s+=wL(pi-.12,pj,.42,.26+k*.19,z,.04,1.05,'#8f8a80');s+=wL(pi-.12,pj,.42,.2,z+.5,.74,.04,'#8f8a80')+wL(pi-.12,pj,.42,.2,z+.85,.74,.04,'#8f8a80');
      for(let k=0;k<3;k++)s+=box(pi-.12+k*.42,pj+.12,.3,.3,.16,mur,z+1.9);
      const [x,y]=P(pi+.02,pj+.42,z+1.75),[x2,y2]=P(pi+.86,pj+.42,z+1.75);
      s+=`<path d="M${f(x-5)} ${f(y)} v26 l5 -5 l5 5 v-26z" fill="#e63b2e"/><path d="M${f(x2-5)} ${f(y2)} v26 l5 -5 l5 5 v-26z" fill="#ffd23f"/>`;
      // vindebroen ned fra klippen
      s+=pg([[pi+.1,pj+.42,z],[pi+.86,pj+.42,z],[pi+.86,pj+1.9,0],[pi+.1,pj+1.9,0]],'#a9785a');for(let k=0;k<6;k++)s+=ln([pi+.1,pj+.55+k*.24,z-k*.085-.04],[pi+.86,pj+.55+k*.24,z-k*.085-.04],'#7a4b2a',2);
      s+=ln([pi+.06,pj+.42,z+1],[pi+.1,pj+1.8,.05],'#3a3f55',2)+ln([pi+.9,pj+.42,z+1],[pi+.86,pj+1.8,.05],'#3a3f55',2)}
    s+=taarn(i+w-.4,j+w-.4,2.6)+flag(i+w-.4,j+w-.4,z+3.6,'#ffd23f',.6);
    // skjolde på muren, en kanon og en drage, der sover bag tårnet (kun halen ses)
    [['#e63b2e',.75],['#3d7fd9',1.15],['#ffd23f',2.75],['#2e9e4f',3.15]].forEach(([c,u])=>{const [x,y]=P(i+u,j+w-.3,z+.95);s+=`<path d="M${f(x-6)} ${f(y-7)} h12 v7 q0 7 -6 9 q-6 -2 -6 -9z" fill="${c}" stroke="#fff" stroke-width="1.5"/>`});
    {const [x,y]=P(i+w+.25,j+.9,.2);s+=`<path class="vip" d="M${f(x-10)} ${f(y)} q22 -4 26 -22 q3 -10 12 -6" stroke="#4caf50" stroke-width="8" fill="none" stroke-linecap="round"/><path d="M${f(x+26)} ${f(y-31)} l10 -5 l-2 11z" fill="#ff8c1a"/>`}
    s+=busk(i-.5,j+w+.6)+busk(i+w+.5,j+w+.2,'#5ab552',.8);
    return {s,w,d:w+1.4,h:3,top:P(i+2,j+w-.4,5.2),dybde:i+j+w+.4}},

  /* Ridderlejren: stribede telte, bål, skydeskive, skjolde og en lille blide. */
  lejr(i,j){let s='';
    const telt=(a,b,c,c2='#ffffff')=>{const r=.62;return cyl(a,b,r,.35,c2)+stribekegle(a,b,r+.06,1.05,c,c2,.35,8)+(()=>{const [x,y]=P(a-.1,b+.6,0);return `<path d="M${f(x-9)} ${f(y+6)} L${f(x-2)} ${f(y-12)} L${f(x+7)} ${f(y+8)}Z" fill="#3a2a20"/>`})()+flag(a,b,1.4,c,.45)};
    s+=hegn(i-.4,j-.3,i+3.2,j-.3,'#8a5a3c',.5,.3);
    s+=telt(i+.5,j+.5,'#e63b2e')+telt(i+2.2,j+.7,'#3d7fd9');
    // våbenstativ med skjolde og sværd
    {const a=i+3.1,b=j+1.6;s+=ln([a,b,0],[a,b,.7],'#6b4a2f',3)+ln([a,b+.9,0],[a,b+.9,.7],'#6b4a2f',3)+ln([a,b,.6],[a,b+.9,.6],'#6b4a2f',3);
      [['#e63b2e',.15],['#ffd23f',.45],['#3d7fd9',.75]].forEach(([c,u])=>{const [x,y]=P(a,b+u,.34);s+=Ci(x,y,7,c,'stroke="#fff" stroke-width="1.5"')+Ci(x,y,2,'#fff')})}
    // skydeskive på halmballe
    {const [x,y]=P(i-.1,j+2,.35);s+=box(i-.3,j+1.8,.4,.5,.3,'#e9c85a')+E(x,y-6,9,12,'#fff')+E(x,y-6,6,8,'#e63b2e')+E(x,y-6,3,4,'#ffd23f')+`<path d="M${f(x+1)} ${f(y-6)} l16 -7" stroke="#6b4a2f" stroke-width="2"/><path d="M${f(x+17)} ${f(y-13)} l5 0 l-3 -4z" fill="#e63b2e"/>`}
    s+=telt(i+1.2,j+2,'#ffd23f','#fff6d6');
    // bål med gryde
    {const [x,y]=P(i+2.5,j+2.4);s+=E(x,y,13,7,'#5a3a24')+`<path d="M${f(x-9)} ${f(y+1)} l18 -3 M${f(x-9)} ${f(y-3)} l18 4" stroke="#8a5a3c" stroke-width="4" stroke-linecap="round"/>`+
      `<path class="blink" d="M${f(x-7)} ${f(y)} Q${f(x-8)} ${f(y-16)} ${f(x)} ${f(y-26)} Q${f(x+9)} ${f(y-14)} ${f(x+7)} ${f(y)}Z" fill="#ff8c1a"/><path d="M${f(x-4)} ${f(y)} Q${f(x-3)} ${f(y-9)} ${f(x)} ${f(y-15)} Q${f(x+5)} ${f(y-8)} ${f(x+4)} ${f(y)}Z" fill="#ffd23f"/>`+puff(x,y-26,.6,'#d9d4cf')}
    // blide
    {const a=i+3.2,b=j+2.9;s+=box(a,b,.9,.5,.12,'#8a5a3c')+ln([a+.2,b+.25,.1],[a+.45,b+.25,.7],'#6b4a2f',4)+ln([a+.7,b+.25,.1],[a+.45,b+.25,.7],'#6b4a2f',4)+ln([a-.2,b+.25,.25],[a+1.1,b+.25,1.15],'#a9785a',4);
      const [x,y]=P(a-.2,b+.25,.25),[x2,y2]=P(a+.1,b+.5,.05),[x3,y3]=P(a+.8,b+.5,.05);s+=Ci(x,y,6,'#7b7f8c')+Ci(x2,y2,5,'#3a2a20')+Ci(x3,y3,5,'#3a2a20')}
    s+=dyr(i+.2,j+3.1,HUND('#c9a36a'))+toende(i+1.9,j+3.1);
    return {s,w:3.6,d:3.4,h:1.2,top:P(i+1.4,j+1.4,2.3)}},

  /* Vulkanen: glødende krater, lava ned ad siden, røg, og en dinorede med æg ved foden. */
  vulkan(i,j){const w=4.8,h=3.5,a=[i+w/2,j+w/2,h],A=[i,j+w,0],B=[i+w,j+w,0],D=[i+w,j,0],N=[i,j,0],t=.76,c='#7b5b4f';
    const pa=(X,Y,u,tt)=>X.map((v,k)=>{const m=v+(Y[k]-v)*u;return m+(a[k]-m)*tt});
    let s=pg([A,B,pa(A,B,1,t),pa(A,B,0,t)],c)+pg([B,D,pa(B,D,1,t),pa(B,D,0,t)],shade(c,-.25));
    s+=pg([pa(A,B,.1,0),pa(A,B,.3,0),pa(A,B,.26,.5)],shade(c,-.12))+pg([pa(A,B,.6,0),pa(A,B,.86,0),pa(A,B,.7,.45)],shade(c,.1))+pg([pa(B,D,.3,0),pa(B,D,.6,0),pa(B,D,.5,.5)],shade(c,-.36));
    s+=pg([pa(A,B,0,t),pa(A,B,1,t),pa(B,D,1,t),pa(N,A,0,t)],'#ff6b1a')+`<g class="tw">${pg([pa(A,B,.2,t+.03),pa(A,B,.8,t+.03),pa(B,D,.8,t+.03),pa(N,A,.2,t+.03)],'#ffd23f')}</g>`;
    // lavastrømme
    const lava=(X,Y,u0,u1,t1,ww)=>{const p0=P(...pa(X,Y,u0,t)),p1=P(...pa(X,Y,u1,t1)),p2=P(...pa(X,Y,u1+.04,Math.max(0,t1-.3)));return `<path d="M${f(p0[0])} ${f(p0[1])} Q${f(p1[0]-8)} ${f((p0[1]+p1[1])/2)} ${f(p1[0])} ${f(p1[1])} T${f(p2[0])} ${f(p2[1])}" stroke="#ff6b1a" stroke-width="${ww}" fill="none" stroke-linecap="round"/><path class="tw" d="M${f(p0[0])} ${f(p0[1])} Q${f(p1[0]-8)} ${f((p0[1]+p1[1])/2)} ${f(p1[0])} ${f(p1[1])}" stroke="#ffd23f" stroke-width="${ww/3}" fill="none" stroke-linecap="round"/>`};
    s+=lava(A,B,.55,.5,.3,10)+lava(B,D,.4,.45,.4,7);
    {const [px,py]=P(...a);s+=puff(px,py+22,1.6,'#d9d4cf')+puff(px+14,py+30,1,'#bdb7b0')}
    // lavasø ved foden og dinorede
    {const [x,y]=P(i+w*.58,j+w+.5);s+=E(x,y,24,11,'#5a3a30')+E(x,y,18,7,'#ff6b1a')+`<g class="tw">${E(x-3,y,9,3.5,'#ffd23f')}</g>`}
    {const [x,y]=P(i+.6,j+w+.9);s+=E(x,y,20,10,'#8a5a3c')+E(x,y-2,15,7,'#c9a36a')+E(x-7,y-7,5.5,7,'#fff6d6')+E(x+6,y-6,5.5,7,'#fff6d6')+Ci(x-8,y-8,1.5,'#7bd389')+Ci(x+7,y-9,1.5,'#ff8fab')+
      `<g class="hop">${Ci(x,y-10,6,'#4caf50')}${Ci(x-2,y-12,1.3,'#fff')}${Ci(x+3,y-12,1.3,'#fff')}<path d="M${f(x-3)} ${f(y-16)} l2 -4 l2 4 l2 -4 l2 4z" fill="#2e7d32"/></g>`}
    [[1.6,w+.3],[3.9,w+.7],[w+.5,3.2]].forEach(([u,v])=>{const [x,y]=P(i+u,j+v);s+=E(x,y,10,5.5,'#5a4a44')+E(x-2,y-3,6,3.5,'#7b5b4f')});
    return {s,w,d:w+1,h:2.6,top:P(i+w/2,j+w/2,h+.9)}},
});

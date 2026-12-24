/* Tivoli mod nordøst: rutsjebane, pariserhjul, cirkus, karrusel, boder, Scenen og Racerbanen. Fantasi. */
'use strict';
const PYNT=[];   // ting uden spil: [tegner, i, j]
const paere=(x,y,c,r=4)=>`<circle class="blink" cx="${f(x)}" cy="${f(y)}" r="${r}" fill="${c}"/>`;
const LYS=['#ff5fa2','#ffd23f','#3da9fc','#7bd389','#ff8c1a'];
Object.assign(EGNE_TEGNER,{
  /* Rutsjebanen: hvidt stillads, rød bane, og et lille stationshus, hvor vognene kører ud. Vognene tegnes af kortet. */
  tivoli(i,j){const {L,frem,hjem,rundt}=StjaerVerden.RUTSJEBANE;let s='';
    const stillads=(pp)=>{let q='';pp.forEach((p,k)=>{if(k%3)return;q+=ln(p,[p[0],p[1],0],'#ffffff',3);const n=pp[k+3];
      if(n){const lav=Math.min(p[2],n[2]);for(let z=.7;z<lav;z+=.8)q+=ln([p[0],p[1],z],[n[0],n[1],z],'#ffffff',2);if(lav>.9)q+=ln([p[0],p[1],0],[n[0],n[1],Math.min(lav,.8)],'#e8eef5',2)}});return q};
    const bane=(pp)=>`<path d="${sti(pp)}" fill="none" stroke="#8c1f2b" stroke-width="10" stroke-linejoin="round" stroke-linecap="round"/><path d="${sti(pp)}" fill="none" stroke="#e63b2e" stroke-width="6" stroke-linejoin="round" stroke-linecap="round"/><path d="${sti(pp)}" fill="none" stroke="#ffd0d0" stroke-width="1.5" stroke-dasharray="3 7"/>`;
    s+=stillads(frem)+bane([[i-.5,j+.85,.5],...frem,[i+L+.5,j+.85,.5]]);
    {const [x,y]=P(frem[7][0],frem[7][1],frem[7][2]+.1);s+=flag(frem[7][0],frem[7][1],frem[7][2],'#ffd23f',.6)+Ci(x,y,4,'#fff')}
    s+=stillads(hjem)+bane([[i+L+.5,j+.85,.5],...hjem,[i-.5,j+.85,.5]]);
    // stationshuset over banens start
    {const a=i-.3,b=j+1.3;s+=box(a,b,1.5,.9,.5,'#fff6d6')+ln([a+.05,b+.85,.5],[a+.05,b+.85,1.3],'#ffffff',3)+ln([a+1.45,b+.85,.5],[a+1.45,b+.85,1.3],'#ffffff',3)+ln([a+1.45,b+.05,.5],[a+1.45,b+.05,1.3],'#ffffff',3);
      s+=gable(a-.1,b-.1,1.7,1.1,1.3,.5,'#3d7fd9','#3270c4');for(let k=0;k<5;k++){const [x,y]=P(a+.2+k*.3,b+.95,1.28);s+=paere(x,y,LYS[k])}
      s+=hegn(a+1.6,b+.9,a+2.8,b+.9,'#ffd23f',.3,.3)+hegn(a+1.6,b+.3,a+2.8,b+.3,'#ffd23f',.3,.3)}
    return {s,w:L,d:1.7,h:2.4,top:P(i+1.8,j,4.2),dybde:i+j+L/2+1}},

  /* Pariserhjulet: stort hjul med gondoler, billetlugen ved foden. */
  hjul(i,j){const [cx,cy]=P(i,j,3.9),R=128;let s='';
    s+=box(i-1.5,j-.45,3,.9,.16,'#d9c7a0');
    const ben=(dj,c)=>{const [ax,ay]=P(i-1.2,j+dj,.16),[bx,by]=P(i+1.2,j+dj,.16);return `<path d="M${f(ax)} ${f(ay)} L${f(cx)} ${f(cy)} L${f(bx)} ${f(by)}" stroke="${c}" stroke-width="9" fill="none" stroke-linecap="round"/>`};
    s+=ben(-.3,'#2b3044');
    let hj=`<circle r="${R}" fill="none" stroke="#ff5fa2" stroke-width="8"/><circle r="${R-24}" fill="none" stroke="#ffd23f" stroke-width="4"/><circle r="${R*.45}" fill="none" stroke="#ffffff" stroke-width="3"/>`;
    for(let k=0;k<10;k++){const a=k/10*6.283,x=R*Math.cos(a),y=R*Math.sin(a),c=['#e63b2e','#3da9fc','#ffd23f','#7bd389','#9d8df1'][k%5];
      hj+=`<line x2="${f(x)}" y2="${f(y)}" stroke="#fff" stroke-width="3.5"/><circle cx="${f(x)}" cy="${f(y)}" r="16" fill="${c}" stroke="#fff" stroke-width="3"/><circle cx="${f(x)}" cy="${f(y)}" r="7" fill="#dff3fb"/>`;
      const b=a+.314;hj+=`<circle cx="${f((R-12)*Math.cos(b))}" cy="${f((R-12)*Math.sin(b))}" r="4" fill="#fff6c2"/>`}
    hj+=`<polygon points="0,-22 6,-7 21,-7 9,3 14,19 0,9 -14,19 -9,3 -21,-7 -6,-7" fill="#ffd23f" stroke="#fff" stroke-width="2"/>`;
    s+=gr(cx,cy,`<g class="spin langsom">${hj}</g>`)+ben(.3,'#3a3f55');
    // billetluge og kø-hegn
    s+=box(i+1.7,j-.2,.6,.6,.8,'#ff5fa2')+pyr(i+1.6,j-.3,.8,.8,.8,.45,'#ffd23f')+wL(i+1.7,j-.2,.6,.12,.3,.36,.3,'#dff3fb')+hegn(i-1.4,j+.75,i+1.4,j+.75,'#ffd23f',.3,.35);
    return {s,w:3,d:1.2,h:6.4,i0:i-1.5,j0:j-.4,top:P(i,j,7.6),dybde:i+j+.6}},

  /* Cirkus: rundt stribet telt med vimpler, et lille telt ved siden af, kanon og balloner. */
  cirkus(i,j){const a=i+1.5,b=j+1.5,r='#e63b2e';let s='';
    s+=cyl(a,b,1.45,.9,'#ffffff');for(let k=0;k<7;k++){const v=Math.PI*(k+.5)/7,[x,y]=P(a,b,0);s+=`<rect x="${f(x-Math.cos(v)*1.45*RX-5)}" y="${f(y+Math.sin(v)*1.45*RY-36)}" width="10" height="36" fill="${k>3?shade(r,-.2):r}"/>`}
    s+=stribekegle(a,b,1.6,1.9,r,'#ffffff',.9,12);
    {const [x,y]=P(a-.5,b+1.3);s+=`<path d="M${f(x-13)} ${f(y+4)} Q${f(x-12)} ${f(y-34)} ${f(x+2)} ${f(y-36)} Q${f(x+15)} ${f(y-30)} ${f(x+14)} ${f(y+12)}Z" fill="#3a2a20"/><path d="M${f(x-13)} ${f(y+4)} Q${f(x-12)} ${f(y-34)} ${f(x+2)} ${f(y-36)} L${f(x-4)} ${f(y+8)}Z" fill="#ffd23f"/>`}
    s+=flag(a,b,2.8,'#ffd23f',.6);
    // vimpelsnor til en stang
    {const [x1,y1]=P(a,b,2.8),[x2,y2]=P(i+3.6,j+3.2,1.3);s+=ln([i+3.6,j+3.2,0],[i+3.6,j+3.2,1.3],'#ffffff',3)+`<path d="M${f(x1)} ${f(y1)} L${f(x2)} ${f(y2)}" stroke="#3a3f55" stroke-width="1.5"/>`;
      for(let k=1;k<7;k++){const t=k/7,x=x1+(x2-x1)*t,y=y1+(y2-y1)*t;s+=`<path d="M${f(x-4)} ${f(y)} h8 l-4 9z" fill="${LYS[k%5]}"/>`}}
    // lille telt, kanon og balloner
    s+=cyl(i+3.1,j+1,.5,.4,'#fff6d6')+stribekegle(i+3.1,j+1,.6,.8,'#3d7fd9','#ffffff',.4,8);
    {const [x,y]=P(i+.2,j+3.2);s+=Ci(x-7,y-2,7,'#3a2a20')+`<rect x="${f(x-10)}" y="${f(y-20)}" width="30" height="13" rx="6" fill="#3a3f55" transform="rotate(-28 ${f(x)} ${f(y-12)})"/>`+Ci(x-7,y-2,2.5,'#ffd23f')+`<polygon class="tw" points="${f(x+22)},${f(y-30)} ${f(x+25)},${f(y-23)} ${f(x+32)},${f(y-23)} ${f(x+26)},${f(y-19)} ${f(x+29)},${f(y-12)} ${f(x+22)},${f(y-16)} ${f(x+15)},${f(y-12)} ${f(x+18)},${f(y-19)} ${f(x+12)},${f(y-23)} ${f(x+19)},${f(y-23)}" fill="#ffd23f"/>`}
    {const [x,y]=P(i+2.3,j+3.3);s+=`<g class="vip"><path d="M${f(x)} ${f(y)} l-7 -30 M${f(x)} ${f(y)} l0 -36 M${f(x)} ${f(y)} l8 -29" stroke="#555" stroke-width="1"/>${Ci(x-8,y-34,7,'#e63b2e')}${Ci(x,y-41,7,'#ffd23f')}${Ci(x+9,y-33,7,'#3da9fc')}</g>`}
    return {s,w:3,d:3,h:2.6,top:P(a,b,4)}},

  /* Scenen: scene med lysrig, højttalere, pult med to pladespillere, diskokugle og dansegulv, der lyser. */
  scene(i,j){const w=3.6,d=2.2;let s='';
    // dansegulv foran scenen
    const gf=['#ff5fa2','#ffd23f','#3da9fc','#7bd389','#9d8df1','#ff8c1a'];
    for(let a=0;a<5;a++)for(let b=0;b<2;b++){const c=gf[(a*2+b*3)%6];s+=flat(i+.3+a*.6,j+d+.2+b*.6,i+.9+a*.6,j+d+.8+b*.6,shade(c,-.25))+`<g class="tw">${flat(i+.34+a*.6,j+d+.24+b*.6,i+.86+a*.6,j+d+.76+b*.6,c)}</g>`}
    s+=box(i,j,w,d,.5,'#5a4a78')+wL(i,j,d,0,.38,w,.06,'#ffd23f')+box(i,j,w,.3,2.4,'#2b2440',.5);
    // bagtæppe med stjerner
    [[.5,1.7],[1.3,2.3],[2.2,1.6],[3,2.2],[1.8,1.2]].forEach(([u,v],k)=>{const [x,y]=P(i+u,j+.3,.5+v);s+=`<circle class="tw" cx="${f(x)}" cy="${f(y)}" r="3" fill="${k%2?'#ffd23f':'#fff'}"/>`});
    // højttalertårne
    const hojt=(a,b)=>box(a,b,.55,.5,.75,'#222222',.5)+box(a+.05,b+.03,.45,.45,.6,'#2e2e2e',1.25)+(()=>{const [x,y]=P(a+.27,b+.5,.88),[x2,y2]=P(a+.27,b+.48,1.55);return Ci(x,y,8,'#555')+Ci(x,y,3.5,'#222')+Ci(x2,y2,6,'#555')+Ci(x2,y2,2.5,'#222')})();
    s+=hojt(i+.1,j+.45);
    // pulten med to pladespillere
    {const a=i+1.15,b=j+.9;s+=box(a,b,1.3,.55,.55,'#3a3f55',.5)+wL(a,b,.55,.1,.6,1.1,.3,'#9d4edd');
      [[.32,'#ff5fa2'],[.98,'#3da9fc']].forEach(([u,c])=>{const [x,y]=P(a+u,b+.27,1.07);s+=gr(x,y,`<g transform="scale(1,.58)"><g class="spin"><circle r="11" fill="#17121c"/><circle r="4" fill="${c}"/><path d="M0 -10 A10 10 0 0 1 9 -4" stroke="#555" stroke-width="2" fill="none"/></g></g>`)});
      const [x,y]=P(a+.65,b+.27,1.3);s+=`<g class="hop"><path d="M${f(x-8)} ${f(y)} a8 9 0 0 1 16 0" stroke="#ffd23f" stroke-width="3" fill="none"/>${Ci(x-8,y+1,4,'#ffd23f')}${Ci(x+8,y+1,4,'#ffd23f')}</g>`}
    s+=hojt(i+w-.65,j+.45);
    // lysrig: stolper, tværbjælke og lamper
    s+=ln([i+.08,j+d-.1,.5],[i+.08,j+d-.1,2.9],'#7b7f8c',4)+ln([i+w-.08,j+d-.1,.5],[i+w-.08,j+d-.1,2.9],'#7b7f8c',4);
    s+=box(i-.1,j-.1,w+.2,d*.75,.16,'#9d4edd',2.9)+ln([i+.08,j+d-.1,2.9],[i+w-.08,j+d-.1,2.9],'#7b7f8c',5);
    for(let k=0;k<6;k++){const [x,y]=P(i+.35+k*.58,j+d-.1,2.84);s+=`<path class="tw" d="M${f(x)} ${f(y)} l-14 62 h28z" fill="${LYS[k%5]}" opacity=".22"/>`+paere(x,y,LYS[k%5],6)}
    // diskokuglen
    {const [x,y]=P(i+w/2,j+1.1,2.5),kr=13;s+=`<line x1="${f(x)}" y1="${f(y-kr)}" x2="${f(x)}" y2="${f(y-kr-10)}" stroke="#7d8792" stroke-width="1.5"/>`+Ci(x,y,kr,'#c9d1da','stroke="#7d8792" stroke-width="1.5"')+`<path d="M${f(x-9)} ${f(y-8)} h18 M${f(x-13)} ${f(y)} h26 M${f(x-9)} ${f(y+8)} h18 M${f(x)} ${f(y-13)} v26" stroke="#7d8792" stroke-width="1"/>`+E(x,y,6,kr,'none','stroke="#7d8792" stroke-width="1"')+
      [[-9,-9,'#fff'],[9,-4,'#ffd23f'],[-4,8,'#ff5fa2'],[10,9,'#3da9fc']].map(([u,v,c])=>`<path class="tw" transform="translate(${f(x+u)},${f(y+v)})" d="M0 -7 L1.8 -1.8 L7 0 L1.8 1.8 L0 7 L-1.8 1.8 L-7 0 L-1.8 -1.8Z" fill="${c}"/>`).join('')}
    {const [nx,ny]=P(i+w+.3,j+.6,2.2);s+=`<g class="hop" transform="translate(${f(nx)},${f(ny)})">${ICON.node.replace(/#fff/g,'#ffd23f')}</g>`}
    return {s,w,d:d+1.4,h:3,top:P(i+w/2,j+d/2,4.3)}},

  /* Racerbanen: målportal med lys, tribune med tag, pit med dæk, og sejrsskammel. Selve banen og bilerne tegnes af kortet. */
  race(i,j){const {w,d}=StjaerVerden.RACERBANE,mj=j+d/2-1;let s='';
    // dækvolde og halmballer inden for banen
    const daek=(a,b,c='#222222')=>cyl(a,b,.13,.1,c)+cyl(a,b,.13,.1,c,.1);
    for(let k=0;k<5;k++)s+=daek(i+2.2+k*.3,j+2.1,k%2?'#e63b2e':'#ffffff');
    // pit: lav garage med tre porte, værktøj og dækstabler
    {const a=i+w+.4,b=j+6.4;s+=box(a,b,1.4,2,.8,'#d9d4c8')+box(a-.08,b-.08,1.56,2.16,.12,'#3d7fd9',.8);for(let k=0;k<3;k++)s+=wL(a,b,2,0,0,0,0,'#000')+wR(a,b,1.4,.12+k*.64,0,.5,.6,['#e63b2e','#ffd23f','#3da9fc'][k]);
      s+=daek(a+1.7,b+.3)+daek(a+1.7,b+.3,'#222222')+cyl(a+1.7,b+.3,.13,.1,'#222222',.2)+daek(a+1.75,b+.75)+cyl(a+1.72,b+1.3,.1,.35,'#e63b2e')+kasse(a+1.6,b+1.6,.3,'#e63b2e')}
    // målportal med lyssignal og ternet banner
    s+=box(i+w-1.62,mj+.08,.18,.18,1.7,'#3a3f55')+box(i+w-.06,mj+.08,.18,.18,1.7,'#3a3f55')+box(i+w-1.62,mj+.08,1.74,.18,.14,'#3a3f55',1.7);
    for(let a=0;a<7;a++)for(let b=0;b<2;b++)s+=pg([[i+w-1.6+a*.245,mj+.27,1.25+b*.2],[i+w-1.355+a*.245,mj+.27,1.25+b*.2],[i+w-1.355+a*.245,mj+.27,1.45+b*.2],[i+w-1.6+a*.245,mj+.27,1.45+b*.2]],(a+b)%2?'#ffffff':'#222222');
    for(let k=0;k<4;k++){const [x,y]=P(i+w-1.3+k*.36,mj+.27,1.9);s+=Ci(x,y,5.5,'#222')+paere(x,y,k<2?'#e63b2e':'#7bd389',4)}
    // tribune med tilskuere (farvede prikker), tag og flag
    const ti=i+w+.35,tj=j+2.3;
    for(let k=0;k<4;k++)s+=box(ti+k*.36,tj,.36,3.8,.3+k*.3,['#3d7fd9','#3270c4','#2a62ad','#23548f'][k]);
    const pc=['#ffd23f','#ff8fab','#ffffff','#7bd389','#ff8c1a','#9d8df1'];for(let k=0;k<24;k++){const r=k%3,[x,y]=P(ti+.18+r*.36,tj+.3+Math.floor(k/3)*.46+r*.07,.42+r*.3);s+=Ci(x,y-4,4.6,pc[(k*5+r)%6])+(k%4===0?`<g class="hop">${Ci(x,y-12,3,pc[(k+2)%6])}</g>`:'')}
    s+=box(ti+1.36,tj,.1,.1,2.2,'#ffffff')+box(ti+1.36,tj+3.7,.1,.1,2.2,'#ffffff')+box(ti+.2,tj-.12,1.4,4.04,.12,'#e63b2e',2.2)+wR(ti+.2,tj-.12,1.4,0,2.2,4.04,.05,'#ffffff');
    s+=flag(ti+1.5,tj-.1,2.3,'#ffd23f',.5)+flag(ti+1.5,tj+3.9,2.3,'#3da9fc',.5);
    // sejrsskammel med pokal
    {const a=i+w-2.4,b=mj+2.2;s+=box(a,b,.4,.4,.3,'#c9d1da')+box(a+.4,b,.4,.4,.5,'#ffd23f')+box(a+.8,b,.4,.4,.2,'#c9a36a');
      const [x,y]=P(a+.6,b+.2,.5);s+=`<path d="M${f(x-6)} ${f(y-16)} h12 v5 a6 6 0 0 1 -12 0z" fill="#ffd23f" stroke="#c9a23a" stroke-width="1.5"/><rect x="${f(x-1.5)}" y="${f(y-6)}" width="3" height="5" fill="#c9a23a"/><rect x="${f(x-5)}" y="${f(y-2)}" width="10" height="3" fill="#c9a23a"/><path class="tw" transform="translate(${f(x+9)},${f(y-18)})" d="M0 -6 L1.5 -1.5 L6 0 L1.5 1.5 L0 6 L-1.5 1.5 L-6 0 L-1.5 -1.5Z" fill="#fff"/>`}
    s+=flag(i+w-.8,mj+.2,1.84,'#e63b2e',.5);
    return {s,w:3,d:3.6,h:2,i0:i+w-1.6,j0:tj,top:P(i+w-.8,mj,3.1),dybde:i+j+w+d/2}},
});

/* Tivolis øvrige ting (uden spil) */
const TIVOLI_TING={
  // karrusel med heste under et stribet tag
  karrusel(i,j){let s=cyl(i,j,1.05,.14,'#c9a36a')+cyl(i,j,.14,1.5,'#ffffff',.14);
    for(let k=0;k<7;k++){const a=k/7*6.283+.3,x0=i+.8*Math.cos(a)*.7-.8*Math.sin(a)*.7,[x,y]=P(i+.78*Math.cos(a),j+.78*Math.sin(a),.14);
      if(Math.sin(a)+Math.cos(a)<-.9)continue;
      s+=`<line x1="${f(x)}" y1="${f(y)}" x2="${f(x)}" y2="${f(y-58)}" stroke="#ffd23f" stroke-width="2.5"/>`+gr(x,y-22-(k%2)*8,`<rect x="-8" y="-5" width="15" height="8" rx="4" fill="${['#ff8fab','#6ec1e4','#ffffff','#ffd23f'][k%4]}"/><circle cx="8" cy="-8" r="4" fill="${['#ff8fab','#6ec1e4','#ffffff','#ffd23f'][k%4]}"/><path d="M-5 3 v5 M4 3 v5" stroke="#8a5a3c" stroke-width="2"/>`)}
    s+=stribekegle(i,j,1.2,.85,'#e63b2e','#ffffff',1.6,12);
    {const [x,y]=P(i,j,1.6);for(let k=0;k<8;k++){const v=Math.PI*(k+.5)/8;s+=paere(x-Math.cos(v)*1.2*RX,y+Math.sin(v)*1.2*RY+2,LYS[k%5],3.5)}}
    return s+flag(i,j,2.45,'#ffd23f',.5)},
  // kædeflyver: gynger, der hænger fra en top, som drejer
  flyver(i,j){let s=cyl(i,j,.7,.12,'#d9c7a0')+cyl(i,j,.13,2.3,'#3da9fc',.12);const [x,y]=P(i,j,2.5);
    let top=`<ellipse rx="50" ry="26" fill="#ff5fa2"/><ellipse rx="50" ry="26" fill="none" stroke="#ffd23f" stroke-width="4"/>`;
    s+=`<g>`;for(let k=0;k<8;k++){const a=k/8*6.283,gx=x+Math.cos(a)*62,gy=y+Math.sin(a)*32+40;s+=`<line x1="${f(x+Math.cos(a)*46)}" y1="${f(y+Math.sin(a)*24)}" x2="${f(gx)}" y2="${f(gy)}" stroke="#555" stroke-width="1.5"/><rect class="vip" x="${f(gx-5)}" y="${f(gy-3)}" width="10" height="8" rx="2" fill="${LYS[k%5]}"/>`}
    s+=`</g>`+gr(x,y,top)+kegle(i,j,.55,.6,'#ffd23f',2.55);
    return s+flag(i,j,3.15,'#e63b2e',.4)},
  // radiobiler under et halvtag
  radiobiler(i,j){const w=2.4,d=1.8;let s=box(i,j,w,d,.12,'#3a3f55')+flat(i+.1,j+.1,i+w-.1,j+d-.1,'#5b5f6b');
    [[.5,.5,'#e63b2e'],[1.5,.6,'#ffd23f'],[.9,1.2,'#3da9fc'],[1.9,1.3,'#7bd389']].forEach(([u,v,c])=>{const [x,y]=P(i+u,j+v,.12);s+=E(x,y,13,8,'#222')+E(x,y-3,11,6.5,c)+Ci(x+3,y-6,3,'#dff3fb')+`<line x1="${f(x-6)}" y1="${f(y-5)}" x2="${f(x-6)}" y2="${f(y-26)}" stroke="#7b7f8c" stroke-width="1.5"/>`});
    [[0,0],[w-.1,0],[0,d-.1],[w-.1,d-.1]].forEach(([u,v])=>s+=box(i+u,j+v,.1,.1,1.1,'#ffffff',.12));
    s+=box(i-.1,j-.1,w+.2,d+.2,.14,'#9d4edd',1.22);for(let k=0;k<6;k++){const [x,y]=P(i+.2+k*.4,j+d+.1,1.24);s+=paere(x,y,LYS[k%5],3.5)}
    return s},
  // bod med stribet markise: slags = 'sukker' (candyfloss), 'poelse' eller 'ballon'
  bod(i,j,slags){const c={sukker:'#ff8fab',poelse:'#e63b2e',ballon:'#3da9fc',is:'#7bd389',popcorn:'#ffd23f'}[slags];let s=box(i,j,.9,.7,.55,'#fff6d6')+wL(i,j,.7,0,.38,.9,.17,c);
    s+=ln([i+.04,j+.7,.55],[i+.04,j+.7,1.1],'#fff',2.5)+ln([i+.86,j+.7,.55],[i+.86,j+.7,1.1],'#fff',2.5);
    for(let k=0;k<6;k++)s+=pg([[i-.05+k*.167,j-.05,1.25],[i+.117+k*.167,j-.05,1.25],[i+.117+k*.167,j+.95,1.05],[i-.05+k*.167,j+.95,1.05]],k%2?'#ffffff':c);
    const [x,y]=P(i+.45,j+.45,.6);
    if(slags==='sukker')s+=Ci(x-8,y-10,7,'#ffb6d5')+`<line x1="${f(x-8)}" y1="${f(y-4)}" x2="${f(x-8)}" y2="${f(y+4)}" stroke="#fff" stroke-width="2"/>`+Ci(x+7,y-8,6,'#bfe9f7')+`<line x1="${f(x+7)}" y1="${f(y-3)}" x2="${f(x+7)}" y2="${f(y+4)}" stroke="#fff" stroke-width="2"/>`;
    else if(slags==='poelse')s+=`<rect x="${f(x-11)}" y="${f(y-7)}" width="22" height="7" rx="3.5" fill="#e9c85a"/><rect x="${f(x-13)}" y="${f(y-9)}" width="26" height="4.5" rx="2.2" fill="#c0503a"/><path d="M${f(x-9)} ${f(y-7.5)} q3 -3 6 0 t6 0 t6 0" stroke="#ffd23f" stroke-width="1.5" fill="none"/>`;
    else if(slags==='is')s+=`<path d="M${f(x-5)} ${f(y-6)} h10 l-5 12z" fill="#e9c85a"/>`+Ci(x,y-9,6,'#ff8fab')+Ci(x,y-16,4.5,'#fff6d6');
    else if(slags==='popcorn')s+=`<path d="M${f(x-7)} ${f(y+4)} l-2 -12 h18 l-2 12z" fill="#fff" stroke="#e63b2e" stroke-width="2"/>`+Ci(x-4,y-10,4,'#fff6c2')+Ci(x+2,y-12,4.5,'#fff6c2')+Ci(x+6,y-9,3.5,'#fff6c2');
    else{const [bx,by]=P(i+1,j+.8,.5);s+=`<g class="vip"><path d="M${f(bx)} ${f(by)} l-8 -32 M${f(bx)} ${f(by)} l1 -40 M${f(bx)} ${f(by)} l10 -30" stroke="#555" stroke-width="1"/>${Ci(bx-9,by-36,7,'#ff5fa2')}${Ci(bx+1,by-45,7,'#ffd23f')}${Ci(bx+11,by-34,7,'#7bd389')}</g>`}
    return s},
  // Tivolis port over Stjærvej: to tårne og en bue med lys
  port(i,j){let s='';const t=(a)=>box(a,j,.5,.5,1.6,'#ff5fa2')+box(a-.05,j-.05,.6,.6,.12,'#ffffff',1.6)+pyr(a-.08,j-.08,.66,.66,1.72,.7,'#ffd23f')+wL(a,j,.5,.14,.9,.22,.4,'#fff6c2')+flag(a+.25,j+.25,2.4,'#3da9fc',.4);
    s+=t(i-.7);const [x1,y1]=P(i-.2,j+.5,1.5),[x2,y2]=P(i+1.2,j+.5,1.5),mx=(x1+x2)/2,my=(y1+y2)/2-34;
    s+=`<path d="M${f(x1)} ${f(y1)} Q${f(mx)} ${f(my-30)} ${f(x2)} ${f(y2)}" stroke="#ffd23f" stroke-width="12" fill="none"/><path d="M${f(x1)} ${f(y1)} Q${f(mx)} ${f(my-30)} ${f(x2)} ${f(y2)}" stroke="#e63b2e" stroke-width="6" fill="none"/>`;
    for(let k=1;k<8;k++){const u=k/8,x=(1-u)*(1-u)*x1+2*u*(1-u)*mx+u*u*x2,y=(1-u)*(1-u)*y1+2*u*(1-u)*(my-30)+u*u*y2;s+=paere(x,y,'#fff6c2',3.5)}
    s+=`<polygon class="tw" points="${f(mx)},${f(my-42)} ${f(mx+5)},${f(my-29)} ${f(mx+18)},${f(my-29)} ${f(mx+8)},${f(my-20)} ${f(mx+12)},${f(my-7)} ${f(mx)},${f(my-15)} ${f(mx-12)},${f(my-7)} ${f(mx-8)},${f(my-20)} ${f(mx-18)},${f(my-29)} ${f(mx-5)},${f(my-29)}" fill="#ffd23f" stroke="#fff" stroke-width="2"/>`;
    return s+t(i+1.2)},
  // sø med svanebåde
  svanesoe(i,j){const [x,y]=P(i+1.3,j+1);let s=E(x,y,84,42,'#e8d9b0')+E(x,y,76,36,'#4fbfe9')+E(x-10,y-6,40,14,'#74d0f1');
    const svane=(u,v,c)=>gr(x+u,y+v,E(0,0,13,7,'#fff')+`<path d="M9 -2 q6 -16 0 -20" stroke="#fff" stroke-width="5" fill="none" stroke-linecap="round"/><path d="M9 -22 l7 2 l-6 3z" fill="#ff8c1a"/>`+E(-3,-3,6,3,c),'class="vip"');
    return s+svane(-30,-6,'#ff8fab')+svane(22,8,'#3da9fc')},
  // tekopper
  tekopper(i,j){let s=cyl(i,j,.8,.12,'#fff6d6');[[-.35,-.2,'#ff8fab'],[.35,-.15,'#7bd389'],[0,.38,'#3da9fc']].forEach(([u,v,c])=>{s+=cyl(i+u,j+v,.22,.22,c,.12,'#dff3fb');const [x,y]=P(i+u,j+v,.3);s+=`<path d="M${f(x+10)} ${f(y+2)} q9 2 3 9" stroke="${c}" stroke-width="3" fill="none"/>`});
    const [x,y]=P(i,j,.12);return s+cyl(i,j,.1,.5,'#ffd23f',.12)+kugle(i,j,.7,6,'#e63b2e')},
};
PYNT.push(['karrusel',11.2,-17.2],['flyver',17.3,-18.2],['radiobiler',8.6,-13.6],['bod',12.4,-12.4,'sukker'],['bod',13.7,-12.4,'poelse'],['bod',15,-12.4,'popcorn'],['bod',16.3,-12.4,'is'],['bod',7.6,-17.6-.0,'ballon'],
  ['port',10,-11.3],['svanesoe',6.6,-12.9],['tekopper',17.4,-15.2]);
const PYNT_TEGNER=Object.assign({},TIVOLI_TING);

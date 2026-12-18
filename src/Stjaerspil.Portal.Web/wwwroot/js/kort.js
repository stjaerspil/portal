/* Forsidens kort over Stjær: isometrisk SVG tegnet i browseren. Ingen afhængigheder, intet byggetrin. */
(()=>{
'use strict';
/* ---------- Konfiguration: én linje pr. sted. iso = [øst, syd] i gitteret ---------- */
const IA=-8,NI=18,JA=-10,NJ=16;  // kvadratisk gitter: 26 x 26 (i fra -8 i vest til 18 i øst, j fra -10 i nord til 16 i syd)
// Udvidet mod nord og vest 9/12-2026 efter Martins forslag (tegning i projektets bykort-udvidelse/).
const PLACES=[
  {id:'skolen',   name:'Skolen',      kind:'school', iso:[1.3,-1.7],   col:'#c8553d', icon:'star'},
  {id:'boernehaven',   name:'Børnehaven',  kind:'kinder', iso:[.8,1.4],   col:'#d08a3c', icon:'heart'},
  {id:'hallen',     name:'Hallen',      kind:'hall',   iso:[.4,4.2],  col:'#3d7fd9', icon:'ball'},
  {id:'tavernaen', name:'Tavernaen',   kind:'taverna',iso:[-3.6,6.6],   col:'#a9785a', icon:'heart'},
  {id:'soeen',      name:'Søen',        kind:'lake',   iso:[5.6,9.8],  col:'#2f9fd0', icon:'star'},
  {id:'kirken',   name:'Kirken',      kind:'church', iso:[11.4,9.7],col:'#d8473b', icon:'heart'},
  {id:'brugsen',   name:'Brugsen',     kind:'brugs',  iso:[15.2,8.9], col:'#d8232a', icon:'car'},
  {id:'bakkegaarden',   name:'Bakkegården', kind:'farm',   iso:[10.6,13.4],col:'#b5563c', icon:'star'},
  {id:'legepladsen',     name:'Legepladsen', kind:'play',   iso:[2.4,9.7],  col:'#3da9fc', icon:'ball'},
  {id:'borgen',   name:'Borgen',      kind:'castle', iso:[13.8,-5.4],col:'#7d6bd6', icon:'tower'},
  {id:'gamleskole', name:'Den gamle skole', kind:'oldschool', iso:[15.3,13.3],col:'#b5452f', icon:'train'},
  {id:'bondegaarden', name:'Bondegården', kind:'nygaard', iso:[6.8,5.6], col:'#e0a526', icon:'star'},
  {id:'spejderhytten', name:'Spejderhytten', kind:'scout', iso:[-7.4,6.6], col:'#6f8f6a', icon:'heart'},
  {id:'baalhytten', name:'Bålhytten', kind:'firehut', iso:[4.8,-3.6], col:'#e8742a', icon:'ball'},
  {id:'engsoeen', name:'Regnvandssøen', kind:'meadowlake', iso:[12,-9.6], col:'#2f9fd0', icon:'star'},
  {id:'hullet', name:'Hullet', kind:'hole', iso:[1.5,-6.6], col:'#2b2d33', icon:'star'},
];
const ROADS=[ // hovedveje som rektangler: [i0,j0,i1,j1]
  [IA,11.7,NI,12.7],    // Vesterbro / Østerbro
  [10.2,JA,11.2,11.7],  // Stjærvej
];
// små veje: skolevejen (fra Stjærvej syd om skolen og ned øst om Hallen), Toftkjærvej, vejen mod nordøst fra Østerbro og vejene mod syd
const LANES=[[3.6,3.9,10.2,4.3],[3.6,4.3,4,7.3],[-.4,9.8,0,11.7],[11.2,5,NI,5.4],[17.2,7.2,17.6,11.7],[17.6,7.2,NI,7.6],
  [3.2,12.7,3.6,NJ],[7.1,12.7,7.5,NJ],[14.8,12.7,15.2,NJ]];
const LANE_SKRAA=[[3.6,7.3,0],[4,7.3,0],[0,9.8,0],[-.4,9.8,0]];  // skolevejen skråt mod sydvest forbi Tavernaen
const BAEK=[[-2.4,JA],[-2.8,-7],[-3.6,-5],[-4.2,-3.4],[-5,-1],[-6.2,1.2],[-6.6,2.4]]; // Møgeleng Bæk gennem skoven
const svg=document.getElementById('kort');
if(!svg)return;
document.documentElement.classList.add('har-kort');
/* Spillene kommer fra konfigurationen (FrontPage:Games) som links i #spil: sted -> navn og adresse */
const GAMES={};
document.querySelectorAll('#spil a[data-sted]').forEach(a=>{GAMES[a.dataset.sted]={name:a.textContent.trim(),url:a.href}});
let rnd=7;const R=()=>(rnd=rnd*16807%2147483647)/2147483647;
const f=n=>n.toFixed(1);
const hx=h=>[1,3,5].map(k=>parseInt(h.slice(k,k+2),16));
const toh=a=>'#'+a.map(v=>Math.max(0,Math.min(255,Math.round(v))).toString(16).padStart(2,'0')).join('');
const shade=(h,a)=>{const c=hx(h);return toh(c.map(v=>a<0?v*(1+a):v+(255-v)*a))};

const ICON={
  star:'<polygon points="0,-18 5,-6 18,-6 8,2 12,16 0,8 -12,16 -8,2 -18,-6 -5,-6" fill="#fff"/>',
  heart:'<path d="M0 14 C-22 0 -16 -18 0 -8 C16 -18 22 0 0 14Z" fill="#fff"/>',
  ball:'<circle r="15" fill="#fff"/><path d="M-15 0 Q0 -10 15 0 M0 -15 Q-8 0 0 15" stroke="#888" stroke-width="3" fill="none"/>',
  tower:'<path d="M-13 16 V-16 H-7 V-9 H-3 V-16 H3 V-9 H7 V-16 H13 V16Z" fill="#fff"/><path d="M-4 16 V6 A4 4 0 0 1 4 6 V16Z" fill="#888"/>',
  train:'<path d="M-17 9 V-5 H-3 V-15 H15 V9Z" fill="#fff"/><rect x="-14" y="-15" width="6" height="8" fill="#fff"/><rect x="2" y="-10" width="8" height="7" fill="#888"/><circle cx="-9" cy="11" r="5" fill="#333"/><circle cx="8" cy="11" r="5" fill="#333"/>',
  car:'<rect x="-18" y="-6" width="36" height="14" rx="4" fill="#fff"/><path d="M-10 -6 L-6 -15 H8 L12 -6Z" fill="#fff"/><circle cx="-9" cy="9" r="5" fill="#333"/><circle cx="9" cy="9" r="5" fill="#333"/>',
};
const bubble=(g,x,y)=>`<g transform="translate(${f(x)},${f(y)})"><g class="bub"><circle r="30" fill="${g.col}" stroke="#fff" stroke-width="5"/>${ICON[g.icon]}</g></g>`;
// Ingen style-attributter i markup (CSP: style-src 'self'); forsinkelser sættes bagefter via CSSOM.
const wrap=(g,i,inner,hit,top)=>`<g class="bld" data-id="${g.id}" data-n="${i}" data-tx="${f(top[0])}" data-ty="${f(top[1])}" tabindex="0" role="button">
 <g class="pop"><g class="wob">${hit}${inner}</g></g></g>`;

/* ---------- Isometrisk motor ---------- */
const T=40,C=.866;
const P=(i,j,z=0)=>[(i-j-2)*C*T,(i+j+2)*.5*T-z*T]; // fast nulpunkt: (0,-2) er øverst, som før udvidelsen
const pts=a=>a.map(p=>P(...p).map(f).join(',')).join(' ');
const pg=(a,fill,x='')=>`<polygon points="${pts(a)}" fill="${fill}" ${x}/>`;
const flat=(i0,j0,i1,j1,c,z=0)=>pg([[i0,j0,z],[i1,j0,z],[i1,j1,z],[i0,j1,z]],c);
const ln=(a,b,c,w=4)=>{const [x1,y1]=P(...a),[x2,y2]=P(...b);return `<line x1="${f(x1)}" y1="${f(y1)}" x2="${f(x2)}" y2="${f(y2)}" stroke="${c}" stroke-width="${w}" stroke-linecap="round"/>`};
function box(i,j,w,d,h,c,z=0){
  return pg([[i+w,j,z],[i+w,j+d,z],[i+w,j+d,z+h],[i+w,j,z+h]],shade(c,-.22))+
         pg([[i,j+d,z],[i+w,j+d,z],[i+w,j+d,z+h],[i,j+d,z+h]],c)+
         pg([[i,j,z+h],[i+w,j,z+h],[i+w,j+d,z+h],[i,j+d,z+h]],shade(c,.25));
}
function gable(i,j,w,d,h,r,c,wall){
  return pg([[i,j,h],[i+w,j,h],[i+w,j+d/2,h+r],[i,j+d/2,h+r]],shade(c,.2))+
         pg([[i+w,j,h],[i+w,j+d,h],[i+w,j+d/2,h+r]],shade(wall,-.22))+
         pg([[i,j+d,h],[i+w,j+d,h],[i+w,j+d/2,h+r],[i,j+d/2,h+r]],c);
}
function gableJ(i,j,w,d,h,r,c,wall){ // tagryg nord-syd
  return pg([[i,j,h],[i,j+d,h],[i+w/2,j+d,h+r],[i+w/2,j,h+r]],shade(c,.2))+
         pg([[i+w,j,h],[i+w,j+d,h],[i+w/2,j+d,h+r],[i+w/2,j,h+r]],shade(c,-.12))+
         pg([[i,j+d,h],[i+w,j+d,h],[i+w/2,j+d,h+r]],wall);
}
function pyr(i,j,w,d,h,r,c){const a=[i+w/2,j+d/2,h+r];
  return pg([[i,j+d,h],[i+w,j+d,h],a],c)+pg([[i+w,j,h],[i+w,j+d,h],a],shade(c,-.25));}
const wL=(i,j,d,u,v,ww,wh,c)=>pg([[i+u,j+d,v],[i+u+ww,j+d,v],[i+u+ww,j+d,v+wh],[i+u,j+d,v+wh]],c);
const wR=(i,j,w,u,v,ww,wh,c)=>pg([[i+w,j+u,v],[i+w,j+u+ww,v],[i+w,j+u+ww,v+wh],[i+w,j+u,v+wh]],c);
const hitIso=(i,j,w,d,h)=>`<polygon class="hit" points="${pts([[i-.3,j-.3,0],[i+w+.3,j-.3,0],[i+w+.3,j+d+.3,0],[i-.3,j+d+.3,0]])}" fill="transparent"/>`+
  `<polygon class="hit" points="${pts([[i-.3,j-.3,h],[i+w+.3,j-.3,h],[i+w+.3,j+d+.3,0],[i-.3,j+d+.3,0],[i-.3,j+d+.3,h]])}" fill="transparent"/>`;
const fir=(i,j,s=1)=>{const [x,y]=P(i,j),g='#2e8b57';let o=`<ellipse cx="${f(x)}" cy="${f(y)}" rx="${14*s}" ry="${7*s}" fill="#000" opacity=".12"/><rect x="${f(x-3)}" y="${f(y-10*s)}" width="6" height="${10*s}" fill="#7a4b2a"/>`;
  for(let k=0;k<3;k++){const b=y-8*s-k*15*s,w=(17-k*4)*s,h=24*s;o+=`<polygon points="${f(x-w)},${f(b)} ${f(x)},${f(b-h)} ${f(x)},${f(b)}" fill="${shade(g,.12)}"/><polygon points="${f(x)},${f(b)} ${f(x)},${f(b-h)} ${f(x+w)},${f(b)}" fill="${shade(g,-.12)}"/>`}
  return o};
const tree=(i,j)=>{const [x,y]=P(i,j),g='#3fa34d';
  return `<ellipse cx="${f(x)}" cy="${f(y)}" rx="18" ry="9" fill="#000" opacity=".12"/><rect x="${f(x-4)}" y="${f(y-22)}" width="8" height="22" fill="#7a4b2a"/><circle cx="${f(x)}" cy="${f(y-38)}" r="22" fill="${g}"/><circle cx="${f(x-7)}" cy="${f(y-45)}" r="10" fill="${shade(g,.25)}"/>`};

/* Bakkegården efter Martins fotos (4/12-2026): L-formet gård i røde mursten med sort sokkel og lyst falstag.
   Hovedlængen (øst-vest) har tre store hvide trapezkviste, et højt glasparti over hovedindgangen, små buede
   staldvinduer og en gavl mod øst med buede vinduer. Sidelængen (nord-syd) er lavere og har én kvist.
   I gården: græs med kampesten, flisesti langs murene og asfalt med to parkerede biler.
   Bruger P, pg, flat, box, gable, gableJ, wL, wR, ln og shade fra kortet. */
function farm(i,j){
  var br='#b5563c',lys='#d9906f',sok='#2b2d33',rf='#b9c1ca',hv='#f4f6f8',fr='#30343b',gl='#7591a8',W=3.2,D=1,hm=.9,rm=.9;
  var s='',k;
  var fS=function(J){return function(u,z){return [i+u,J,z]}};          // sydvendt mur: u langs øst
  var fE=function(I,j0){return function(u,z){return [I,j0+u,z]}};       // østvendt mur: u langs syd
  var poly=function(a,c){return pg(a,c)};
  var bue=function(F,u,v,ww,wh,a,c){var p=[F(u,v),F(u+ww,v)];for(var t=0;t<=6;t++){var g=t/6*Math.PI;p.push(F(u+ww/2+ww/2*Math.cos(g),v+wh-a+a*Math.sin(g)))}return poly(p,c)};
  var rund=function(F,u,v,r,c){var p=[];for(var t=0;t<12;t++){var g=t/12*2*Math.PI;p.push(F(u+r*Math.cos(g),v+r*1.1*Math.sin(g)))}return poly(p,c)};
  var streg=function(F,a,b,c,w){return ln(F(a[0],a[1]),F(b[0],b[1]),c,w)};
  // buet staldvindue: lys murstensbue, mørk ramme, glas og sprosser
  var vindue=function(F,u,v,ww,wh){return bue(F,u-.03,v,ww+.06,wh+.05,ww*.32,lys)+bue(F,u,v,ww,wh,ww*.28,fr)+bue(F,u+.025,v+.03,ww-.05,wh-.06,ww*.22,gl)+
    streg(F,[u+ww/2,v+.03],[u+ww/2,v+wh-.03],fr,1)+streg(F,[u+.02,v+wh*.48],[u+ww-.02,v+wh*.48],fr,1)};
  var dor=function(F,u,ww,wh,c){return poly([F(u,0),F(u+ww,0),F(u+ww,wh),F(u,wh)],c||'#4a4f57')+poly([F(u-.02,wh),F(u+ww+.02,wh),F(u+ww+.02,wh+.04),F(u-.02,wh+.04)],lys)};
  var mur=function(F,len,h){var o='';for(var v=.15;v<h;v+=.15)o+=poly([F(0,v),F(len,v),F(len,v+.012),F(0,v+.012)],shade(br,-.14));
    return o+poly([F(0,0),F(len,0),F(len,.1),F(0,.1)],sok)};
  // trapezkvist på sydsiden af hovedlængen: hvid ramme, bredest forneden; skrå side mod øst eller vest
  var kvist=function(u,bw,hh,skraa){var J=j+D-.12,z0=hm+rm*.24,z1=z0+hh,jb=j+D-(z1-hm)/rm*(D/2),F=fS(J);
    var bL=u,bR=u+bw,tL=skraa<0?u+bw*.3:u,tR=skraa<0?u+bw:u+bw*.7;
    if(skraa===0){tL=u+bw*.14;tR=u+bw*.86}
    var o=poly([[i+tL,J,z1],[i+tR,J,z1],[i+tR,jb,z1],[i+tL,jb,z1]],shade(rf,.3))+poly([[i+bR,J,z0],[i+tR,J,z1],[i+tR,jb,z1]],shade(rf,-.18));
    o+=poly([F(bL,z0),F(bR,z0),F(tR,z1),F(tL,z1)],hv);
    var e=.045,iL=bL+e,iR=bR-e,jL=tL+e*(tL>bL?1.6:1),jR=tR-e*(tR<bR?1.6:1);
    o+=poly([F(iL,z0+e),F(iR,z0+e),F(jR,z1-e),F(jL,z1-e)],gl);
    var m=(iL+iR+jL+jR)/4;o+=streg(F,[m,z0+e],[m,z1-e],fr,1.2)+streg(F,[(iL+jL)/2,z0+hh*.55],[(iR+jR)/2,z0+hh*.55],fr,1);
    return o};

  // gården: asfalt, flisesti langs murene, græs med kampesten og bede
  s+=flat(i+.9,j+1,i+W,j+2.8,'#7b8088')+flat(i+.9,j+1,i+W,j+1.16,'#cbbfa6')+flat(i+.9,j+1,i+1.06,j+2.8,'#cbbfa6');
  s+=flat(i+1.06,j+1.16,i+2.05,j+2.3,'#8fd16a');
  [[1.4,1.5],[1.75,1.85],[1.3,2.0]].forEach(function(p){var c=P(i+p[0],j+p[1]);s+='<ellipse cx="'+c[0].toFixed(1)+'" cy="'+c[1].toFixed(1)+'" rx="9" ry="4.5" fill="#4f8a3a"/>'});
  for(k=0;k<7;k++){var c=k<4?P(i+1.12+k*.29,j+2.3):P(i+2.05,j+2.3-(k-3)*.29);s+='<ellipse cx="'+c[0].toFixed(1)+'" cy="'+(c[1]-2).toFixed(1)+'" rx="5" ry="3.5" fill="'+(k%2?'#a7a29a':'#8f8a83')+'"/>'}

  // hovedlængen
  s+=box(i,j,W,D,hm,br)+mur(fS(j+D),W,hm)+mur(fE(i+W,j),D,hm);
  s+=gable(i-.04,j-.06,W+.08,D+.12,hm,rm*1.12,rf,br);
  for(k=.12;k<W;k+=.14)s+=ln([i+k,j+D+.06,hm],[i+k,j+D/2,hm+rm*1.12],shade(rf,-.07),1);
  var S=fS(j+D);
  [.98,1.28,2.12,2.68,2.95].forEach(function(u){s+=vindue(S,u,.3,.2,.36)});
  s+=dor(S,2.4,.17,.62);
  // gavlen mod øst: buede vinduer forneden, et højt buet vindue og et rundt vindue i gavltrekanten
  var E=fE(i+W+.04,j);
  s+=vindue(E,.16,.3,.18,.36)+vindue(E,.66,.3,.18,.36)+vindue(E,.42,.98,.16,.5)+rund(E,.5,1.68,.06,lys)+rund(E,.5,1.68,.04,fr);
  // det høje glasparti over hovedindgangen: mørk beklædning med dobbeltdør, hvid trapez med glas op mod rygningen
  var u0=1.62,bw=.36,zt=hm+rm*.95,jt=j+D-(zt-hm)/(rm*1.12)*(D/2),G=fS(j+D+.02),tl=u0+.05,tr=u0+bw-.05;
  s+=poly([G(u0,0),G(u0+bw,0),G(u0+bw,hm),G(u0,hm)],'#4a4f57')+poly([G(u0+.06,0),G(u0+bw-.06,0),G(u0+bw-.06,.62),G(u0+.06,.62)],'#30343b')+streg(G,[u0+bw/2,0],[u0+bw/2,.62],'#6b7078',1);
  s+=poly([[i+tl,j+D+.02,zt],[i+tr,j+D+.02,zt],[i+tr,jt,zt],[i+tl,jt,zt]],shade(rf,.3))+poly([[i+u0+bw,j+D+.02,hm],[i+tr,j+D+.02,zt],[i+tr,jt,zt]],shade(rf,-.18));
  s+=poly([G(u0,hm),G(u0+bw,hm),G(tr,zt),G(tl,zt)],hv)+poly([G(u0+.05,hm+.04),G(u0+bw-.05,hm+.04),G(tr-.04,zt-.05),G(tl+.04,zt-.05)],gl);
  s+=streg(G,[u0+bw/2,hm+.04],[u0+bw/2,zt-.05],fr,1.2)+streg(G,[u0+.05,hm+.3],[u0+bw-.05,hm+.3],fr,1);
  // tre trapezkviste
  s+=kvist(1.14,.38,.5,-1)+kvist(2.2,.4,.5,1)+kvist(2.72,.42,.5,1);

  // sidelængen (lavere, tag nord-syd) med flisesti og én kvist mod øst
  var I=i,J0=j+1,w2=.9,d2=1.8,h2=.75,r2=.65;
  s+=box(I,J0,w2,d2,h2,br)+mur(fE(I+w2,J0),d2,h2)+mur(fS(J0+d2),w2,h2);
  s+=gableJ(I-.05,J0,w2+.1,d2+.05,h2,r2*1.1,rf,br);
  for(k=.1;k<d2;k+=.14)s+=ln([I+w2+.05,J0+k,h2],[I+w2/2,J0+k,h2+r2*1.1],shade(rf,-.18),1);
  var Ost=fE(I+w2,J0);
  [.1,.38,.66].forEach(function(u){s+=vindue(Ost,u,.28,.18,.32)});
  s+=dor(Ost,.95,.16,.58)+poly([Ost(1.22,.28),Ost(1.38,.28),Ost(1.38,.6),Ost(1.22,.6)],fr)+poly([Ost(1.24,.3),Ost(1.36,.3),Ost(1.36,.58),Ost(1.24,.58)],gl)+dor(Ost,1.5,.24,.58,'#5c4a3d');
  var Sg=fS(J0+d2+.05);
  s+=vindue(Sg,.36,.28,.18,.32)+bue(Sg,.4,.95,.1,.18,.04,fr);
  // kvisten på sidelængens østside: hvid trapez, skrå side mod syd
  var I0=I+w2-.1,z0=h2+r2*1.1*(.1/(w2/2)),z1=z0+.4,ib=I+w2-(z1-h2)/(r2*1.1)*(w2/2),K=function(u,z){return [I0,J0+u,z]},a=.75,b=1.1;
  s+=poly([[I0,J0+a,z1],[I0,J0+b-.1,z1],[ib,J0+b-.1,z1],[ib,J0+a,z1]],shade(rf,.3))+poly([[I0,J0+b,z0],[I0,J0+b-.1,z1],[ib,J0+b-.1,z1]],shade(rf,-.05));
  s+=poly([K(a,z0),K(b,z0),K(b-.1,z1),K(a,z1)],shade(hv,-.12))+poly([K(a+.04,z0+.04),K(b-.04,z0+.04),K(b-.12,z1-.04),K(a+.04,z1-.04)],gl)+ln(K(a+.17,z0+.04),K(a+.17,z1-.04),fr,1);

  // to parkerede biler på asfalten
  [[2.35,1.75,'#f4f4f4'],[2.4,2.25,'#c3c9cf']].forEach(function(c){s+=box(i+c[0],j+c[1],.5,.26,.13,c[2],.04)+box(i+c[0]+.12,j+c[1]+.02,.26,.22,.1,'#9fb7c9',.17)+box(i+c[0]+.12,j+c[1]+.02,.26,.22,.02,shade(c[2],-.1),.27);
    [[.1,.26],[.4,.26]].forEach(function(h){var q=P(i+c[0]+h[0],j+c[1]+h[1],.04);s+='<circle cx="'+q[0].toFixed(1)+'" cy="'+q[1].toFixed(1)+'" r="3" fill="#222"/>'})});
  return s;
}

/* Brugsen efter Martins fotos (4/12-2026): murstenshus i to etager med rødt tegltag, halvvalm mod øst, skorsten og
   hvide vinduer. Foran en lav butiksfront med store hvide glaspartier, rød bund, betonsokkel og et rødt skilt ved
   hjørnet. Til højre (lidt tilbagetrukket) en lav, lang murstenstilbygning med fladt tag. På butiksfrontens tag står den lille togbane:
   grøn kasse med et tog og bag den en malet snebakke med grantræer og en tunnelbue. Ingen biler eller vogne. */
function brugs(i,j){
  var br='#b5563c',tg='#a9452c',hv='#f6f3ec',gl='#7fa6bf',rd='#d8232a',gr='#3f7d4a',s='',k;
  var fS=function(J){return function(u,z){return [i+u,J,z]}}, fE=function(I,j0){return function(u,z){return [I,j0+u,z]}};
  var rekt=function(F,u,v,ww,wh,c){return pg([F(u,v),F(u+ww,v),F(u+ww,v+wh),F(u,v+wh)],c)};
  var mur=function(F,len,h){var o='';for(var v=.15;v<h;v+=.15)o+=rekt(F,0,v,len,.012,shade(br,-.14));return o};
  var vindue=function(F,u,v,ww,wh){return rekt(F,u,v,ww,wh,hv)+rekt(F,u+.035,v+.035,ww-.07,wh-.07,gl)+rekt(F,u+ww/2-.015,v+.035,.03,wh-.07,hv)+rekt(F,u-.03,v-.04,ww+.06,.04,shade(br,-.2))};
  var gran=function(F,u,v,hh){return pg([F(u-hh*.32,v),F(u+hh*.32,v),F(u,v+hh)],'#3c8a4e')};

  // huset: to etager, tegltag med halvvalm mod øst og skorsten
  var W=1.5,D=1.2,h=1.45,r=.85;
  s+=box(i,j,W,D,h,br)+mur(fS(j+D),W,h)+mur(fE(i+W,j),D,h);
  s+=gable(i-.05,j-.07,W+.1,D+.14,h,r,tg,br);
  for(k=.1;k<W;k+=.12)s+=ln([i+k,j+D+.07,h],[i+k,j+D/2,h+r],shade(tg,-.12),1);
  var E=i+W+.05,m=j+D/2;   // halvvalm: et lille skråt tagstykke øverst på østgavlen
  s+=pg([[E,m-.26,h+r*.62],[E,m+.26,h+r*.62],[E-.22,m,h+r]],shade(tg,-.2))+ln([E,m-.26,h+r*.62],[E,m+.26,h+r*.62],shade(tg,-.35),2);
  s+=box(i+.3,j+.42,.18,.18,.45,shade(br,-.08),h+r*.55)+box(i+.27,j+.39,.24,.24,.05,'#6b4a3c',h+r*.55+.45);
  var S=fS(j+D);[.12,.55,.98].forEach(function(u){s+=vindue(S,u,.95,.32,.36)});
  s+=vindue(fE(i+W,j),.42,.95,.3,.36)+vindue(fE(i+W+.05,j),.47,1.62,.2,.26);

  // tilbygningen mod øst: lang og lav i mursten med fladt tag
  var I=i+W,J1=j-.5,w3=.8,d3=1.7,h3=1.1;
  var Sx=function(u,z){return [I+u,J1+d3,z]};
  s+=box(I,J1,w3,d3,h3,br)+mur(Sx,w3,h3);
  s+=mur(fE(I+w3,J1),d3,h3)+box(I-.02,J1-.02,w3+.04,d3+.04,.06,'#6b7079',h3);
  s+=rekt(Sx,0,0,w3,.08,'#3a3d44')+rekt(fE(I+w3,J1),0,0,d3,.08,'#2b2d33')+rekt(fE(I+w3,J1),.5,.2,.12,.55,'#5d6670');
  // butiksfronten: lav, fladt tag, hvide glaspartier over rød bund og betonsokkel
  var J0=j+D,w2=1.8,d2=.95,h2=.78,F=fS(J0+d2),Fe=fE(i+w2,J0);
  s+=box(i,J0,w2,d2,h2,hv)+box(i-.04,J0-.02,w2+.08,d2+.06,.1,'#5a5f68',h2);
  s+=rekt(F,0,0,w2,.1,'#b9b5ad')+rekt(F,0,.1,w2,.24,rd);
  for(k=0;k<7;k++)s+=rekt(F,.05+k*.265,.36,.22,.36,gl);
  s+=rekt(F,.3,.1,.22,.62,'#5d7a8c')+rekt(F,.4,.1,.02,.62,hv);   // indgang
  s+=rekt(Fe,0,0,d2,.1,'#b9b5ad')+rekt(Fe,0,.1,d2,.24,shade(rd,-.18))+rekt(Fe,.06,.36,.38,.36,shade(gl,-.15))+rekt(Fe,.5,.36,.38,.36,shade(gl,-.15));

  // togbanen på taget: malet snebakke med grantræer og tunnelbue bag en grøn kasse med et lille tog
  var Bk=fS(J0+.3),z0=h2+.1;
  s+=rekt(Bk,.45,z0,1.25,.5,'#dfe8f0')+pg([Bk(.45,z0),Bk(1.7,z0),Bk(1.7,z0+.3),Bk(1.3,z0+.22),Bk(.9,z0+.08),Bk(.45,z0+.16)],'#f4efe0');
  [[.6,.18],[.82,.14],[1.08,.22],[1.2,.16],[1.45,.2]].forEach(function(t){s+=gran(Bk,t[0],z0+.05,t[1]+.1)});
  var bue=[];for(k=0;k<=8;k++){var a=k/8*Math.PI;bue.push(Bk(1.56+.1*Math.cos(a),z0+.12+.1*Math.sin(a)))}
  s+=pg([Bk(1.44,z0),Bk(1.68,z0),Bk(1.68,z0+.12)].concat(bue.slice().reverse().map(function(p){return p})).concat([Bk(1.44,z0+.12)]),'#c46a4d');
  var hul=[Bk(1.48,z0),Bk(1.64,z0)];for(k=0;k<=8;k++){var b=k/8*Math.PI;hul.push(Bk(1.56+.07*Math.cos(b),z0+.12+.07*Math.sin(b)))}
  s+=pg(hul,'#2e3a2f');
  s+=box(i+.4,J0+.32,1.35,.28,.14,gr,h2+.1)+rekt(fS(J0+.6),.4,h2+.1,1.35,.14,shade(gr,-.05));
  var tz=h2+.24,ti=i+.6;
  s+=box(ti,J0+.38,.2,.14,.1,'#2b2f38',tz)+box(ti+.02,J0+.38,.08,.14,.07,'#2b2f38',tz+.1);
  [.23,.46,.69].forEach(function(o,n){s+=box(ti+o,J0+.38,.2,.14,.09,['#d8232a','#2f66d0','#d8232a'][n],tz)});

  // skiltet ved hjørnet: rødt med hvid streg (ingen tekst)
  var Sk=fS(J0+d2+.03);
  s+=rekt(Sk,.04,h2+.12,.42,.5,rd)+rekt(Sk,.1,h2+.42,.3,.035,hv)+rekt(Sk,.14,h2+.3,.22,.03,hv)+rekt(Sk,.2,h2,.03,.12,'#6b7078');

  return s;
}

function building(g,n){
  const [i,j]=g.iso, win='#bfe9f7';
  let s='',w,d,h,top,hit;
  if(g.kind==='mill'){w=1.5;d=1.5;h=2.6;
    s=box(i,j,w,d,h,'#f4efe6')+pyr(i-.1,j-.1,w+.2,d+.2,h,1,'#e2453c')+wL(i,j,d,.5,0,.5,.8,'#7a4b2a')+wR(i,j,w,.55,1.5,.4,.45,win);
    const [bx,by]=P(i+w/2,j+d+.05,h-.1);let bl='';
    for(let k=0;k<4;k++)bl+=`<g transform="rotate(${k*90})"><path d="M-7 -8 L7 -8 L11 -86 L-11 -86Z" fill="#fff" stroke="#8a5a3c" stroke-width="2.5"/><path d="M-9 -30 H9 M-10 -52 H10 M-10 -72 H10" stroke="#8a5a3c" stroke-width="2"/></g>`;
    s+=`<g transform="translate(${f(bx)},${f(by)})"><g class="spin">${bl}</g><circle r="8" fill="#5a3a24"/></g>`;
    top=P(i+w/2,j+d/2,h+2.2);
  }else if(g.kind==='church'){d=1.5;const wh='#fbf7ee',st='#cdb9a0',rd='#d9603a',gl='#3b4a6b';
    s=box(i,j+.1,.9,1.3,2.5,wh)+gable(i,j+.1,.9,1.3,2.5,.8,rd,wh)+wL(i,j+.1,1.3,.28,1.8,.12,.3,gl)+wL(i,j+.1,1.3,.5,1.8,.12,.3,gl);
    const n=i+.9;s+=box(n,j,1.7,d,1.15,st)+gable(n,j,1.7,d,1.15,.9,rd,'#ffffff');
    for(let k=0;k<6;k++)s+=wL(n,j,d,.08+k*.27,.08+(k*2%3)*.32,.22,.18,k%2?'#dcc9b2':'#bda58c');
    s+=wL(n,j,d,.75,.4,.2,.5,gl)+wL(n,j,d,1.25,.4,.2,.5,gl)+wL(n,j,d,.25,0,.25,.5,'#7a4b2a');
    const c=n+1.7;s+=box(c,j+.2,.8,1.1,.95,st)+gable(c,j+.2,.8,1.1,.95,.65,rd,st)+wL(c,j+.2,1.1,.3,.35,.2,.4,gl)+wR(c,j+.2,.8,.2,.2,.2,.18,'#bda58c')+wR(c,j+.2,.8,.6,.5,.25,.18,'#dcc9b2');
    w=3.4;top=P(i+.45,j+.75,4.1);h=3.3;
  }else if(g.kind==='bakery'){w=2;d=1.8;h=1.6;const y=g.wall||'#ffd23f';
    s=box(i,j,w,d,h,y)+gable(i,j,w,d,h,.9,g.roof||'#8a4b2a',y)+wL(i,j,d,.25,.1,.5,.9,'#7a4b2a')+wL(i,j,d,1,.5,.8,.6,win)+wR(i,j,w,.5,.6,.8,.6,win);
    for(let k=0;k<5;k++)s+=pg([[i+.9+k*.2,j+d,1.25],[i+1.1+k*.2,j+d,1.25],[i+1.1+k*.2,j+d+.35,.95],[i+.9+k*.2,j+d+.35,.95]],k%2?'#fff':(g.roof||'#e63b2e'));
    top=P(i+w/2,j+d/2,h+1.9);h=2.5;
  }else if(g.kind==='fire'){w=2.4;d=1.8;h=1.8;const r=g.wall||'#e63b2e';
    s=box(i+.2,j-.6,.8,.8,3.1,shade(r,-.12))+pyr(i+.15,j-.65,.9,.9,3.1,.6,'#3a3f55')+box(i,j,w,d,h,r)+box(i-.05,j-.05,w+.1,d+.1,.12,shade(r,-.4),h);
    for(let k=0;k<2;k++){s+=wL(i,j,d,.25+k*1.1,0,.9,1.2,'#fff');for(let q=1;q<4;q++)s+=wL(i,j,d,.25+k*1.1,q*.3,.9,.04,'#c0c4d4');}
    s+=wR(i,j,w,.5,1,.8,.5,win);
    const [bx,by]=P(i+.6,j-.2,3.75);s+=`<circle cx="${f(bx)}" cy="${f(by)}" r="7" fill="#3da9fc" class="tw"/>`;
    top=P(i+w/2,j+d/2,h+2.6);h=3.8;
  }else if(g.kind==='firs'){w=2.2;d=2;h=1.6;
    s=flat(i-.1,j-.1,i+w+.1,j+d+.1,'#79c257');const a=[];
    for(let x=0;x<4;x++)for(let y=0;y<4;y++)a.push([i+.25+x*.57,j+.2+y*.53,.8+((x*3+y*5)%4)*.12]);
    a.sort((p,q)=>p[0]+p[1]-q[0]-q[1]).forEach(([x,y,sc])=>s+=fir(x,y,sc));
    top=P(i+w/2,j+d/2,2.6);
  }else if(g.kind==='school'){w=4;d=1.5;const br='#d2674d',cn='#a9a39a',mt='#b9bec6',gl='#5d7a8c';
    s=box(i+.4,j-1.2,1.7,1,.8,br)+gable(i+.4,j-1.2,1.7,1,.8,.5,'#8a8f96',br)+wR(i+.4,j-1.2,1.7,.3,.25,.4,.35,win)+
      box(i-1,j-1,.9,2.3,.8,br)+gableJ(i-1,j-1,.9,2.3,.8,.5,'#8a8f96',br)+wL(i-1,j-1,2.3,.25,.25,.4,.35,win)+
      box(i,j+.2,1.8,1.2,.8,br)+gable(i,j+.2,1.8,1.2,.8,.5,'#8a8f96',br);
    for(let k=0;k<3;k++)s+=wL(i,j+.2,1.2,.15+k*.55,.25,.4,.35,win);
    s+=box(i+1.8,j+.1,.7,1.3,1.9,cn)+wL(i+1.8,j+.1,1.3,.1,1.5,.5,.14,'#2f66d0')+wL(i+1.8,j+.1,1.3,.2,0,.3,.6,gl);
    const b=i+2.5;s+=box(b,j,1.5,d,1.5,mt)+pg([[b,j+d,1.5],[b+1.5,j+d,1.5],[b+1.5,j+d,1.85]],mt)+pg([[b+1.5,j,1.5],[b+1.5,j+d,1.5],[b+1.5,j+d,1.85],[b+1.5,j,1.85]],shade(mt,-.22));
    for(let q=0;q<3;q++)s+=wL(b,j,d,.05,.15+q*.22,1.4,.04,'#9aa0aa');
    s+=wL(b,j,d,.1,.95,1.3,.4,gl)+wR(b,j,1.5,.2,.95,1.1,.4,shade(gl,-.2))+
      pg([[b-.1,j-.1,1.55],[b+1.6,j-.1,1.95],[b+1.6,j+d+.1,1.95],[b-.1,j+d+.1,1.55]],'#8f949c')+
      pg([[b-.1,j+d+.1,1.47],[b+1.6,j+d+.1,1.87],[b+1.6,j+d+.1,1.95],[b-.1,j+d+.1,1.55]],'#7a5a44');
    top=P(i+2,j+.75,3.5);h=2.2;
  }else if(g.kind==='kinder'){const wd='#dcae6e',rf='#4a4f5a';
    s=box(i,j,2.2,1.3,1.2,wd)+gable(i,j,2.2,1.3,1.2,1,rf,wd)+wL(i,j,1.3,.3,.2,1.2,.6,'#6b5a45')+wR(i,j,2.2,.45,.3,.4,.5,win);
    s+=box(i+.9,j+1.3,1.9,1.1,1,wd)+gable(i+.9,j+1.3,1.9,1.1,1,.85,rf,wd)+wL(i+.9,j+1.3,1.1,.3,.25,.35,.45,win)+wL(i+.9,j+1.3,1.1,.9,0,.35,.75,'#6b5a45')+wR(i+.9,j+1.3,1.9,.35,.3,.4,.45,win);
    for(let k=0;k<4;k++)s+=box(i+.05+(k%2)*.35,j+1.6+(k>>1)*.4,.25,.25,.2,'#e63b2e');
    w=2.8;d=2.4;top=P(i+1.4,j+1.2,3.3);h=2.4;
  }else if(g.kind==='hall'){w=3;d=2.2;h=1;const br='#c9573d';
    s=box(i,j,w,d,h,br)+gable(i,j,w,d,h,1.3,'#5a5f68','#e6d9c8')+wR(i,j,w,.5,1.08,1.2,.2,'#3f4650')+
      ln([i+w,j,h],[i+w,j+d/2,h+1.3],'#b5423a',4)+ln([i+w,j+d,h],[i+w,j+d/2,h+1.3],'#b5423a',4)+
      wR(i,j,w,.9,0,.4,.6,'#7a3b34')+pg([[i+w,j+.8,.68],[i+w,j+1.4,.68],[i+w+.25,j+1.4,.6],[i+w+.25,j+.8,.6]],'#3f4650')+wL(i,j,d,.3,0,.3,.6,'#b5423a');
    top=P(i+w/2,j+d/2,h+2.6);h=2.3;
  }else if(g.kind==='taverna'){w=2.9;d=1.6;const wd='#a9785a',rf='#c2a184',dk='#7d573f';
    const planks=(a,b,dd,ww,hh)=>{let o='';for(let v=.2;v<hh;v+=.2)o+=wL(a,b,dd,0,v,ww,.03,dk);return o};
    s=box(i,j,1,d,1,wd)+planks(i,j,d,1,1)+gableJ(i,j,1,d,1,.8,rf,wd)+
      box(i+1,j+.2,.9,1.3,.8,wd)+planks(i+1,j+.2,1.3,.9,.8)+gable(i+1,j+.2,.9,1.3,.8,.3,rf,wd)+wL(i+1,j+.2,1.3,.25,0,.4,.6,'#4a3326')+
      box(i+1.9,j,1,d,1,wd)+planks(i+1.9,j,d,1,1)+gableJ(i+1.9,j,1,d,1,.8,rf,wd)+wR(i+1.9,j,1,.5,.35,.5,.4,'#4a3326');
    const bc=['#ff4d4d','#ffd23f','#4cd964','#3da9fc','#fff'];let wire='M';
    for(let k=0;k<=12;k++){const u=k/12*w,v=.92-Math.sin(k/12*Math.PI*3)**2*.14,[x,y]=P(i+u,j+d+.06,v);wire+=`${k?'L':''}${f(x)} ${f(y)}`;
      s+=`<circle class="blink" cx="${f(x)}" cy="${f(y+3)}" r="5.5" fill="${bc[k%5]}"/>`}
    s+=`<path d="${wire}" stroke="#333" stroke-width="1.2" fill="none"/>`;
    top=P(i+w/2,j+d/2,3);h=1.9;
  }else if(g.kind==='brugs'){w=2.3;d=2.15;h=1.8;
    s=brugs(i,j);top=P(i+1.2,j+1.1,3.5);
  }else if(g.kind==='farm'){w=3.2;d=2.8;h=1.8;
    s=farm(i,j);top=P(i+w/2,j+d/2,2.9);
  }else if(g.kind==='oldschool'){w=2.5;d=1.1;h=.9;const br='#b5452f',rf='#2b2d33',fr='#f6f3ec',gl='#6f8fa3',r=.7;
    // Den gamle skole på Østerbro: lang længe i røde mursten med sort eternittag og hvide vinduer.
    s=box(i,j,w,d,h,br);
    for(let v=.15;v<h;v+=.15)s+=wL(i,j,d,0,v,w,.012,shade(br,-.14))+wR(i,j,w,0,v,d,.012,shade(br,-.34));
    s+=gable(i-.06,j-.07,w+.12,d+.14,h,r*1.127,rf,br);
    for(let k=.14;k<w;k+=.2)s+=ln([i+k,j+d+.07,h],[i+k,j+d/2,h+r*1.127],shade(rf,.16),1);
    const E=i+w+.06;s+=ln([E,j-.07,h],[E,j+d/2,h+r*1.127],fr,2.5)+ln([E,j+d+.07,h],[E,j+d/2,h+r*1.127],fr,2.5)+
      box(i+.55,j+d/2-.09,.2,.18,.22,shade(rf,.1),h+r*.95);
    const vin=(u,v,ww,wh,east)=>{const q=east?wR:wL,a=east?w:d;return q(i,j,a,u,v,ww,wh,fr)+q(i,j,a,u+.035,v+.035,ww-.07,wh-.07,gl)+q(i,j,a,u+.035,v+wh*.58,ww-.07,.03,fr)+q(i,j,a,u+ww/2-.015,v+.035,.03,wh-.07,fr)};
    [.14,.52,1.36,1.74,2.12].forEach(u=>s+=vin(u,.3,.24,.42));
    s+=wL(i,j,d,.9,0,.28,.72,fr)+wL(i,j,d,.94,.3,.2,.36,gl)+wL(i,j,d,.84,0,.4,.04,'#c9c2b4');
    s+=vin(.42,.3,.26,.42,1)+vin(.46,1.02,.18,.28,1);
    top=P(i+w/2,j+d/2,h+2);h=1.7;
  }else if(g.kind==='castle'){w=1.9;d=1.5;h=2.6;const st='#c9c6bd',dk='#8f8b82',rf='#7d6bd6',t=.55,wh=.75;
    // tinder: små klodser langs en mur (ad i eller j)
    const cren=(a,b,len,ax,z)=>{let o='';for(let k=0;k<len-.01;k+=.3)o+=ax?box(a,b+k,.14,.15,.13,st,z):box(a+k,b,.15,.14,.13,st,z);return o};
    const tower=(a,b,th)=>box(a,b,t,t,th,st)+box(a-.06,b-.06,t+.12,t+.12,.12,shade(st,-.12),th)+pyr(a-.08,b-.08,t+.16,t+.16,th+.12,.75,rf)+wL(a,b,t,.2,th-.45,.14,.26,'#4a4f5a');
    s=flat(i-.15,j-.15,i+w+.15,j+d+.15,'#79c257')+tower(i,j,1.35)+
      box(i+t,j+.12,w-2*t,.2,wh,st)+cren(i+t,j+.15,w-2*t,0,wh)+box(i+.12,j+t,.2,d-2*t,wh,st)+
      tower(i+w-t,j,1.35)+tower(i,j+d-t,1.35)+flat(i+.3,j+.3,i+w-.3,j+d-.3,dk)+
      box(i+.6,j+.4,.7,.65,1.55,shade(st,.1))+box(i+.54,j+.34,.82,.77,.12,shade(st,-.12),1.55)+pyr(i+.5,j+.3,.9,.85,1.67,.8,'#d8473b')+wL(i+.6,j+.4,.65,.26,1,.18,.3,'#4a4f5a')+wR(i+.6,j+.4,.7,.24,1,.18,.3,'#3f434c')+
      box(i+w-.32,j+t,.2,d-2*t,wh,st)+cren(i+w-.29,j+t,d-2*t,1,wh)+
      box(i+t,j+d-.32,w-2*t,.2,wh,st)+cren(i+t,j+d-.29,w-2*t,0,wh)+
      wL(i+t,j+d-.32,.2,.2,0,.4,.5,'#6b4a2f')+wL(i+t,j+d-.32,.2,.38,0,.04,.5,'#4a3326')+
      tower(i+w-t,j+d-t,1.35);
    const [fx,fy]=P(i+.95,j+.725,2.47);
    s+=`<line x1="${f(fx)}" y1="${f(fy)}" x2="${f(fx)}" y2="${f(fy-26)}" stroke="#5a3a24" stroke-width="3" stroke-linecap="round"/><polygon points="${f(fx)},${f(fy-26)} ${f(fx+20)},${f(fy-20)} ${f(fx)},${f(fy-13)}" fill="#ffd23f"/>`;
    // Mini-borg: tegnes i en tredjedel størrelse om sit midtpunkt, så den ikke ligner byens rigtige huse.
    // Trykfladen er større end tegningen, så små fingre stadig kan ramme den.
    const [cx,cy]=P(i+w/2,j+d/2),k=1/3;
    s=`<g transform="translate(${f(cx)},${f(cy)}) scale(${k.toFixed(3)}) translate(${f(-cx)},${f(-cy)})">${s}</g>`;
    hit=hitIso(i+w/2-.5,j+d/2-.5,1,1,1.3);top=P(i+w/2,j+d/2,2.55);
  }else if(g.kind==='nygaard'){w=3.2;d=2.8;h=1.1;
    // Bondegården (Nygård, Stjærvej 114): hvidkalket stuehus mod nord, stald mod vest, rød lade mod øst og gårdsplads med brosten.
    const kalk='#f4efe4',tegl='#c8553d',lade='#b5453a',tag='#4a4f5a';
    s=flat(i,j,i+w,j+d,'#cfc6b4')+flat(i+1.05,j+1.05,i+2.15,j+d-.05,'#bdb3a0');
    for(let k=0;k<5;k++){const [x,y]=P(i+1.2+(k%3)*.4,j+1.4+(k>>1)*.45);s+=`<ellipse cx="${f(x)}" cy="${f(y)}" rx="4" ry="2" fill="#a89e8a"/>`}
    s+=box(i,j,w,1,h,kalk)+gable(i,j,w,1,h,.7,tegl,kalk);
    for(let k=0;k<5;k++)s+=wL(i,j,1,.3+k*.6,.35,.25,.35,win);
    s+=wL(i,j,1,1.45,0,.3,.6,'#7a4b2a');
    s+=box(i,j+1,1,d-1,.9,kalk)+gableJ(i,j+1,1,d-1,.9,.65,tegl,kalk)+wR(i,j+1,1,.3,.3,.5,.3,win)+wR(i,j+1,1,1,.3,.5,.3,win);
    s+=box(i+2.2,j+1,1,d-1,1,lade)+gableJ(i+2.2,j+1,1,d-1,1,.7,tag,lade)+pg([[i+2.2,j+1.5,0],[i+2.2,j+2.3,0],[i+2.2,j+2.3,.8],[i+2.2,j+1.5,.8]],'#7a2f28')+
       ln([i+2.2,j+1.5,0],[i+2.2,j+2.3,.8],'#f4efe4',2)+ln([i+2.2,j+2.3,0],[i+2.2,j+1.5,.8],'#f4efe4',2);
    // høballer på gårdspladsen
    [[1.35,2.35],[1.75,2.4]].forEach(([u,v])=>{const [x,y]=P(i+u,j+v,.15);s+=`<ellipse cx="${f(x)}" cy="${f(y)}" rx="8" ry="7" fill="#e8c35a" stroke="#b8923a" stroke-width="1.5"/>`});
    top=P(i+w/2,j+d/2,2.4);
  }else if(g.kind==='scout'){w=3.4;d=1.6;h=.8;
    // Spejderhytten efter Martins foto: lav, grøn træhytte med hvide vinduer og et stort halvtag mod øst over en flisebelagt terrasse.
    const gr='#8fa58c',rf='#5b5f63',fl='#b4b4ae';
    s=flat(i-.1,j+.9,i+w,j+d+.25,fl)+box(i,j,2.2,1.3,h,gr);
    for(let v=.15;v<h;v+=.13)s+=wL(i,j,1.3,0,v,2.2,.018,shade(gr,-.18))+wR(i,j,2.2,0,v,1.3,.018,shade(gr,-.18));
    s+=gable(i,j,2.2,1.3,h,.35,rf,gr)+wL(i,j,1.3,.3,.3,.45,.35,'#fff')+wL(i,j,1.3,.33,.33,.39,.29,'#8fb3c4')+wL(i,j,1.3,1.3,.3,.5,.35,'#fff')+wL(i,j,1.3,1.33,.33,.44,.29,'#8fb3c4');
    s+=ln([i,j+1.3,h],[i+2.2,j+1.3,h],'#fff',2);
    // halvtaget: hviler på hytten og på to stolper
    [[3.2,.15],[3.2,1.5]].forEach(([u,v])=>s+=ln([i+u,j+v,0],[i+u,j+v,h+.05],'#8fa58c',4));
    s+=pg([[i+2.2,j,h+.25],[i+3.3,j,h+.05],[i+3.3,j+d+.05,h+.05],[i+2.2,j+d+.05,h+.25]],shade(rf,.2))+pg([[i+2.2,j+d+.05,h+.25],[i+3.3,j+d+.05,h+.05],[i+3.3,j+d+.05,h-.02],[i+2.2,j+d+.05,h+.18]],'#fff');
    // bænkesæt foran hytten
    s+=box(i+.6,j+1.65,.6,.3,.18,'#6b5a45')+box(i+.55,j+1.55,.7,.05,.1,'#7d6a52')+box(i+.55,j+2,.7,.05,.1,'#7d6a52');
    // diskokuglen (DJ Stjær bor her, Martin 17/12-2026): på en stang foran halvtaget, med farvede lyspletter omkring
    const [kx,ky]=P(i+2.3,j+2,1.5),kr=16;
    [[1.75,1.75,'#ff5fa2'],[2.75,1.7,'#ffd23f'],[2.0,2.3,'#3da9fc'],[2.75,2.2,'#9d8df1'],[1.5,2.15,'#5ad17a']].forEach(([u,v,c],k)=>{
      const [lx,ly]=P(i+u,j+v);s+=`<ellipse class="tw disko-lys" data-k="${k}" cx="${f(lx)}" cy="${f(ly)}" rx="11" ry="5.5" fill="${c}" opacity=".85"/>`});
    s+=ln([i+2.3,j+2,0],[i+2.3,j+2,1.5],'#6b6f75',3)+`<g class="disko" transform="translate(${f(kx)},${f(ky)})">`+
      `<circle r="${kr}" fill="#c9d1da" stroke="#7d8792" stroke-width="1.5"/><path d="M-6 -14 A16 16 0 0 0 -14 6 L-8 8 A10 13 0 0 1 -2 -13Z" fill="#fff" opacity=".7"/>`;
    [-8,0,8].forEach(y=>{const x=Math.sqrt(kr*kr-y*y);s+=`<line x1="${f(-x)}" y1="${y}" x2="${f(x)}" y2="${y}" stroke="#7d8792" stroke-width="1"/>`});
    [6,12].forEach(rx=>s+=`<ellipse rx="${rx}" ry="${kr}" fill="none" stroke="#7d8792" stroke-width="1"/>`);
    s+=`<line y1="${-kr}" y2="${kr}" stroke="#7d8792" stroke-width="1"/>`;
    [[-9,-9,'#fff'],[8,-5,'#ffd23f'],[-3,8,'#ff5fa2'],[10,9,'#3da9fc']].forEach(([x,y,c],k)=>s+=`<path class="tw disko-glimt" data-k="${k}" transform="translate(${x},${y})" d="M0 -7 L1.8 -1.8 L7 0 L1.8 1.8 L0 7 L-1.8 1.8 L-7 0 L-1.8 -1.8Z" fill="${c}"/>`);
    s+='</g>';
    top=P(i+w/2,j+d/2,2);h=1.4;
  }else if(g.kind==='firehut'){w=2.4;d=1.6;h=1.2;
    // Bålhytten nord for skolen: åben træhytte om et bål, og multibanen ved siden af.
    const wd='#9a6b45';
    s=flat(i+1.2,j+.1,i+w,j+d-.1,'#4c8ad6')+flat(i+1.3,j+.2,i+w-.1,j+d-.2,'#5b9be3');
    s+=flat(i+1.78,j+.2,i+1.82,j+d-.2,'#fff')+box(i+1.2,j+.1,1.2,.05,.2,'#d8dde3')+box(i+1.2,j+d-.15,1.2,.05,.2,'#d8dde3');
    s+=box(i+1.3,j+.65,.06,.3,.3,'#fff')+box(i+w-.16,j+.65,.06,.3,.3,'#fff');
    s+=flat(i,j+.2,i+1.1,j+1.4,'#c9b48a');
    [[.1,.3],[1,.3],[.1,1.3],[1,1.3]].forEach(([u,v])=>s+=ln([i+u,j+v,0],[i+u,j+v,.6],wd,4));
    s+=pyr(i-.05,j+.15,1.2,1.3,.6,.7,'#6b4a2f');
    const [bx,by]=P(i+.55,j+.8);s+=`<ellipse cx="${f(bx)}" cy="${f(by)}" rx="10" ry="5" fill="#555"/><path class="tw" d="M${f(bx-6)} ${f(by)} Q${f(bx-4)} ${f(by-14)} ${f(bx)} ${f(by-20)} Q${f(bx+4)} ${f(by-12)} ${f(bx+6)} ${f(by)}Z" fill="#ff8c1a"/><path d="M${f(bx-3)} ${f(by)} Q${f(bx)} ${f(by-10)} ${f(bx+3)} ${f(by)}Z" fill="#ffd23f"/>`;
    top=P(i+w/2,j+d/2,2);
  }else if(g.kind==='hole'){w=3.2;d=2.2;h=.4;
    // Hullet (Martin 16/12-2026): en sort sø nord for skolen, der sluger alt. Græskant, mørke ringe og et par ting på vej ned.
    const el=(m,c)=>[[i+m+c,j+m],[i+w-m-c,j+m],[i+w-m,j+m+c],[i+w-m,j+d-m-c],[i+w-m-c,j+d-m],[i+m+c,j+d-m],[i+m,j+d-m-c],[i+m,j+m+c]].map(p=>[...p,0]);
    s=pg(el(-.12,.55),'#5d9e46')+pg(el(0,.5),'#3a3550')+pg(el(.22,.42),'#221f30')+pg(el(.45,.32),'#0f0d16');
    // en lille kasse og en kugle, der vipper ned i hullet
    const [kx,ky]=P(i+1.1,j+.8);
    s+=`<g transform="rotate(-24 ${f(kx)} ${f(ky)})"><rect x="${f(kx-8)}" y="${f(ky-14)}" width="16" height="14" rx="2" fill="#ff8fab"/><rect x="${f(kx-8)}" y="${f(ky-14)}" width="16" height="4" rx="2" fill="#ffb6c8"/></g>`;
    const [bx,by]=P(i+2.1,j+1.3);s+=`<circle cx="${f(bx)}" cy="${f(by-6)}" r="7" fill="#ffd23f"/><circle cx="${f(bx-2)}" cy="${f(by-8)}" r="2.5" fill="#fff3b0"/>`;
    top=P(i+w/2,j+d/2,1.4);
  }else if(g.kind==='meadowlake'){w=4.4;d=1.8;h=.6;
    // Engsøen (Målundegård Engsø) med siv og et fugleskjul på pæle.
    const el=(m,c)=>[[i+m+c,j+m],[i+w-m-c,j+m],[i+w-m,j+m+c],[i+w-m,j+d-m-c],[i+w-m-c,j+d-m],[i+m+c,j+d-m],[i+m,j+d-m-c],[i+m,j+m+c]].map(p=>[...p,0]);
    s=pg(el(-.15,.4),'#a7d38a')+pg(el(0,.35),'#4fbfe9')+pg(el(.35,.3),'#74d0f1');
    for(let k=0;k<9;k++){const [x,y]=P(i+.25+k*.5,j+(k%2?.15:d-.15));s+=`<line x1="${f(x)}" y1="${f(y)}" x2="${f(x+2)}" y2="${f(y-16)}" stroke="#5a8a3a" stroke-width="3"/><ellipse cx="${f(x+2)}" cy="${f(y-16)}" rx="2.5" ry="5" fill="#7a5230"/>`}
    [[.3,.3],[.9,.3],[.3,.8],[.9,.8]].forEach(([u,v])=>s+=ln([i+3.2+u,j+v,0],[i+3.2+u,j+v,.4],'#6b4a2f',3));
    s+=box(i+3.4,j+.2,.9,.8,.55,'#8a6240',.4)+gable(i+3.4,j+.2,.9,.8,.95,.3,'#4a4f5a','#8a6240')+wL(i+3.4,j+.2,.8,.2,.65,.5,.12,'#2b2d33');
    [[1.3,.7],[2.1,1.1]].forEach(([u,v])=>{const [x,y]=P(i+u,j+v);s+=`<ellipse cx="${f(x)}" cy="${f(y-4)}" rx="9" ry="5" fill="#fff"/><circle cx="${f(x+8)}" cy="${f(y-10)}" r="4" fill="#fff"/><polygon points="${f(x+11)},${f(y-11)} ${f(x+16)},${f(y-10)} ${f(x+11)},${f(y-8)}" fill="#ffb703"/>`});
    // Ormen bor her (Martin 18/12-2026): en regnbueorm, der bugter sig i vandkanten, med et par stykker slik foran sig.
    const ormF=['#b47cff','#4dabf7','#6bdc6b','#ffd93d','#ff9f43','#ff5d5d'];
    for(let k=0;k<13;k++){const [x,y]=P(i+.55+k*.13,j+1.25+Math.sin(k*.75)*.16);
      s+=`<circle class="orm-led" cx="${f(x)}" cy="${f(y-5)}" r="${f(5.5+k*.28)}" fill="${ormF[Math.min(5,k>>1)]}" stroke="rgba(0,0,0,.25)" stroke-width="1"/>`}
    {const [x,y]=P(i+.55+13*.13,j+1.25+Math.sin(13*.75)*.16);
      s+=`<g class="orm-hoved"><circle cx="${f(x)}" cy="${f(y-6)}" r="10.5" fill="#ff5d5d" stroke="rgba(0,0,0,.25)" stroke-width="1"/>`+
        `<circle cx="${f(x+1)}" cy="${f(y-10)}" r="3.6" fill="#fff"/><circle cx="${f(x+7)}" cy="${f(y-7)}" r="3.6" fill="#fff"/>`+
        `<circle cx="${f(x+2)}" cy="${f(y-9.5)}" r="1.8" fill="#1b1b2f"/><circle cx="${f(x+8)}" cy="${f(y-6.5)}" r="1.8" fill="#1b1b2f"/></g>`}
    [[2.75,1.5,'#ff5d8f'],[3.05,1.3,'#ffd43b'],[3.3,1.55,'#69db7c']].forEach(([u,v,c])=>{const [x,y]=P(i+u,j+v);s+=`<circle class="orm-slik" cx="${f(x)}" cy="${f(y-3)}" r="4" fill="${c}" stroke="#fff" stroke-width="1.5"/>`});
    top=P(i+w/2,j+d/2,1.6);
  }else if(g.kind==='pit'){w=2.6;d=2.4;h=1;
    s=flat(i,j,i+w,j+d,'#dcc9a0')+flat(i+.3,j+.3,i+w-.3,j+d-.3,'#c6ae80')+flat(i+.65,j+.65,i+w-.65,j+d-.65,'#b0986a')+
      pyr(i+.25,j+.15,.9,.9,0,.6,'#cdbb98')+pyr(i+1.55,j+.3,.8,.8,0,.5,'#b9a37c')+
      box(i+1,j+1.45,.75,.45,.28,'#ffb703')+box(i+1,j+1.45,.4,.45,.3,'#ffd23f',.28)+
      ln([i+1.75,j+1.68,.45],[i+2.15,j+1.68,.95],'#333',4)+ln([i+2.15,j+1.68,.95],[i+2.35,j+1.68,.3],'#333',4);
    top=P(i+w/2,j+d/2,2);
  }else if(g.kind==='lake'){w=4.4;d=1.6;h=.4;
    const el=(m,c)=>[[i+m+c,j+m],[i+w-m-c,j+m],[i+w-m,j+m+c],[i+w-m,j+d-m-c],[i+w-m-c,j+d-m],[i+m+c,j+d-m],[i+m,j+d-m-c],[i+m,j+m+c]].map(p=>[...p,0]);
    s=pg(el(-.1,.3),'#e9dfb0')+pg(el(0,.25),'#4fbfe9')+pg(el(.3,.2),'#74d0f1');
    const [dx,dy]=P(i+2.3,j+.8);
    s+=`<ellipse cx="${f(dx)}" cy="${f(dy-5)}" rx="12" ry="7" fill="#fff"/><circle cx="${f(dx+10)}" cy="${f(dy-14)}" r="6" fill="#fff"/><polygon points="${f(dx+15)},${f(dy-15)} ${f(dx+23)},${f(dy-13)} ${f(dx+15)},${f(dy-11)}" fill="#f4a23a"/><circle cx="${f(dx+11)}" cy="${f(dy-15)}" r="1.4" fill="#222"/>`;
    [[.9,.6],[1.4,1.1]].forEach(([u,v])=>{const [x,y]=P(i+u,j+v);s+=`<ellipse cx="${f(x)}" cy="${f(y)}" rx="8" ry="4" fill="#3fa34d"/><circle cx="${f(x+2)}" cy="${f(y-2)}" r="3" fill="#ff8fab"/>`});
    top=P(i+w/2,j+d/2,1.6);
  }else{w=2.4;d=1.8;h=1.4; // legeplads
    s=flat(i,j,i+w,j+d,'#f6d98a')+box(i+.15,j+1.05,.8,.6,.14,'#e8b04a')+flat(i+.25,j+1.13,i+.85,j+1.57,'#fbe9b5',.14);
    const A=[i+.3,j+.3],B=[i+1.3,j+.3];
    s+=ln([...A,0],[...A,1.3],'#e63b2e',5)+ln([...B,0],[...B,1.3],'#e63b2e',5)+ln([...A,1.3],[...B,1.3],'#e63b2e',5);
    [.6,1].forEach(u=>{s+=ln([i+u-.08,j+.3,1.3],[i+u-.08,j+.3,.4],'#555',1.5)+ln([i+u+.08,j+.3,1.3],[i+u+.08,j+.3,.4],'#555',1.5)+ln([i+u-.1,j+.3,.4],[i+u+.1,j+.3,.4],'#3da9fc',5)});
    s+=box(i+1.7,j+.15,.5,.5,1.1,'#3da9fc')+pyr(i+1.65,j+.1,.6,.6,1.5,.4,'#e63b2e')+
       pg([[i+1.75,j+.65,1.1],[i+2.15,j+.65,1.1],[i+2.15,j+1.65,0],[i+1.75,j+1.65,0]],'#ffd23f');
    top=P(i+w/2,j+d/2,2.6);
  }
  return {i,j,depth:i+j+(w+d)/2, svg:wrap(g,n,s,hit||hitIso(i,j,w,d,h),top), top, g};
}

function scene(){
  const water='#7fd3ee', grass='#8ed15a', road='#f3e6c4';
  let bg=`<rect x="-3000" y="-3000" width="7000" height="7000" fill="${water}"/>`;
  for(let k=0;k<46;k++){const x=R()*2600-1200,y=R()*1600-500;bg+=`<path d="M${f(x)} ${f(y)} q10 -8 20 0 q10 8 20 0" stroke="#fff" stroke-opacity=".5" stroke-width="3" fill="none"/>`}
  const cloud=(x,y,s)=>`<g transform="translate(${x},${y}) scale(${s})" fill="#fff"><circle r="30"/><circle cx="34" cy="8" r="24"/><circle cx="-32" cy="10" r="22"/><rect x="-54" y="8" width="112" height="24" rx="12"/></g>`;
  bg+=`<g class="drift">${cloud(-260,-120,1)}${cloud(420,-150,.8)}</g>`;
  let isl=pg([[NI,JA,0],[NI,NJ,0],[NI,NJ,-.6],[NI,JA,-.6]],'#9b6b43')+pg([[IA,NJ,0],[NI,NJ,0],[NI,NJ,-.6],[IA,NJ,-.6]],'#b8824f')+flat(IA,JA,NI,NJ,grass);
  for(let a=IA;a<NI;a++)for(let b=JA;b<NJ;b++)if((a+b+20)%2)isl+=flat(a,b,a+1,b+1,shade(grass,-.05));
  // skovbunden i nordvest og bækken
  isl+=flat(IA,JA,-1.5,-3.6,'#6fb64f')+flat(IA,-3.6,-5.2,1.6,'#6fb64f');
  isl+=`<polyline points="${BAEK.map(p=>P(...p).map(f).join(',')).join(' ')}" fill="none" stroke="#4fbfe9" stroke-width="9" stroke-linecap="round" stroke-linejoin="round"/>`;
  // marker uden for byen
  const pi=[4.2,7.3,6.5,9.5],ln2='#d9f2c9';isl+=flat(...pi,'#79c95a')+flat(pi[0],8.36,pi[2],8.44,ln2)+flat(pi[0],pi[1],pi[2],pi[1]+.07,ln2)+flat(pi[0],pi[3]-.07,pi[2],pi[3],ln2)+flat(pi[0],pi[1],pi[0]+.07,pi[3],ln2)+flat(pi[2]-.07,pi[1],pi[2],pi[3],ln2);
  LANES.forEach(r=>isl+=flat(...r,shade(road,-.06)));isl+=pg(LANE_SKRAA,shade(road,-.06));
  ROADS.forEach(r=>isl+=flat(...r,road));
  for(let k=IA+.3;k<NI;k+=1.5)isl+=flat(k,12.15,k+.7,12.25,'#fff');
  for(let k=JA+.3;k<11.2;k+=1.5)isl+=flat(10.65,k,10.75,k+.7,'#fff');
  const obj=PLACES.map(building);
  const hc=['#6ec1e4','#ff8fab','#9d8df1','#ffd23f'];
  const houses=[[12,-.4],[14.4,.4],[12.2,2.2],[15,2.6],[12.4,6.4],[14.8,6.6],[5.8,1],[7.9,1.4],[7.8,-1.7],[13.4,-1.8],
    [.8,13.4],[4.4,13.6],[5.2,15],[8.2,13.6],[8.6,15],[1.6,15],
    [8.6,-4.6],[8.4,-7.4],[12.2,-6.2],[16.4,-2.6],[11.8,-3.4],[16.8,-5.6],[-6,13.4],[-3.4,13.6],[-5,15],[-1.6,15.2]].map(([i,j],k)=>[i,j,hc[k%4]]);
  houses.forEach(([i,j,c])=>obj.push({i,j,depth:i+j+1.1,svg:box(i,j,1.2,1,.9,c)+gable(i,j,1.2,1,.9,.6,'#7a4b2a',c)+wL(i,j,1,.35,.3,.4,.35,'#bfe9f7')}));
  [[.3,-.2],[.3,-1.5],[9.2,-.4],[16.3,-.5],[16.2,4],[13.6,4.2],[16.3,6.6],[1.2,10.6],[-2,2],[-3.6,.4],[-1.2,-.8],[-6,9.6],[-3,10.4],[-7.2,11],
    [-1.6,5],[-4.6,4.8],[3.4,-6.4],[6,-8.4],[1,-9],[8.8,-9.6],[17,-9.4],[16.8,-4.6],[6,13.4],[2.4,13.6],[9.4,14.4],[6.4,15.6],[16,15.8],[15.7,12.95],[11.8,8.6],[7.4,2.8],[17.3,2],[17.6,15.7],[16.6,-1.6]]
    .forEach(([i,j])=>obj.push({i,j,depth:i+j+.2,svg:tree(i,j)}));
  // skoven i nordvest: mange træer, ikke oven i bækken
  let fr=11;const FR=()=>(fr=fr*16807%2147483647)/2147483647;
  const iSkov=(i,j)=>(j<-3.8&&i<-1.8)||(i<-5.4&&j<1.4);
  for(let n=0;n<260;n++){const i=IA+.3+FR()*(6.4),j=JA+.3+FR()*12;if(!iSkov(i,j))continue;
    const bi=BAEK.reduce((b,p,k)=>k&&j>=BAEK[k-1][1]&&j<=p[1]?BAEK[k-1][0]+(p[0]-BAEK[k-1][0])*(j-BAEK[k-1][1])/(p[1]-BAEK[k-1][1]):b,null);
    if(bi!==null&&Math.abs(i-bi)<.45)continue;
    obj.push({i,j,depth:i+j+.2,svg:FR()<.6?fir(i,j,.8+FR()*.4):tree(i,j)});}
  obj.sort((a,b)=>a.depth-b.depth);
  const marks=obj.filter(o=>o.g&&GAMES[o.g.id]).map(o=>`<g transform="translate(${f(o.top[0])},${f(o.top[1]+30)})"><g class="mark"><circle r="20" fill="#ffd23f" stroke="#fff" stroke-width="5"/><polygon points="-6,-10 11,0 -6,10" fill="#fff"/></g></g>`).join('');
  // lag: vejene deler kortet, så køretøjer kan ligge korrekt bag/foran bygninger
  const L=o=>o.j>=12.2?2:o.i>=10.7?1:0, lay=k=>obj.filter(o=>L(o)===k).map(o=>o.svg).join('');
  return bg+isl+lay(0)+'<g id="vNS"></g>'+lay(1)+'<g id="vEW"></g>'+lay(2)+marks;
}

/* ---------- Visning, panorering, tryk ---------- */
const cbox=[-932,-500,1864,1320];let vb=[0,0,1,1];
function fit(){const a=innerWidth/innerHeight,[bx,by,bw,bh]=cbox;
  let vw=Math.max(bh*a,bw*(a>=1.2?1:.45)),vh=vw/a;vb=[bx+(bw-vw)/2,by+(bh-vh)/2,vw,vh];setVB()}
function setVB(){const [bx,by,bw,bh]=cbox;
  vb[0]=vb[2]>=bw?bx+(bw-vb[2])/2:Math.min(Math.max(vb[0],bx),bx+bw-vb[2]);
  vb[1]=vb[3]>=bh?by+(bh-vb[3])/2:Math.min(Math.max(vb[1],by),by+bh-vb[3]);
  svg.setAttribute('viewBox',vb.map(f).join(' '))}
svg.innerHTML=scene();fit();addEventListener('resize',fit);
svg.querySelectorAll('.bld').forEach(b=>{
  const n=+b.dataset.n,p=PLACES.find(x=>x.id===b.dataset.id),game=GAMES[p.id];
  b.querySelector('.pop').style.setProperty('--d',(.25+n*.14)+'s');
  b.querySelector('.wob').style.setProperty('--w',(-n*.7)+'s');
  b.setAttribute('aria-label',game?game.name:p.name);
  if(game)b.setAttribute('role','link');
});
svg.querySelectorAll('.blink').forEach((c,k)=>{c.style.animationDelay=(-(k*.37%1.2))+'s'});

/* ---------- Biler og traktorer ---------- */
const P0=P(0,0);
function veh(type,axis,dir,col){
  const parts=[],add=(a,b,la,lb,h,c,z)=>{if(dir<0)a=-a-la;parts.push({a,b,la,lb,h,c,z})};
  if(type==='car'){add(-.36,-.17,.72,.34,.15,col,.05);add(-.2,-.14,.36,.28,.13,'#dff3fb',.2);add(-.2,-.14,.36,.28,.03,shade(col,-.15),.33)}
  else{add(-.34,-.16,.3,.32,.3,col,.14);add(-.34,-.16,.3,.32,.04,shade(col,-.35),.44);add(-.04,-.12,.4,.24,.16,col,.12)}
  parts.sort((p,q)=>p.a-q.a||p.z-q.z);
  const wh=(a,r)=>{if(dir<0)a=-a;const [x,y]=axis==='i'?P(a,.18,r/T):P(.18,a,r/T);return `<circle cx="${f(x-P0[0])}" cy="${f(y-P0[1])}" r="${r}" fill="#222"/><circle cx="${f(x-P0[0])}" cy="${f(y-P0[1])}" r="${f(r*.4)}" fill="#bbb"/>`};
  const body=parts.map(p=>axis==='i'?box(p.a,p.b,p.la,p.lb,p.h,p.c,p.z):box(p.b,p.a,p.lb,p.la,p.h,p.c,p.z)).join('');
  return `<ellipse rx="17" ry="8.5" fill="#000" opacity=".14"/><g transform="translate(${f(-P0[0])},${f(-P0[1])})">${body}</g>`+(type==='car'?wh(-.2,4.5)+wh(.2,4.5):wh(-.2,9)+wh(.26,5.5));
}
const VEH=[{t:'car',r:'ew',c:'#e63b2e',v:1.7,p:0},{t:'car',r:'ew',c:'#3d7fd9',v:1.4,p:.55},{t:'tractor',r:'ew',c:'#2e9e4f',v:.7,p:.3},
           {t:'car',r:'ns',c:'#ffb703',v:1.5,p:.2},{t:'tractor',r:'ns',c:'#d8473b',v:.6,p:.7}];
const NSG='http://www.w3.org/2000/svg';
VEH.forEach(o=>{const ew=o.r==='ew';o.a0=ew?IA+.5:JA+.5;o.len=(ew?NI-.5:11.1)-o.a0;
  o.el=[1,-1].map(d=>{const g=document.createElementNS(NSG,'g');g.innerHTML=veh(o.t,ew?'i':'j',d,o.c);svg.querySelector(ew?'#vEW':'#vNS').appendChild(g);return g})});
function drive(ms){const t=ms/1000;
  VEH.forEach(o=>{const s=(o.p*2*o.len+o.v*t)%(2*o.len),fw=s<o.len,a=fw?o.a0+s:o.a0+2*o.len-s;
    // højrekørsel: mod øst i sydlig bane, mod syd i vestlig bane
    const [x,y]=o.r==='ew'?P(a,fw?12.45:11.95):P(fw?10.45:10.95,a);
    o.el[0].style.display=fw?'':'none';o.el[1].style.display=fw?'none':'';
    (fw?o.el[0]:o.el[1]).setAttribute('transform',`translate(${f(x)},${f(y)}) scale(1.3)`)});
  if(!matchMedia('(prefers-reduced-motion:reduce)').matches)requestAnimationFrame(drive)}
drive(0);
let down=null;
svg.addEventListener('pointerdown',e=>{down={x:e.clientX,y:e.clientY,vx:vb[0],vy:vb[1],moved:false};svg.setPointerCapture(e.pointerId)});
svg.addEventListener('pointermove',e=>{if(!down)return;const dx=e.clientX-down.x,dy=e.clientY-down.y;
  if(!down.moved&&Math.hypot(dx,dy)<10)return;down.moved=true;const k=vb[2]/svg.clientWidth;vb[0]=down.vx-dx*k;vb[1]=down.vy-dy*k;setVB()});
svg.addEventListener('pointerup',e=>{const d=down;down=null;if(!d||d.moved)return;
  const el=document.elementFromPoint(e.clientX,e.clientY);const b=el&&el.closest('.bld');if(b)tap(b)});
svg.addEventListener('keydown',e=>{const b=e.target.closest('.bld');if(b&&(e.key==='Enter'||e.key===' ')){e.preventDefault();tap(b)}});
function tap(b){
  const g=PLACES.find(x=>x.id===b.dataset.id);b.classList.remove('tap');void b.getBBox();b.classList.add('tap');
  setTimeout(()=>b.classList.remove('tap'),800);
  const t=document.createElementNS('http://www.w3.org/2000/svg','g');
  t.innerHTML=bubble(g,+b.dataset.tx,+b.dataset.ty);svg.appendChild(t);setTimeout(()=>t.remove(),1400);
  const game=GAMES[g.id];if(game)setTimeout(()=>location.assign(game.url),450);
}
})();

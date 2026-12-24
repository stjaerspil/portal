/* Byens steder, flyttet hertil fra det gamle kort.js (tegnet efter de rigtige bygninger i Stjær). Bruger tegnemotoren i motor.js. */
'use strict';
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

function building(g){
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
    top=P(i+w/2,j+d/2,2.55);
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
  return {i,j,w,d,h,depth:i+j+(w+d)/2,svg:s,top};
}

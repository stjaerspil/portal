/* Alt det, der står på kortet: stederne, husene, træerne, bjergene og de små figurer, der bevæger sig.
   alleTing() giver listen, som ark.js måler, pakker på billedark og skriver til kortets data. */
'use strict';
const V=StjaerVerden;
const P0=P(0,0);
// en figur tegnet omkring flise (0,0); sættes på kortet ved at flytte den til P(i,j)
const omNul=s=>`<g transform="translate(${f(-P0[0])},${f(-P0[1])})">${s}</g>`;
const HUSFARVER=['#6ec1e4','#ff8fab','#9d8df1','#ffd23f'];
const hus=c=>box(0,0,1.2,1,.9,c)+gable(0,0,1.2,1,.9,.6,'#7a4b2a',c)+wL(0,0,1,.35,.3,.4,.35,'#bfe9f7');

/* Biler, traktor og bus (fra det gamle kort): akse 'i' = øst-vest, 'j' = nord-syd; retning 1 eller -1 */
function koeretoej(type,axis,dir,col){
  const parts=[],add=(a,b,la,lb,h,c,z)=>{if(dir<0)a=-a-la;parts.push({a,b,la,lb,h,c,z})};
  if(type==='bil'){add(-.36,-.17,.72,.34,.15,col,.05);add(-.2,-.14,.36,.28,.13,'#dff3fb',.2);add(-.2,-.14,.36,.28,.03,shade(col,-.15),.33)}
  else if(type==='bus'){add(-.6,-.19,1.2,.38,.42,col,.06);add(-.55,-.2,1.1,.4,.14,'#dff3fb',.26);add(-.6,-.19,1.2,.38,.04,shade(col,-.2),.48)}
  else{add(-.34,-.16,.3,.32,.3,col,.14);add(-.34,-.16,.3,.32,.04,shade(col,-.35),.44);add(-.04,-.12,.4,.24,.16,col,.12)}
  parts.sort((p,q)=>p.a-q.a||p.z-q.z);
  const wh=(a,r)=>{if(dir<0)a=-a;const [x,y]=axis==='i'?P(a,.18,r/T):P(.18,a,r/T);return `<circle cx="${f(x-P0[0])}" cy="${f(y-P0[1])}" r="${r}" fill="#222"/><circle cx="${f(x-P0[0])}" cy="${f(y-P0[1])}" r="${f(r*.4)}" fill="#bbb"/>`};
  const body=parts.map(p=>axis==='i'?box(p.a,p.b,p.la,p.lb,p.h,p.c,p.z):box(p.b,p.a,p.lb,p.la,p.h,p.c,p.z)).join('');
  return `<g transform="scale(1.3)"><ellipse rx="17" ry="8.5" fill="#000" opacity=".14"/>${omNul(body)}`+(type==='bil'?wh(-.2,4.5)+wh(.2,4.5):type==='bus'?wh(-.35,5)+wh(.35,5):wh(-.2,9)+wh(.26,5.5))+'</g>';
}
const KOERETOEJER=[['bil','#e63b2e'],['bil','#3d7fd9'],['traktor','#2e9e4f'],['bus','#ffb703'],['bil','#ff8fab'],['bil','#ffb703'],['traktor','#d8473b'],['bil','#9d8df1']];

function damptog(){let s='';const vc=['#e63b2e','#ffd23f','#3da9fc'];
  vc.forEach((c,k)=>{const a=-3.3+k*1.05;s+=box(a,-.22,.9,.44,.36,c,.12)+box(a,-.22,.9,.44,.05,shade(c,-.3),.48)+wL(a,-.22,.44,.15,.22,.6,.18,'#dff3fb')});
  s+=box(-.1,-.22,1.15,.44,.4,'#2e9e4f',.12)+box(-.1,-.24,.45,.48,.45,'#256f3b',.52)+box(.72,-.1,.2,.2,.35,'#222222',.52)+box(1.05,-.18,.12,.36,.2,'#e63b2e',.12);
  const [rx,ry]=P(.82,0,.95);
  return `<g transform="scale(1.25)">${omNul(s+puff(rx,ry,.9))}</g>`}

const sky=()=>`<g fill="#fff" opacity=".93"><circle r="30"/><circle cx="34" cy="8" r="24"/><circle cx="-32" cy="10" r="22"/><rect x="-54" y="8" width="112" height="24" rx="12"/></g>`;
const flyver=c=>`<g transform="scale(1.3)"><path d="M-34 0 L-6 -24 L2 -22 L-10 0Z M-34 0 L-2 14 L6 10 L-10 0Z" fill="${c}"/><path d="M-32 -4 Q0 -14 32 4 Q0 12 -32 -4Z" fill="#fff" stroke="#3a3f55" stroke-width="2"/><path d="M-30 -5 l-8 -14 l10 2 l6 10z" fill="${c}"/></g>`;
const FIGURER={
  trae:()=>omNul(tree(0,0)),
  gran:()=>omNul(fir(0,0,1)),
  sten:()=>`<ellipse rx="13" ry="7" fill="#8f8a80"/><ellipse cx="-3" cy="-3" rx="7" ry="4" fill="#b5b0a6"/>`,
  halm:()=>`<ellipse cy="-9" rx="15" ry="12" fill="#e9c85a" stroke="#c9a23a" stroke-width="3"/><ellipse cy="-9" rx="6" ry="5" fill="none" stroke="#c9a23a" stroke-width="2"/>`,
  sky,
  skygge:()=>`<ellipse rx="80" ry="22" fill="#000" opacity=".07"/>`,
  ballon:()=>`<path d="M-34 0 a34 38 0 1 1 68 0 q0 24 -22 46 h-24 q-22 -22 -22 -46z" fill="#ff5fa2"/><path d="M-12 -36 q-10 36 0 82 h24 q10 -46 0 -82z" fill="#ffd23f"/><rect x="-10" y="56" width="20" height="14" rx="3" fill="#a9785a"/><path d="M-12 46 L-9 56 M12 46 L9 56" stroke="#5a3a24" stroke-width="2"/>`,
  sejlbaad:()=>`<path d="M-20 0 H20 L13 11 H-13Z" fill="#fff" stroke="#3a3f55" stroke-width="2"/><path d="M0 -2 V-40 L20 -6Z" fill="#ff8c1a"/><path d="M-3 -4 V-32 L-16 -6Z" fill="#fff"/>`,
  fly:()=>flyver('#ffd23f'),
  tog:damptog,
  spil:()=>`<circle r="20" fill="#ffd23f" stroke="#fff" stroke-width="5"/><polygon points="-6,-10 11,0 -6,10" fill="#fff"/>`,
};
HUSFARVER.forEach((c,k)=>FIGURER['hus'+k]=()=>omNul(hus(c)));
KOERETOEJER.forEach(([t,c],k)=>['i','j'].forEach(a=>[1,-1].forEach(d=>FIGURER[`vogn${k}${a}${d>0?'f':'b'}`]=()=>koeretoej(t,a,d,c))));
['#e63b2e','#ffd23f','#3da9fc','#7bd389'].forEach((c,k)=>FIGURER['racer'+k]=()=>`<rect x="-13" y="-8" width="26" height="14" rx="5" fill="${c}" stroke="#222" stroke-width="2.5"/><rect x="-3" y="-5" width="8" height="8" rx="2" fill="#dff3fb"/>`);
['#ffd23f','#3da9fc','#7bd389'].forEach((c,k)=>FIGURER['rutsj'+k]=()=>`<rect x="-11" y="-13" width="22" height="13" rx="4" fill="${c}" stroke="#333" stroke-width="2"/>`);
Object.keys(ICON).forEach(k=>FIGURER['ikon-'+k]=()=>ICON[k]);

const HUSE=[[12,-.4],[14.4,.4],[12.2,2.2],[15,2.6],[12.4,6.4],[14.8,6.6],[5.8,1],[7.9,1.4],[7.8,-1.7],[13.4,-1.8],
  [.8,13.4],[4.4,13.6],[5.2,15],[8.2,13.6],[8.6,15],[1.6,15],
  [8.6,-4.6],[8.4,-7.4],[16.4,-2.6],[11.8,-3.4],[16.8,-5.6],[-6,13.4],[-3.4,13.6],[-5,15],[-1.6,15.2],
  [12.6,17],[15,17.2],[17.4,17],[22.6,11.2],[23,12.9],[-4,17.2],[12.4,21.2],[14.8,21.4]];
const TRAEER=[[.3,-.2],[.3,-1.5],[9.2,-.4],[16.3,-.5],[16.2,4],[13.6,4.2],[16.3,6.6],[1.2,10.6],[-2,2],[-3.6,.4],[-1.2,-.8],[-6,9.6],[-3,10.4],[-7.2,11],
  [-1.6,5],[-4.6,4.8],[3.4,-6.4],[6,-8.4],[1,-9],[8.8,-9.6],[17,-9.4],[16.8,-4.6],[6,13.4],[2.4,13.6],[9.4,14.4],[6.4,15.6],[16,15.8],[15.7,12.95],[11.8,8.6],[7.4,2.8],[17.3,2],[17.6,15.7],[16.6,-1.6],
  [-10,3.4],[-17,11.8],[-22,10.6],[-10,11],[-20,18.4],[-13,19.6],[-9.4,22.4],[-2,25],[3.4,24.6],[9,24],[-3,22.6],[10.6,17.4],[24.6,6],[26,13.6],[28.4,10.6],[22,3.4],[30,5.6],[25.4,17.6],
  [5,-12],[21,-15.6],[23.6,-10.4],[30,-2],[24,3.2],[19,2.6],[3.4,-13.4],[6,-23.6],[-9,-7.6],[-19,-1],[-16.5,2.6],[-9.4,-16.4],[-3,-10.6],[2.6,-16.4]];
const BJERGE=[[-20,-9,5.5,4.2],[-21.5,-3.6,4,3],[-13.4,-17.6,6,5],[-8.6,-21,5,4],[-3.2,-23.6,4,3.2],[-19.5,-15,5,3.8],[-8.6,-17.4,3.4,2.4,'#a39d92',false],[2,-24,3.6,2.6]];
const HALM=[[-19,4.6],[-16.4,6.2],[-14.6,4],[-20.6,14.6],[-18.4,15.4]];

function alleTing(){
  const ting=[],steder=[];
  const fig=(navn,i,j,s=1,dybde=i+j+.2)=>ting.push({fig:navn,i,j,s,dybde});
  V.STEDER.forEach(st=>{const [i,j]=st.iso;let o;
    if(EGNE_TEGNER[st.slags]){const r=EGNE_TEGNER[st.slags](i,j);o={i,j,dybde:r.dybde??i+j+(r.w+r.d)/2,svg:r.s,top:r.top,vug:r.vug}}
    else{const g=st.slags==='pizza'?{kind:'bakery',iso:st.iso,wall:'#fff3d6',roof:'#2e9e4f'}:{kind:st.slags,iso:st.iso};
      const r=building(g);o={i,j,dybde:r.depth,svg:r.svg,top:r.top}}
    o.sted=st.id;ting.push(o);steder.push({id:st.id,top:o.top})});
  PYNT.forEach(([slags,i,j,...mere])=>ting.push({i,j,dybde:i+j+.6,svg:PYNT_TEGNER[slags](i,j,...mere)}));
  HUSE.forEach(([i,j],k)=>fig('hus'+k%4,i,j,1,i+j+1.1));
  TRAEER.forEach(([i,j])=>{if(V.paaLand(i,j))fig('trae',i,j)});
  // skoven i nordvest: mange træer, ikke oven i bækken
  let fr=11;const FR=()=>(fr=fr*16807%2147483647)/2147483647,B=V.BAEK;
  const iSkov=(i,j)=>(j<-3.8&&i<-1.8)||(i<-5.4&&j<1.4);
  for(let n=0;n<260;n++){const i=-8+.3+FR()*6.4,j=-10+.3+FR()*12;if(!iSkov(i,j))continue;
    const bi=B.reduce((b,p,k)=>k&&j>=B[k-1][1]&&j<=p[1]?B[k-1][0]+(p[0]-B[k-1][0])*(j-B[k-1][1])/(p[1]-B[k-1][1]):b,null);
    if(bi!==null&&Math.abs(i-bi)<.45)continue;
    if(FR()<.6)fig('gran',i,j,.8+Math.round(FR()*4)/10);else fig('trae',i,j)}
  BJERGE.forEach(([i,j,w,h,c,sne])=>ting.push({i,j,dybde:i+j+w,svg:bjerg(i,j,w,h,c,sne!==false)}));
  for(let n=0;n<70;n++){const i=-23+FR()*28,j=-26+FR()*27;if(V.egn(i,j)!=='bjerg'||!V.paaLand(i,j)||!V.paaLand(i+1,j+1))continue;
    if(n%3)fig('gran',i,j,.7+Math.round(FR()*4)/10);else fig('sten',i,j)}
  HALM.forEach(([i,j])=>fig('halm',i,j));
  ting.forEach(t=>t.lag=V.lag(t.i,t.j));
  ting.sort((a,b)=>a.lag-b.lag||a.dybde-b.dybde);
  const figurer={};Object.keys(FIGURER).forEach(k=>figurer[k]=FIGURER[k]());
  return {ting,figurer};
}

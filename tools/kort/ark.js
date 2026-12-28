/* Måler tingene, trækker det levende ud (det, der drejer, blinker, vajer og ryger), og pakker alle billeder på ark.
   Kører i browseren, startet af tegn.mjs. */
'use strict';
const NS='http://www.w3.org/2000/svg';
const ARK=1024, LUFT=2, KANT_LUFT=6;      // arkets side i kortets enheder; luft mellem billeder og om hver ting (streger rager ud over getBBox)
const lige=(v,op)=>op?Math.ceil(v/2)*2:Math.floor(v/2)*2;   // lige tal, så billederne også ligger på hele pixels i halv størrelse
function bygArk(){
  const {ting,figurer}=alleTing();
  const maal=document.createElementNS(NS,'svg');maal.setAttribute('width',10);maal.setAttribute('height',10);document.body.appendChild(maal);
  const billeder=[];   // {markup,x,y,w,h}
  const billede=(markup,x0,y0,x1,y1)=>{const x=lige(x0),y=lige(y0);billeder.push({markup,x,y,w:lige(x1,1)-x,h:lige(y1,1)-y});return billeder.length-1};
  const mat=m=>`matrix(${[m.a,m.b,m.c,m.d,m.e,m.f].map(v=>+v.toFixed(3)).join(' ')})`;
  const hjoerner=(el)=>{const b=el.getBBox(),m=el.getCTM(),r=[];
    for(const [x,y] of [[b.x,b.y],[b.x+b.width,b.y],[b.x,b.y+b.height],[b.x+b.width,b.y+b.height]])r.push([m.a*x+m.c*y+m.e,m.b*x+m.d*y+m.f]);
    return r};
  function maalTing(svg){
    maal.innerHTML=`<g>${svg}</g>`;const rod=maal.firstChild,liv=[];let nr=0;
    rod.querySelectorAll('.roeg,.spin,.blink,.tw,.vaj,.hop,.vip,.spring,.glid,.sprut,.stig').forEach(el=>{
      if(!el.isConnected)return;
      const m=el.getCTM(),k=hjoerner(el),xs=k.map(p=>p[0]),ys=k.map(p=>p[1]);
      const x0=Math.min(...xs),x1=Math.max(...xs),y0=Math.min(...ys),y1=Math.max(...ys);
      if(el.classList.contains('roeg')){liv.push({t:'roeg',x:+((x0+x1)/2).toFixed(1),y:+((y0+y1)/2).toFixed(1),s:+((x1-x0)/18).toFixed(2),c:el.getAttribute('fill')})}
      else if(el.classList.contains('spin')){
        // drejer om sit eget nulpunkt: billedet er et kvadrat med nulpunktet i midten
        const b=el.getBBox(),sk=Math.hypot(m.a,m.b),r=Math.ceil(Math.max(Math.hypot(b.x,b.y),Math.hypot(b.x+b.width,b.y),Math.hypot(b.x,b.y+b.height),Math.hypot(b.x+b.width,b.y+b.height))*sk)+KANT_LUFT;
        const n=billede(`<g transform="matrix(${+m.a.toFixed(3)} ${+m.b.toFixed(3)} ${+m.c.toFixed(3)} ${+m.d.toFixed(3)} 0 0)">${el.outerHTML}</g>`,-r,-r,r,r);
        liv.push({t:'spin',b:n,x:+m.e.toFixed(1),y:+m.f.toFixed(1),sek:el.classList.contains('langsom')?26:7})}
      else{const t=['vaj','blink','hop','vip','spring','glid','sprut','stig'].find(c=>el.classList.contains(c))||'tw';
        const n=billede(`<g transform="${mat(m)}">${el.outerHTML}</g>`,x0-3,y0-3,x1+3,y1+3);
        liv.push({t,b:n,x:billeder[n].x,y:billeder[n].y,k:nr++})}
      el.remove()});
    const b=rod.getBBox();
    const n=b.width&&b.height?billede(rod.innerHTML,b.x-KANT_LUFT,b.y-KANT_LUFT,b.x+b.width+KANT_LUFT,b.y+b.height+KANT_LUFT):-1;
    return {n,liv};
  }
  // figurer (tegnet om nulpunktet) og ting (tegnet på deres plads)
  const fig={};
  for(const navn in figurer){const {n,liv}=maalTing(figurer[navn]);fig[navn]={b:n,x:billeder[n].x,y:billeder[n].y};if(liv.length)fig[navn].liv=liv}
  const ud=[],steder={};
  ting.forEach(t=>{
    if(t.fig){const [x,y]=StjaerVerden.P(t.i,t.j);const o={l:t.lag,f:t.fig,x:+x.toFixed(1),y:+y.toFixed(1)};if(t.s!==1)o.s=t.s;ud.push(o);return}
    const {n,liv}=maalTing(t.svg);if(n<0)return;
    const o={l:t.lag,b:n,x:billeder[n].x,y:billeder[n].y};if(liv.length)o.liv=liv;if(t.vug)o.vug=1;
    if(t.sted){o.id=t.sted;steder[t.sted]={top:t.top.map(v=>+v.toFixed(1))}}
    ud.push(o)});
  maal.remove();
  // pak: højeste først, hylde for hylde
  const orden=billeder.map((b,n)=>n).sort((a,b)=>billeder[b].h-billeder[a].h||billeder[b].w-billeder[a].w);
  const sider=[];let side=null,hx=0,hy=0,hh=0;
  for(const n of orden){const b=billeder[n];
    if(b.w+2*LUFT>ARK||b.h+2*LUFT>ARK)throw new Error(`Billede ${n} er for stort til arket: ${b.w} x ${b.h}`);
    if(!side||hx+b.w+LUFT>ARK){hx=LUFT;hy+=hh+LUFT;hh=0}
    if(!side||hy+b.h+LUFT>ARK){side={dele:[],h:0};sider.push(side);hx=LUFT;hy=LUFT;hh=0}
    b.ark=sider.length-1;b.ax=hx;b.ay=hy;side.dele.push(n);hx+=b.w+LUFT;hh=Math.max(hh,b.h);side.h=Math.max(side.h,hy+b.h+LUFT)}
  const svg=sider.map(s=>({h:lige(s.h,1),svg:`<svg xmlns="${NS}" viewBox="0 0 ${ARK} ${lige(s.h,1)}">`+s.dele.map(n=>{const b=billeder[n];
    return `<svg x="${b.ax}" y="${b.ay}" width="${b.w}" height="${b.h}" viewBox="${b.x} ${b.y} ${b.w} ${b.h}">${b.markup}</svg>`}).join('')+'</svg>'}));
  return {sider:svg,data:{ark:sider.length,billeder:billeder.map(b=>[b.ark,b.ax,b.ay,b.w,b.h]),figurer:fig,ting:ud,steder}};
}

/* ---------- Spillenes ikoner ----------
   Hvert ikon får sit eget lille ark, så kortet kun henter dem, der bruges: hele ikonet i hvile, og hver bevægelig del med og uden sin hvide kant.
   De låste udgaver ligger for sig, for på hjemmesiden er intet låst. */
const KANT='<filter id="kant" filterUnits="userSpaceOnUse" x="-60" y="-100" width="370" height="370"><feMorphology in="SourceAlpha" operator="dilate" radius="5" result="d"/><feGaussianBlur in="d" stdDeviation=".9" result="d1"/><feComponentTransfer in="d1" result="d2"><feFuncA type="linear" slope="3" intercept="-1"/></feComponentTransfer><feFlood flood-color="#fff"/><feComposite in2="d2" operator="in"/></filter>';
const IKON_DEFS=`<defs>${KANT}<filter id="gips"><feColorMatrix type="matrix" values=".17 .34 .06 0 .42  .17 .34 .06 0 .46  .17 .34 .06 0 .53  0 0 0 1 0"/></filter><clipPath id="flig"><path d="M0 0 H150 Q142 70 104 104 Q74 150 0 170z"/></clipPath></defs>`;
const kant=s=>`<g filter="url(#kant)">${s}</g>`;
// 'translate(4px,2px) rotate(5deg)' bliver til tal: [flyt x, flyt y, drej, skala x, skala y, skråt y]
function stilling(s){const r=[0,0,0,1,1,0];
  for(const [,navn,v] of (s||'').matchAll(/(\w+)\(([^)]*)\)/g)){const [a,b]=v.split(',').map(parseFloat);
    if(navn==='translate'){r[0]+=a;r[1]+=b||0}else if(navn==='translateX')r[0]+=a;else if(navn==='translateY')r[1]+=a;else if(navn==='rotate')r[2]+=a;
    else if(navn==='scale'){r[3]*=a;r[4]*=b??a}else if(navn==='scaleX')r[3]*=a;else if(navn==='scaleY')r[4]*=a;else if(navn==='skewY')r[5]+=a;else throw new Error(`Ukendt bevægelse: ${navn}`)}
  return r.map(v=>+v.toFixed(3))}
const stil=s=>{const u={};if(!s)return u;if(!s.includes(':'))s='transform:'+s;for(const d of s.split(';')){const [k,v]=d.split(':');if(k==='transform')u.t=stilling(v);else if(k==='opacity')u.a=+v}return u};
// '0%,100%{transform:none}40%{…}' bliver til to spor: stillinger og synlighed
function spor(gor,hvile,synlig){const t=[],a=[];
  for(const [,naar,s] of gor.matchAll(/([\d.%,]+)\{([^}]*)\}/g)){const v=stil(s);for(const n of naar.split(',')){const f=parseFloat(n)/100;if(v.t)t.push([f,...v.t]);if(v.a!==undefined)a.push([f,v.a])}}
  const hel=(l,start)=>{if(!l.length)return l;l.sort((x,y)=>x[0]-y[0]);if(l[0][0]>0)l.unshift([0,...start]);if(l.at(-1)[0]<1)l.push([1,...start]);return l};
  return [hel(t,hvile),hel(a,[synlig])]}
async function boks(markup){
  const [x,y,w]=[-60,-100,370],img=new Image();
  img.src='data:image/svg+xml,'+encodeURIComponent(`<svg xmlns="${NS}" width="${w}" height="${w}" viewBox="${x} ${y} ${w} ${w}">${IKON_DEFS}${markup}</svg>`);await img.decode();
  const c=document.createElement('canvas');c.width=c.height=w;const q=c.getContext('2d',{willReadFrequently:true});q.drawImage(img,0,0);const d=q.getImageData(0,0,w,w).data;
  let x0=w,y0=w,x1=-1,y1=-1;for(let n=3;n<d.length;n+=4)if(d[n]){const i=(n-3)/4,a=i%w,b=(i-a)/w;x0=Math.min(x0,a);x1=Math.max(x1,a);y0=Math.min(y0,b);y1=Math.max(y1,b)}
  if(x1<0)throw new Error('Tom tegning: '+markup.slice(0,80));
  return [lige(x0+x-1),lige(y0+y-1),lige(x1+x+2,1),lige(y1+y+2,1)];
}
async function pakIkon(lav){
  const dele=[];
  const ny=async(markup,maalt=markup)=>{const [x0,y0,x1,y1]=await boks(maalt);dele.push({markup,x:x0,y:y0,w:x1-x0,h:y1-y0});return dele.length-1};
  const ud=await lav(ny);
  const orden=dele.map((_,n)=>n).sort((a,b)=>dele[b].h-dele[a].h),W=Math.max(400,...dele.map(d=>d.w+2*LUFT));let x=LUFT,y=LUFT,hh=0,bredde=0;
  for(const n of orden){const d=dele[n];if(x+d.w+LUFT>W){x=LUFT;y+=hh+LUFT;hh=0}d.ax=x;d.ay=y;x+=d.w+LUFT;bredde=Math.max(bredde,x);hh=Math.max(hh,d.h)}
  const w=lige(bredde,1),h=lige(y+hh+LUFT,1);
  return {w,h,svg:`<svg xmlns="${NS}" viewBox="0 0 ${w} ${h}">${IKON_DEFS}${dele.map(d=>`<svg x="${d.ax}" y="${d.ay}" width="${d.w}" height="${d.h}" viewBox="${d.x} ${d.y} ${d.w} ${d.h}">${d.markup}</svg>`).join('')}</svg>`,data:{...ud,r:dele.map(d=>[d.ax,d.ay,d.w,d.h,d.x,d.y])}};
}
async function trae(dele,ny){const ud=[];
  for(const d of dele){
    if(typeof d==='string'){ud.push([await ny(d,kant(d)),await ny(kant(d))]);continue}
    const hvil=stilling(d.hvil),synlig=d.skjult?0:1,ned=stil(d.ned),[g,a]=spor(d.gor,hvil,synlig);
    const o={o:d.o.map(v=>+(+v).toFixed(1)),i:await trae(Array.isArray(d.tegning)?d.tegning:[d.tegning],ny)};
    if(d.hvil)o.h=hvil;if(d.skjult)o.s=0;if(ned.t)o.n=ned.t;if(ned.a!==undefined)o.na=ned.a;
    if(g.length)o.g=g;if(a.length)o.a=a;o.m=d.ms||1.05;if(d.d)o.d=+d.d.toFixed(3);if(d.blidt)o.b=d.blidt;
    ud.push(o)}
  return ud}
// ikonet, som det står, når intet sker
const iHvile=dele=>dele.map(d=>typeof d==='string'?d:d.skjult?'':`<g${d.hvil?` transform="${d.hvil.replace('deg)',` ${d.o})`)}"`:''}>${iHvile(Array.isArray(d.tegning)?d.tegning:[d.tegning])}</g>`).join('');
async function bygIkoner(){
  const ark={},data={};
  for(const sted in SPILIKONER.PLADS){
    const [navn,i,j]=SPILIKONER.PLADS[sted],{skygge,dele}=SPILIKONER.ikon(navn),alt=iHvile(dele);
    const aaben=await pakIkon(async ny=>{const u={hv:await ny(skygge+kant(alt)+alt)};if(skygge)u.sk=await ny(skygge);u.t=await trae(dele,ny);return u});
    const lille=`<g transform="translate(18,6) scale(.86)">${SPILIKONER.motiv(navn).replace(/<ellipse[^>]*opacity="\.18"[^>]*>/,'')}</g>`,hegn=SPILIKONER.hegn(),graa=`<g filter="url(#gips)">${lille}</g>${hegn}`;
    // fligen med farve lægges oven på, så hegnet skal med igen
    const laast=await pakIkon(async ny=>({hv:await ny(kant(lille+hegn)+graa),fl:await ny(`<g clip-path="url(#flig)">${lille}</g><g clip-path="url(#flig)">${hegn}</g>`)}));
    ark['ikon-'+sted]=aaben;ark['laast-'+sted]=laast;
    const [x,y]=StjaerVerden.P(i,j);
    data[sted]={x:+x.toFixed(1),y:+y.toFixed(1),aaben:aaben.data,laast:laast.data};
  }
  const b=await pakIkon(async ny=>({t:await trae(SPILIKONER.baever().map(d=>typeof d==='string'?SPILIKONER.sat(172,152,.92,d):{...d,tegning:SPILIKONER.sat(172,152,.92,d.tegning),o:[172+d.o[0]*.92,152+d.o[1]*.92]}),ny)}));
  ark.baever=b;
  return {ark,data:{steder:data,baever:b.data}};
}

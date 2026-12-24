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
    rod.querySelectorAll('.roeg,.spin,.blink,.tw,.vaj').forEach(el=>{
      if(!el.isConnected)return;
      const m=el.getCTM(),k=hjoerner(el),xs=k.map(p=>p[0]),ys=k.map(p=>p[1]);
      const x0=Math.min(...xs),x1=Math.max(...xs),y0=Math.min(...ys),y1=Math.max(...ys);
      if(el.classList.contains('roeg')){liv.push({t:'roeg',x:+((x0+x1)/2).toFixed(1),y:+((y0+y1)/2).toFixed(1),s:+((x1-x0)/18).toFixed(2),c:el.getAttribute('fill')})}
      else if(el.classList.contains('spin')){
        // drejer om sit eget nulpunkt: billedet er et kvadrat med nulpunktet i midten
        const b=el.getBBox(),sk=Math.hypot(m.a,m.b),r=Math.ceil(Math.max(Math.hypot(b.x,b.y),Math.hypot(b.x+b.width,b.y),Math.hypot(b.x,b.y+b.height),Math.hypot(b.x+b.width,b.y+b.height))*sk)+KANT_LUFT;
        const n=billede(`<g transform="matrix(${+m.a.toFixed(3)} ${+m.b.toFixed(3)} ${+m.c.toFixed(3)} ${+m.d.toFixed(3)} 0 0)">${el.outerHTML}</g>`,-r,-r,r,r);
        liv.push({t:'spin',b:n,x:+m.e.toFixed(1),y:+m.f.toFixed(1),sek:el.classList.contains('langsom')?26:7})}
      else{const t=el.classList.contains('vaj')?'vaj':el.classList.contains('blink')?'blink':'tw';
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

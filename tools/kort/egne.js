/* De nye egne uden om byen: bjergene, Tivoli, stationen, landet og havnen. Fantasisteder, tegnet med motoren i motor.js. */
'use strict';
Object.assign(ICON,{
  hus:'<path d="M-17 16 V-2 L0 -17 L17 -2 V16Z" fill="#fff"/><rect x="-5" y="3" width="10" height="13" fill="#888"/>',
  bjerg:'<path d="M-20 15 L-5 -14 L4 2 L9 -6 L20 15Z" fill="#fff"/><path d="M-9 -6 L-5 -14 L-1 -7 L-5 -4Z" fill="#888"/>',
  hjul:'<circle r="15" fill="none" stroke="#fff" stroke-width="4"/><path d="M-15 0 H15 M0 -15 V15 M-10.6 -10.6 L10.6 10.6 M-10.6 10.6 L10.6 -10.6" stroke="#fff" stroke-width="2.5"/><circle r="4" fill="#fff"/>',
  anker:'<path d="M0 -8 V15 M-14 4 Q-13 15 0 15 Q13 15 14 4 M-8 -2 H8" stroke="#fff" stroke-width="5" fill="none" stroke-linecap="round"/><circle cy="-12" r="5" fill="none" stroke="#fff" stroke-width="4"/>',
  aks:'<path d="M0 18 V-6" stroke="#fff" stroke-width="4"/><g fill="#fff"><ellipse cx="0" cy="-12" rx="5" ry="8"/><ellipse cx="-8" cy="-3" rx="4.5" ry="7" transform="rotate(-30 -8 -3)"/><ellipse cx="8" cy="-3" rx="4.5" ry="7" transform="rotate(30 8 -3)"/><ellipse cx="-8" cy="7" rx="4.5" ry="7" transform="rotate(-30 -8 7)"/><ellipse cx="8" cy="7" rx="4.5" ry="7" transform="rotate(30 8 7)"/></g>',
  flag:'<path d="M-10 17 V-16" stroke="#fff" stroke-width="4" stroke-linecap="round"/><path d="M-8 -15 H14 V1 H-8Z" fill="#fff"/><path d="M-8 -15 h7 v8 h-7z M-1 -7 h7 v8 h-7z M6 -15 h8 v8 h-8z" fill="#888"/>',
  node:'<path d="M-6 12 V-14 L12 -18 V8" stroke="#fff" stroke-width="4" fill="none"/><circle cx="-10" cy="12" r="6" fill="#fff"/><circle cx="8" cy="8" r="6" fill="#fff"/>',
  hakke:'<path d="M-12 16 L8 -8" stroke="#fff" stroke-width="5" stroke-linecap="round"/><path d="M-6 -14 Q10 -16 16 2" stroke="#fff" stroke-width="6" fill="none" stroke-linecap="round"/>',
});
// røg: kun et mærke; kortet tegner selv røgen, der stiger op herfra
const puff=(x,y,sc=1,c='#ffffff')=>`<circle class="roeg" cx="${f(x)}" cy="${f(y)}" r="${f(9*sc)}" fill="${c}"/>`;
const vimpel=(i,j,z,c,h=.9)=>{const [x,y]=P(i,j,z);return `<line x1="${f(x)}" y1="${f(y)}" x2="${f(x)}" y2="${f(y-h*T)}" stroke="#5a3a24" stroke-width="3"/><polygon class="vaj" points="${f(x)},${f(y-h*T)} ${f(x+20)},${f(y-h*T+6)} ${f(x)},${f(y-h*T+13)}" fill="${c}"/>`};
const spk=a=>a.map(p=>P(p[0],p[1],p[2]||0).map(f).join(' '));
const sti=a=>'M'+spk(a).join('L');
function bjerg(i,j,w,h,c='#9a958c',sne=true){const a=[i+w/2,j+w/2,h],L=(p,t)=>p.map((v,k)=>v+(a[k]-v)*t);
  const A=[i,j+w,0],B=[i+w,j+w,0],D=[i+w,j,0];let s=pg([A,B,a],c)+pg([B,D,a],shade(c,-.25));
  if(sne){const t=.6;s+=pg([L(A,t),L(B,t),a],'#fff')+pg([L(B,t),L(D,t),a],'#dbe6f2')}
  return s}
const telt=(i,j,c)=>pg([[i,j+1,0],[i+1,j+1,0],[i+.5,j+.5,.9]],c)+pg([[i+1,j,0],[i+1,j+1,0],[i+.5,j+.5,.9]],shade(c,-.25))+pg([[i+.35,j+1,0],[i+.65,j+1,0],[i+.5,j+.8,.5]],'#3a2a20');

const EGNE_TEGNER={
  bad(i,j){const [px,py]=P(i+2.6,j+1.6);let s=`<ellipse cx="${f(px)}" cy="${f(py)}" rx="92" ry="46" fill="#e8f6fb"/><ellipse cx="${f(px)}" cy="${f(py)}" rx="80" ry="38" fill="#4fbfe9"/>`;
    s+=box(i,j,.9,.9,2.6,'#fff')+box(i-.1,j-.1,1.1,1.1,.14,'#ffb703',2.6)+pyr(i-.1,j-.1,1.1,1.1,3.3,.6,'#e63b2e')+box(i+.05,j+.05,.1,.1,.6,'#fff',2.7)+box(i+.75,j+.75,.1,.1,.6,'#fff',2.7);
    const a=P(i+.9,j+.5,2.6),b=P(i+2.2,j+1.4,0);
    s+=`<path d="M${f(a[0])} ${f(a[1])} C${f(a[0]+70)} ${f(a[1]+10)} ${f(a[0]-20)} ${f(a[1]+70)} ${f(b[0])} ${f(b[1])}" stroke="#ff5fa2" stroke-width="15" fill="none" stroke-linecap="round"/><path d="M${f(a[0])} ${f(a[1])} C${f(a[0]+70)} ${f(a[1]+10)} ${f(a[0]-20)} ${f(a[1]+70)} ${f(b[0])} ${f(b[1])}" stroke="#ffd0e4" stroke-width="6" fill="none" stroke-linecap="round"/>`;
    s+=`<circle cx="${f(px+30)}" cy="${f(py+6)}" r="12" fill="none" stroke="#ffd23f" stroke-width="7"/><circle cx="${f(px-34)}" cy="${f(py-8)}" r="9" fill="#e63b2e"/><path d="M${f(px-43)} ${f(py-8)} h18" stroke="#fff" stroke-width="4"/>`;
    return {s,w:4.4,d:2.8,h:1,top:P(i+.45,j+.45,4.6)}},
  fly(i,j){const L=7;let s='';
    s+=box(i+.4,j-1.7,2,1.3,.9,'#d9d4c8')+gable(i+.4,j-1.7,2,1.3,.9,.6,'#3d7fd9','#d9d4c8')+wL(i+.4,j-1.7,1.3,.3,0,1.4,.7,'#4a4f66');
    const [vx,vy]=P(i+3.2,j-.9,1.5);s+=box(i+3.2,j-.9,.08,.08,1.5,'#fff')+`<path class="vaj" d="M${f(vx)} ${f(vy)} l30 5 l0 9 l-30 5z" fill="#ff8c1a"/>`;
    // lille fly på banen
    const [fx,fy]=P(i+5.6,j+.5,.25);s+=`<g transform="translate(${f(fx)},${f(fy)})"><ellipse cx="0" cy="12" rx="30" ry="9" fill="#000" opacity=".14"/><path d="M-34 0 L-6 -24 L2 -22 L-10 0Z M-34 0 L-2 14 L6 10 L-10 0Z" fill="#e63b2e"/><path d="M-32 -4 Q0 -14 32 4 Q0 12 -32 -4Z" fill="#fff" stroke="#3a3f55" stroke-width="2"/><path d="M-30 -5 l-8 -14 l10 2 l6 10z" fill="#e63b2e"/><circle cx="18" cy="0" r="4" fill="#3da9fc"/></g>`;
    return {s,w:L,d:1,h:.6,i0:i,j0:j-1.7,w0:L,d0:2.7,top:P(i+1.4,j-1,2.6),dybde:i+j+2}},
  mine(i,j){const w=6,d=6,h=4.6;let s=bjerg(i,j,w,h,'#8f8a80');
    const e=i+2.3,n=j+w-.55;
    s+=box(e,n,1.5,.6,1.15,'#6b4a2f')+wL(e,n,.6,.25,0,1,.9,'#17121c')+box(e-.1,n-.05,1.7,.7,.14,'#8a5a3c',1.15);
    s+=flat(e+.45,n+.6,e+1.05,n+3.2,'#b7a58a');for(let k=0;k<6;k++)s+=flat(e+.4,n+.75+k*.42,e+1.1,n+.85+k*.42,'#6b4a2f');
    s+=ln([e+.55,n+.6],[e+.55,n+3.2],'#555',3)+ln([e+.95,n+.6],[e+.95,n+3.2],'#555',3);
    s+=box(e+.45,n+1.9,.6,.8,.4,'#7b7f8c',.12);const [gx,gy]=P(e+.75,n+2.3,.55);
    s+=`<circle cx="${f(gx-6)}" cy="${f(gy)}" r="7" fill="#ffd23f"/><circle cx="${f(gx+5)}" cy="${f(gy-3)}" r="7" fill="#ffb703"/><circle cx="${f(gx)}" cy="${f(gy-8)}" r="6" fill="#ffe680"/>`;
    const [lx,ly]=P(e-.1,n+.65,1);s+=`<circle class="blink" cx="${f(lx)}" cy="${f(ly)}" r="6" fill="#ffd23f"/>`;
    return {s,w,d:d+3,h:2.2,top:P(e+.75,n+.3,2.6),dybde:i+j+w+2}},
  vulkan(i,j){const w=4.6,h=3.4,a=[i+w/2,j+w/2,h],L=(p,t)=>p.map((v,k)=>v+(a[k]-v)*t),A=[i,j+w,0],B=[i+w,j+w,0],D=[i+w,j,0],t=.78;
    let s=pg([A,B,L(B,t),L(A,t)],'#7b5b4f')+pg([B,D,L(D,t),L(B,t)],shade('#7b5b4f',-.25))+pg([L(A,t),L(B,t),L(D,t),L([i,j,0],t)],'#ff6b1a');
    const [lx,ly]=P(i+w*.62,j+w,0),[tx,ty]=P(...L(B,t));
    s+=`<path d="M${f(tx-8)} ${f(ty)} Q${f(tx-22)} ${f((ty+ly)/2)} ${f(lx-30)} ${f(ly-30)}" stroke="#ff6b1a" stroke-width="9" fill="none" stroke-linecap="round"/>`;
    const [px,py]=P(...a);s+=puff(px,py+18,1.5,'#d9d4cf');
    return {s,w,d:w,h:2.6,top:P(i+w/2,j+w/2,h+.9)}},
  lejr(i,j){let s=telt(i,j,'#e63b2e')+telt(i+1.4,j+.5,'#3d7fd9')+telt(i+.4,j+1.5,'#ffd23f')+vimpel(i+1.9,j+1,.9,'#e63b2e',.7);
    const [bx,by]=P(i+1.6,j+2.1);s+=`<ellipse cx="${f(bx)}" cy="${f(by)}" rx="11" ry="6" fill="#5a3a24"/><path class="blink" d="M${f(bx-6)} ${f(by)} Q${f(bx)} ${f(by-26)} ${f(bx+6)} ${f(by)}Z" fill="#ff8c1a"/>`;
    return {s,w:2.6,d:2.6,h:1,top:P(i+1.2,j+1.2,1.9)}},
  tivoli(i,j){const {L,frem,hjem,rundt}=StjaerVerden.RUTSJEBANE;let s='';
    frem.forEach((p,k)=>{if(k%3===0)s+=ln(p,[p[0],p[1],0],'#ffffff',3)});
    const d=sti(rundt)+'Z';
    s+=`<path d="${d}" fill="none" stroke="#8c1f2b" stroke-width="10" stroke-linejoin="round"/><path d="${d}" fill="none" stroke="#e63b2e" stroke-width="6" stroke-linejoin="round"/>`;
    hjem.forEach((p,k)=>{if(k%3===0)s+=ln(p,[p[0],p[1],0],'#ffffff',3)});
    return {s,w:L,d:1.7,h:2.4,top:P(i+1.8,j,4.2),dybde:i+j+L/2+1}},
  karrusel(i,j){const [cx,cy]=P(i,j);let s='';
    s+=`<ellipse cx="${f(cx)}" cy="${f(cy)}" rx="52" ry="30" fill="#c9a36a"/><ellipse cx="${f(cx)}" cy="${f(cy-8)}" rx="50" ry="28" fill="#ffe9a8"/>`;
    for(let k=0;k<6;k++){const a=k/6*6.283,x=cx+40*Math.cos(a),y=cy-8+22*Math.sin(a);s+=`<line x1="${f(x)}" y1="${f(y)}" x2="${f(x)}" y2="${f(y-58)}" stroke="#fff" stroke-width="3"/><circle cx="${f(x)}" cy="${f(y-20)}" r="7" fill="${['#ff8fab','#6ec1e4','#ffd23f'][k%3]}"/>`}
    s+=`<path d="M${f(cx-56)} ${f(cy-62)} L${f(cx)} ${f(cy-118)} L${f(cx+56)} ${f(cy-62)} Q${f(cx)} ${f(cy-40)} ${f(cx-56)} ${f(cy-62)}Z" fill="#e63b2e"/><path d="M${f(cx-20)} ${f(cy-52)} L${f(cx)} ${f(cy-118)} L${f(cx+20)} ${f(cy-52)}Z" fill="#fff"/>`+vimpel(i,j,2.95,'#ffd23f',.5);
    return {s,w:2.6,d:1.6,h:2.6,i0:i-1.3,j0:j-.8,top:P(i,j,3.6)}},
  hjul(i,j){const [cx,cy]=P(i,j,3.6),[ax,ay]=P(i-1.1,j+.3),[bx,by]=P(i+1.1,j+.3),R=118;let s='';
    s+=`<path d="M${f(ax)} ${f(ay)} L${f(cx)} ${f(cy)} L${f(bx)} ${f(by)}" stroke="#3a3f55" stroke-width="9" fill="none" stroke-linecap="round"/>`;
    let hj=`<circle r="${R}" fill="none" stroke="#ff5fa2" stroke-width="8"/><circle r="${R-22}" fill="none" stroke="#ffd23f" stroke-width="4"/>`;
    for(let k=0;k<8;k++){const a=k/8*6.283,x=R*Math.cos(a),y=R*Math.sin(a);hj+=`<line x2="${f(x)}" y2="${f(y)}" stroke="#fff" stroke-width="4"/><circle cx="${f(x)}" cy="${f(y)}" r="15" fill="${['#e63b2e','#3da9fc','#ffd23f','#7bd389'][k%4]}" stroke="#fff" stroke-width="3"/>`}
    s+=`<g transform="translate(${f(cx)},${f(cy)})"><g class="spin langsom">${hj}</g><circle r="12" fill="#3a3f55"/></g>`;
    return {s,w:2.4,d:1.2,h:6,i0:i-1.2,j0:j-.4,top:P(i,j,7)}},
  cirkus(i,j){const w=3,r='#e63b2e';let s=box(i,j,w,w,.8,'#fff');for(let k=0;k<3;k++)s+=wL(i,j,w,.15+k*1.05,0,.5,.8,r)+wR(i,j,w,.15+k*1.05,0,.5,.8,shade(r,-.2));
    s+=pyr(i-.15,j-.15,w+.3,w+.3,.8,1.9,r)+pg([[i+1.1,j+w+.15,.8],[i+1.9,j+w+.15,.8],[i+w/2,j+w/2,2.7]],'#fff')+pg([[i+w+.15,j+1.1,.8],[i+w+.15,j+1.9,.8],[i+w/2,j+w/2,2.7]],'#e8e8e8');
    s+=wL(i,j,w,1.2,0,.6,.65,'#3a2a20')+vimpel(i+w/2,j+w/2,2.7,'#ffd23f',.6);
    return {s,w,d:w,h:2.4,top:P(i+w/2,j+w/2,3.8)}},
  scene(i,j){const w=3.4,d=2;let s=box(i,j,w,d,.45,'#5a4a78')+box(i,j,w,.3,2.2,'#2b2440',.45)+box(i,j+.3,.5,.6,1.1,'#222',.45)+box(i+w-.5,j+.3,.5,.6,1.1,'#222',.45);
    s+=box(i-.1,j-.1,w+.2,d*.7,.16,'#9d4edd',2.65)+box(i+1.2,j+1,1,.5,.5,'#444',.45);
    const bc=['#ff5fa2','#ffd23f','#3da9fc','#7bd389','#ff8c1a'];for(let k=0;k<5;k++){const [x,y]=P(i+.4+k*.65,j+d*.7,2.6);s+=`<circle class="blink" cx="${f(x)}" cy="${f(y)}" r="7" fill="${bc[k]}"/>`}
    const [sx,sy]=P(i+.25,j+.95,1.15),[tx,ty]=P(i+w-.25,j+.95,1.15);s+=`<circle cx="${f(sx)}" cy="${f(sy)}" r="8" fill="#666"/><circle cx="${f(tx)}" cy="${f(ty)}" r="8" fill="#666"/>`;
    const [nx,ny]=P(i+w/2,j+1,2.2);s+=`<g class="tw" transform="translate(${f(nx)},${f(ny)})">${ICON.node.replace(/#fff/g,'#ffd23f')}</g>`;
    return {s,w,d,h:2.8,top:P(i+w/2,j+d/2,3.9)}},
  race(i,j){const {w,d}=StjaerVerden.RACERBANE,mj=j+d/2-1;let s='';
    s+=box(i+w-1.6,mj+.1,.16,.16,1.5,'#3a3f55')+box(i+w-.05,mj+.1,.16,.16,1.5,'#3a3f55');
    for(let a=0;a<6;a++)s+=pg([[i+w-1.6+a*.28,mj+.26,1.2],[i+w-1.32+a*.28,mj+.26,1.2],[i+w-1.32+a*.28,mj+.26,1.6],[i+w-1.6+a*.28,mj+.26,1.6]],a%2?'#ffffff':'#222222');
    const ti=i+w+.3,tj=j+2.6;for(let k=0;k<3;k++)s+=box(ti+k*.4,tj,.4,3.4,.35+k*.35,['#3d7fd9','#3270c4','#2a62ad'][k]);
    s+=box(ti-.1,tj-.1,1.5,3.6,.12,'#e63b2e',1.9)+box(ti+1.1,tj,.12,.12,1.9,'#ffffff')+box(ti+1.1,tj+3.28,.12,.12,1.9,'#ffffff');
    const pc=['#ffd23f','#ff8fab','#fff','#7bd389'];for(let k=0;k<9;k++){const [x,y]=P(ti+.2+(k%3)*.4,tj+.4+k*.33,.5+(k%3)*.35);s+=`<circle cx="${f(x)}" cy="${f(y-4)}" r="5" fill="${pc[k%4]}"/>`}
    s+=vimpel(i+w-.8,mj+.2,1.6,'#e63b2e',.5);
    return {s,w:3,d:3.6,h:2,i0:i+w-1.6,j0:tj,top:P(i+w-.8,mj,2.9),dybde:i+j+w+d/2}},
  station(i,j){const w=4.6,d=1.5,h=1.5,r='#c8553d';let s=box(i,j,w,d,h,r)+gable(i,j,w,d,h,.8,'#4a4f66',r);
    s+=box(i+1.9,j+.2,.9,1.3,2.7,shade(r,-.08))+pyr(i+1.8,j+.1,1.1,1.5,2.7,.8,'#4a4f66');
    const [ux,uy]=P(i+2.35,j+1.5,2.2);s+=`<circle cx="${f(ux)}" cy="${f(uy)}" r="11" fill="#fff" stroke="#333" stroke-width="3"/><path d="M${f(ux)} ${f(uy-7)} V${f(uy)} H${f(ux+5)}" stroke="#333" stroke-width="2.5" fill="none"/>`;
    for(let k=0;k<4;k++)s+=wL(i,j,d,.3+k*1.1+(k>1?.5:0),.35,.55,.7,k===1?'#7a4b2a':'#bfe9f7');
    s+=box(i-.4,j+d+.25,w+.8,.75,.14,'#d9d4c8');
    for(let k=0;k<3;k++)s+=box(i+.2+k*2,j+d+.85,.1,.1,1,'#fff');s+=box(i-.2,j+d+.35,w+.4,.75,.1,'#4a4f66',1.14);
    return {s,w,d:d+1.1,h:2.4,top:P(i+w/2,j+d/2,4.3)}},
  remise(i,j){const w=2.8,d=2.2,h=1.5,c='#7a3b2e';let s=box(i,j,w,d,h,c)+gableJ(i,j,w,d,h,.9,'#3a3f55',c);
    s+=wL(i,j,d,.5,0,1.8,1.35,'#1d1a22')+wL(i,j,d,.9,0,1,.75,'#2e9e4f')+wL(i,j,d,1.15,.75,.5,.3,'#222');
    const [x,y]=P(i+1.4,j+d,1);s+=`<circle cx="${f(x)}" cy="${f(y)}" r="8" fill="#ffd23f"/>`;
    // vandtårn
    const ti=i+w+.5,tj=j+.6;s+=box(ti+.1,tj+.1,.12,.12,1.6,'#5a3a24')+box(ti+.7,tj+.1,.12,.12,1.6,'#5a3a24')+box(ti+.4,tj+.6,.12,.12,1.6,'#5a3a24')+box(ti,tj,.95,.8,.8,'#a9785a',1.6)+pyr(ti-.08,tj-.08,1.1,.95,2.4,.45,'#4a4f66');
    return {s,w:w+1.5,d,h:2.2,top:P(i+w/2,j+d/2,3.5)}},
  fabrik(i,j){const w=4.5,d=2.6,h=1.5,c='#d9d4c8';let s='';
    s+=box(i+.3,j-.7,.5,.5,3.6,'#b5452f')+box(i+.25,j-.75,.6,.6,.2,'#fff',2.9)+box(i+1.3,j-.7,.5,.5,3,'#b5452f')+box(i+1.25,j-.75,.6,.6,.2,'#fff',2.4);
    const [p1x,p1y]=P(i+.55,j-.45,3.7),[p2x,p2y]=P(i+1.55,j-.45,3.1);s+=puff(p1x,p1y,1.3)+puff(p2x,p2y,1.1);
    s+=box(i,j,w,d,h,c);
    for(let k=0;k<3;k++){const a=i+k*1.5;s+=pg([[a,j,h],[a+1.5,j,h],[a+1.5,j+d,h],[a,j+d,h+.7],[a,j,h+.7]].slice(0,0),'')+
      pg([[a,j+d,h],[a+1.5,j+d,h],[a,j+d,h+.7]],shade(c,-.05))+pg([[a,j,h+.7],[a,j+d,h+.7],[a+1.5,j+d,h],[a+1.5,j,h]],'#3d7fd9')+(k===2?pg([[a+1.5,j,h],[a+1.5,j+d,h],[a+1.5,j+d,h],[a+1.5,j,h]],c):'')}
    for(let k=0;k<4;k++)s+=wL(i,j,d,.3+k*1.05,.7,.7,.45,'#bfe9f7');s+=wL(i,j,d,1.7,0,1,.6,'#4a4f66');
    s+=wR(i,j,w,.5,.2,1.6,.9,'#4a4f66');
    // bånd med kasser ud af porten
    s+=box(i+w,j+.9,1.6,.6,.3,'#555');['#ffd23f','#ff8fab','#7bd389'].forEach((q,k)=>s+=box(i+w+.15+k*.5,j+1.02,.32,.36,.3,q,.3));
    return {s,w:w+1.6,d,h:2.2,top:P(i+w/2,j+d/2,3.6)}},
  have(i,j){const w=3.6,d=3;let s=flat(i,j,i+w,j+d,'#8a5a3c');
    for(let k=0;k<5;k++){s+=flat(i+.25+k*.68,j+.2,i+.6+k*.68,j+d-.2,'#6b4226');for(let q=0;q<5;q++){const [x,y]=P(i+.42+k*.68,j+.5+q*.5);s+=`<circle cx="${f(x)}" cy="${f(y-5)}" r="6.5" fill="${['#4caf50','#e63b2e','#ff8c1a','#4caf50','#9d4edd'][k]}"/>`}}
    for(let k=0;k<=7;k++){s+=box(i-.1+k*.53,j+d,.07,.07,.4,'#fff')+box(i+w,j-.1+k*.44,.07,.07,.4,'#fff')}
    // ormen
    let o='';const oc=['#ff5fa2','#ffd23f','#3da9fc','#7bd389','#ff8c1a','#9d4edd'];for(let k=7;k>=0;k--){const [x,y]=P(i+w+.5+.32*k,j+1+Math.sin(k*.9)*.5,.2);o+=`<circle cx="${f(x)}" cy="${f(y)}" r="${k?10:13}" fill="${oc[k%6]}" stroke="#fff" stroke-width="2"/>`}
    const [hx2,hy2]=P(i+w+.5,j+1,.2);o+=`<circle cx="${f(hx2-4)}" cy="${f(hy2-3)}" r="3.5" fill="#fff"/><circle cx="${f(hx2+4)}" cy="${f(hy2-3)}" r="3.5" fill="#fff"/><circle cx="${f(hx2-4)}" cy="${f(hy2-3)}" r="1.6" fill="#222"/><circle cx="${f(hx2+4)}" cy="${f(hy2-3)}" r="1.6" fill="#222"/>`;
    return {s:s+o,w:w+3,d,h:.5,top:P(i+w/2+1,j+d/2,1.6)}},
  dam(i,j){const [x,y]=P(i+1.6,j+1.2);let s=`<ellipse cx="${f(x)}" cy="${f(y)}" rx="88" ry="46" fill="#d9f2c9"/><ellipse cx="${f(x)}" cy="${f(y)}" rx="78" ry="38" fill="#4fbfe9"/>`;
    const gaas=(gx,gy)=>`<ellipse cx="${gx}" cy="${gy}" rx="14" ry="9" fill="#fff"/><path d="M${gx+8} ${gy-2} q6 -20 2 -24" stroke="#fff" stroke-width="6" fill="none" stroke-linecap="round"/><path d="M${gx+11} ${gy-27} l9 2 l-8 3z" fill="#ff8c1a"/>`;
    s+=gaas(f(x-20),f(y-4))+gaas(f(x+26),f(y+10));
    return {s,w:3.2,d:2.4,h:.5,top:P(i+1.6,j+1.2,1.5)}},
  havn(i,j){let s='';const pier=(a,b,L)=>{let q='';for(let k=0;k<=L;k+=1.2)q+=box(a+k,b+.6,.12,.12,.35,'#5a3a24',-.3);return q+box(a,b,L,.7,.1,'#c9a36a',.02)};
    s+=box(i-2.6,j-2.6,1.8,1.3,1.1,'#3d7fd9')+gable(i-2.6,j-2.6,1.8,1.3,1.1,.6,'#4a4f66','#3d7fd9')+wL(i-2.6,j-2.6,1.3,.3,0,.5,.7,'#fff');
    ['#e63b2e','#ffd23f','#2e9e4f','#ff8c1a'].forEach((c,k)=>s+=box(i-.4+(k%2)*.9,j-2.4,.8,.5,.45,c,k>1?.45:0));
    // kran
    s+=box(i+.9,j-1.2,.25,.25,2.6,'#ffb703')+box(i+.9,j-1.2,.25,2.4,.2,'#ffb703',2.6)+ln([i+1,j+1,2.6],[i+1,j+1,1.2],'#333',2)+box(i+.8,j+.8,.45,.4,.35,'#e63b2e',.85);
    s+=pier(i,j,6.2)+pier(i+2,j+2.2,4.6);
    // skib ved kajen
    const sk=(a,b,c)=>{const z=-.25;return pg([[a,b,z],[a+3,b,z],[a+3.5,b+.45,z+.5],[a+3,b+.9,z],[a,b+.9,z]].map(p=>p),shade(c,-.3))+box(a+.1,b+.05,2.8,.8,.5,c,z)+box(a+.5,b+.2,1,.5,.5,'#fff',z+.5)+box(a+.8,b+.35,.25,.25,.45,'#e63b2e',z+1)};
    s+=sk(i+1.8,j+.85,'#e63b2e');const [rx,ry]=P(i+2.75,j+1.3,1.4);s+=puff(rx,ry,.8);
    return {s,w:6.4,d:3,h:1,i0:i-2.6,j0:j-2.6,w0:9,d0:5.6,top:P(i+1,j-.2,3.6),dybde:i+j+3}},
  fyr(i,j){let s='';const c=['#e63b2e','#fff','#e63b2e','#fff'];c.forEach((q,k)=>s+=box(i+k*.05,j+k*.05,.9-k*.1,.9-k*.1,.75,q,k*.75));
    s+=box(i+.1,j+.1,.7,.7,.12,'#3a3f55',3)+box(i+.25,j+.25,.4,.4,.45,'#ffe680',3.12)+pyr(i+.15,j+.15,.6,.6,3.57,.45,'#e63b2e');
    const [x,y]=P(i+.45,j+.45,3.35);s+=`<g transform="translate(${f(x)},${f(y)})"><g class="spin"><path d="M0 0 L150 -26 L150 26Z" fill="#fff6c2" opacity=".5"/></g></g>`;
    return {s,w:.9,d:.9,h:3.6,top:P(i+.45,j+.45,4.9)}},
  strand(i,j){let s='';const par=(a,b,c)=>{const [x,y]=P(a,b);return `<line x1="${f(x)}" y1="${f(y)}" x2="${f(x)}" y2="${f(y-34)}" stroke="#fff" stroke-width="3"/><path d="M${f(x-24)} ${f(y-30)} Q${f(x)} ${f(y-62)} ${f(x+24)} ${f(y-30)}Z" fill="${c}"/><path d="M${f(x-8)} ${f(y-30)} Q${f(x)} ${f(y-62)} ${f(x+8)} ${f(y-30)}Z" fill="#fff"/><rect x="${f(x+6)}" y="${f(y-4)}" width="22" height="9" rx="2" fill="${c}" transform="skewX(-30)" opacity="0"/>`};
    s+=par(i+.4,j+.6,'#e63b2e')+par(i+2,j+.2,'#3da9fc')+par(i+3.4,j+1,'#ffb703');
    s+=box(i+1,j+1.3,.5,.5,.3,'#e9cf8a')+box(i+1.1,j+1.4,.3,.3,.3,'#e9cf8a',.3)+vimpel(i+1.25,j+1.55,.6,'#e63b2e',.35);
    const [bx,by]=P(i+2.7,j+1.7);s+=`<circle cx="${f(bx)}" cy="${f(by-8)}" r="9" fill="#fff"/><path d="M${f(bx-9)} ${f(by-8)} a9 9 0 0 1 9 -9 v9z" fill="#e63b2e"/><path d="M${f(bx)} ${f(by-8)} h9 a9 9 0 0 1 -9 9z" fill="#3da9fc"/>`;
    return {s,w:3.8,d:2.2,h:.8,top:P(i+1.9,j+1,2.1)}},
  oe(i,j){let s='';const palme=(a,b)=>{const [x,y]=P(a,b);let q=`<path d="M${f(x)} ${f(y)} q8 -30 2 -52" stroke="#a9785a" stroke-width="7" fill="none" stroke-linecap="round"/>`;for(let k=0;k<5;k++)q+=`<path d="M${f(x+2)} ${f(y-52)} q${-34+k*17} -22 ${-44+k*22} ${4-Math.abs(k-2)*-4}" stroke="#2e9e4f" stroke-width="8" fill="none" stroke-linecap="round"/>`;return q};
    s+=palme(i+.4,j+.8)+box(i+1.2,j+.6,1.1,.9,.7,'#e9cf8a')+pyr(i+1.05,j+.45,1.4,1.2,.7,.8,'#c9a36a')+wL(i+1.2,j+.6,.9,.35,0,.4,.5,'#7a4b2a')+palme(i+2.9,j+1.2);
    return {s,w:3,d:2,h:1.4,top:P(i+1.7,j+1,2.7)}},
  skib(i,j){const z=-.2,c='#6b4a2f';let s=pg([[i,j,z],[i+3,j,z],[i+3.7,j+.5,z+.8],[i+3,j+1,z],[i,j+1,z]],shade(c,-.3))+box(i,j,3,1,.7,c,z)+box(i,j,.7,1,.45,shade(c,.1),z+.7);
    const [mx,my]=P(i+1.7,j+.5,.5),[nx,ny]=P(i+2.6,j+.5,.5);
    s+=`<line x1="${f(mx)}" y1="${f(my)}" x2="${f(mx)}" y2="${f(my-120)}" stroke="#3a2a20" stroke-width="5"/><path class="vaj" d="M${f(mx-36)} ${f(my-104)} Q${f(mx)} ${f(my-94)} ${f(mx+36)} ${f(my-104)} L${f(mx+40)} ${f(my-44)} Q${f(mx)} ${f(my-30)} ${f(mx-40)} ${f(my-44)}Z" fill="#fff"/>`;
    s+=`<line x1="${f(nx)}" y1="${f(ny)}" x2="${f(nx)}" y2="${f(ny-84)}" stroke="#3a2a20" stroke-width="4"/><path d="M${f(nx-24)} ${f(ny-74)} Q${f(nx)} ${f(ny-66)} ${f(nx+24)} ${f(ny-74)} L${f(nx+27)} ${f(ny-34)} Q${f(nx)} ${f(ny-24)} ${f(nx-27)} ${f(ny-34)}Z" fill="#fff"/><polygon points="${f(mx)},${f(my-120)} ${f(mx+22)},${f(my-113)} ${f(mx)},${f(my-106)}" fill="#222"/>`;
    return {s,vug:true,w:3.7,d:1,h:2.6,top:P(i+1.8,j+.5,4.4)}},
};


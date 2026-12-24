/* Tegnemotor til kortets ting: isometriske kasser, tage og vinduer som SVG. Bruges kun af tegneværktøjet (tools/kort). */
'use strict';
const {T,C,P}=StjaerVerden;
let rnd=7;const R=()=>(rnd=rnd*16807%2147483647)/2147483647;
const f=n=>n.toFixed(1);
const hx=h=>h.length===4?[1,2,3].map(k=>parseInt(h[k]+h[k],16)):[1,3,5].map(k=>parseInt(h.slice(k,k+2),16));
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

namespace Ancaria.Kern.Karte
{
    static class HandySeite
    {
        public const string Html = """
<!doctype html>
<html lang="de"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1,maximum-scale=1,viewport-fit=cover">
<meta name="theme-color" content="#061719"><meta name="mobile-web-app-capable" content="yes"><meta name="apple-mobile-web-app-capable" content="yes">
<title>Ancaria</title><link rel="icon" href="data:,">
<style>
:root{color-scheme:dark;--grund:#061719;--flaeche:#0c2629;--tief:#03100f;--linie:#23514f;--schrift:#e9f1ec;--leise:#a3c1bb;--tuerkis:#3fd0c0;--rot:#d9452f;--gold:#e9c27a}
*{box-sizing:border-box;-webkit-tap-highlight-color:transparent}
html,body{margin:0;height:100%;overflow:hidden;background:var(--grund);color:var(--schrift);font:15px/1.35 system-ui,"Segoe UI",Roboto,sans-serif;overscroll-behavior:none;-webkit-user-select:none;user-select:none}
canvas{position:fixed;inset:0;width:100%;height:100%;touch-action:none}
button{font:inherit;color:inherit;background:none;border:0;padding:0;cursor:pointer}
button:focus-visible{outline:2px solid #fff;outline-offset:2px}
.glas{background:rgba(6,23,25,.93);border:1px solid var(--linie);box-shadow:0 4px 18px rgba(0,0,0,.45)}
#oben{position:fixed;left:10px;right:10px;top:calc(10px + env(safe-area-inset-top));border-radius:12px;padding:10px 12px;display:flex;gap:11px;align-items:center;max-width:520px;margin:0 auto}
#stufe{flex:none;width:46px;height:46px;border-radius:50%;border:2px solid var(--gold);background:var(--tief);display:flex;align-items:center;justify-content:center;font:700 17px Palatino,"Palatino Linotype",Georgia,serif;color:var(--gold)}
#wer{flex:1;min-width:0}
#name{font:600 19px/1.15 Palatino,"Palatino Linotype",Georgia,serif;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
#wo{color:var(--leise);font-size:13.5px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
#uhr{flex:none;align-self:flex-start;font-size:13.5px;color:var(--leise);font-variant-numeric:tabular-nums}
#balken{position:relative;height:15px;margin-top:5px;border-radius:4px;background:var(--tief);border:1px solid var(--linie);overflow:hidden}
#voll{position:absolute;inset:0;transform-origin:left;background:linear-gradient(#e4573f,#a92a18);transition:transform .25s}
#zahl{position:absolute;inset:0;font-size:11px;line-height:13px;text-align:center;font-variant-numeric:tabular-nums;text-shadow:0 1px 2px #000}
body.schwach #balken{border-color:#fff;animation:blink .8s infinite alternate}@keyframes blink{to{box-shadow:0 0 0 2px var(--rot)}}
#hinweis{position:fixed;left:10px;right:10px;top:calc(96px + env(safe-area-inset-top));margin:0 auto;max-width:520px;border-radius:12px;padding:12px 14px;border-color:var(--gold);z-index:3}
body.ohne #oben{display:none}body.ohne #hinweis{top:calc(10px + env(safe-area-inset-top))}
#hinweis b{display:block;font:600 17px Palatino,"Palatino Linotype",Georgia,serif;color:var(--gold);margin-bottom:2px}
#rechts{position:fixed;right:10px;bottom:calc(76px + env(safe-area-inset-bottom));display:flex;flex-direction:column;gap:9px}
#rechts button{width:48px;height:48px;border-radius:12px;display:flex;align-items:center;justify-content:center}
#rechts svg{width:24px;height:24px;fill:none;stroke:currentColor;stroke-width:2;stroke-linecap:round;stroke-linejoin:round}
#folge.an{background:#0f4d49;border-color:var(--tuerkis);color:#fff}
#held{position:fixed;left:0;top:0;width:0;height:0;pointer-events:none;display:none}
#held i{position:absolute;left:-11px;top:-11px;width:22px;height:22px;border-radius:50%;background:var(--tuerkis);opacity:.55;animation:puls 2s infinite}
@keyframes puls{0%{transform:scale(.7);opacity:.6}100%{transform:scale(2.5);opacity:0}}
@media (prefers-reduced-motion:reduce){#held i{animation:none}body.schwach #balken{animation:none}}
#held svg{position:absolute;left:-15px;top:-15px;width:30px;height:30px;filter:drop-shadow(0 1px 2px #000)}
#info{position:fixed;left:10px;right:68px;bottom:calc(76px + env(safe-area-inset-bottom));border-radius:12px;padding:9px 12px;max-width:400px}
#info b{display:block;font:600 16px Palatino,"Palatino Linotype",Georgia,serif}#info span{color:var(--leise);font-size:13.5px}
#blatt{position:fixed;left:0;right:0;bottom:0;border-radius:16px 16px 0 0;border-width:1px 0 0;max-width:620px;margin:0 auto;padding-bottom:env(safe-area-inset-bottom);z-index:4;background:#071a1c}
#reiter{display:flex;height:62px;align-items:stretch}
#reiter button{flex:1;position:relative;font-size:14.5px;color:var(--leise)}
#reiter button.an{color:#fff}#reiter button.an:after{content:"";position:absolute;left:18%;right:18%;bottom:8px;height:3px;border-radius:2px;background:var(--tuerkis)}
#reiter small{display:inline-block;min-width:20px;margin-left:5px;padding:0 5px;border-radius:9px;background:var(--linie);color:#fff;font-size:12px}
#liste{height:0;overflow-y:auto;-webkit-overflow-scrolling:touch;overscroll-behavior:contain;transition:height .2s}
#blatt.auf #liste{height:46vh;border-top:1px solid var(--linie)}
.z{display:flex;width:100%;align-items:center;gap:11px;padding:11px 16px;border-bottom:1px solid rgba(35,81,79,.55);text-align:left;min-height:54px}
.z .t{flex:1;min-width:0}.z .t b{display:block;font-weight:500;font-size:15.5px}.z .t span{color:var(--leise);font-size:13px}.z .w{color:var(--leise);font-size:13px;font-variant-numeric:tabular-nums;white-space:nowrap}
.z.an{background:#0f3a3a}.z svg{flex:none;width:22px;height:22px}
.leer{padding:18px 16px;color:var(--leise)}
.schalter{flex:none;width:46px;height:27px;border-radius:14px;border:1px solid var(--linie);background:var(--tief);position:relative}.schalter:after{content:"";position:absolute;left:3px;top:3px;width:19px;height:19px;border-radius:50%;background:var(--leise);transition:left .15s}
.z[aria-checked=true] .schalter{background:#12645d;border-color:var(--tuerkis)}.z[aria-checked=true] .schalter:after{left:22px;background:#fff}
[hidden]{display:none!important}
</style></head><body class="ohne">
<canvas id="k"></canvas>
<div id="held"><i></i><svg viewBox="-15 -15 30 30"><g id="pfeil"><path d="M0-12 9 9 0 4-9 9Z" fill="#3fd0c0" stroke="#fff" stroke-width="2" stroke-linejoin="round"/></g></svg></div>
<div id="oben" class="glas"><div id="stufe"></div><div id="wer"><div id="name"></div><div id="wo"></div><div id="balken"><div id="voll"></div><div id="zahl"></div></div></div><div id="uhr"></div></div>
<div id="hinweis" class="glas" role="status" hidden></div>
<div id="info" class="glas" hidden></div>
<div id="rechts">
<button id="wechsel" class="glas"><svg viewBox="0 0 24 24"><path d="M12 3 2.5 8 12 13l9.5-5zM2.5 12.5l9.5 5 9.5-5M2.5 16.5l9.5 5 9.5-5"/></svg></button>
<button id="plus" class="glas"><svg viewBox="0 0 24 24"><path d="M12 5v14M5 12h14"/></svg></button>
<button id="minus" class="glas"><svg viewBox="0 0 24 24"><path d="M5 12h14"/></svg></button>
<button id="folge" class="glas"><svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="6"/><path d="M12 2v4M12 18v4M2 12h4M18 12h4"/></svg></button>
</div>
<div id="blatt" class="glas"><div id="reiter"></div><div id="liste"></div></div>
<script>
'use strict';
const vorgabe={orte:true,portale:true,haendler:true,eingaenge:true,weg:true,k:0,s:(navigator.language||'').toLowerCase().startsWith('de')?'de':'en'};
let ein=vorgabe; try{ein={...vorgabe,...JSON.parse(localStorage.getItem('ancaria')||'{}')}}catch(e){}
const merke=()=>{try{localStorage.setItem('ancaria',JSON.stringify(ein))}catch(e){}};
const de=ein.s=='de';
const X=(a,b)=>de?a:b, $=i=>document.getElementById(i);
document.documentElement.lang=de?'de':'en';
const cv=$('k'), g=cv.getContext('2d');
let W=0,H=0,D=1, F=null, stand={spiel:false}, platz=null, held=null, weg=[], blick=0;
let sicht={k:0,x:0,y:0,z:.2}, folge=true, dreck=true, reiter=null, wahl=null, tot=false, letztes=Date.now(), leitung=null, verbunden=false;
const B=()=>F.karten[sicht.k];
const px=(b,x,y)=>[b.kx*(x-y)+b.ox, b.ky*(x+y)+b.oy];
const zurueck=(b,u,v)=>{const s=(u-b.ox)/b.kx,t=(v-b.oy)/b.ky;return[(s+t)/2,(t-s)/2]};
const mitte=()=>{const o=document.body.classList.contains('ohne')?0:90,u=$('blatt').offsetHeight;return[W/2,(o+H-u)/2]};
const bild=(x,y)=>{const[u,v]=px(B(),x,y),[mx,my]=mitte();return[(u-sicht.x)*sicht.z+mx,(v-sicht.y)*sicht.z+my]};
const zmin=()=>B().id=='spiel'?W/24000:Math.min(W/B().w,H/B().h)*.95, zmax=()=>B().id=='spiel'?1.4:2.6;
const weite=(p)=>held?Math.round(Math.hypot(p.x-held.x,p.y-held.y)):null;
const schritte=n=>n==null?'':n.toLocaleString(de?'de':'en')+X(' Schritte',' steps');

/* ---- Kartenstuecke ---- */
const stuecke=new Map(); let uhr=0;
function stueck(k,l,x,y,laden){
  const s=k+'/'+l+'/'+x+'/'+y; let e=stuecke.get(s);
  if(!e&&laden&&!tot){e={b:new Image(),da:false};stuecke.set(s,e);e.b.onload=()=>{e.da=true;dreck=true};e.b.onerror=()=>setTimeout(()=>{stuecke.delete(s);dreck=true},3000);e.b.src='karte/'+s+'.jpg'}
  if(e)e.t=++uhr; return e&&e.da?e.b:null}
function aufraeumen(){if(stuecke.size<160)return;[...stuecke].sort((a,b)=>a[1].t-b[1].t).slice(0,60).forEach(([s,e])=>{if(e.da)stuecke.delete(s)})}
function zeichneKarte(){
  const b=B(),K=F.stueck,[mx,my]=mitte(),l0=Math.max(0,Math.min(b.n-1,Math.floor(Math.log2(1/(sicht.z*Math.min(D,2)))+.35)));
  for(let l=b.n-1;l>=l0;l--){
    const s=K*2**l, x0=Math.max(0,Math.floor((sicht.x-mx/sicht.z)/s)), y0=Math.max(0,Math.floor((sicht.y-my/sicht.z)/s));
    const x1=Math.min(Math.ceil(b.w/s)-1,Math.floor((sicht.x+(W-mx)/sicht.z)/s)), y1=Math.min(Math.ceil(b.h/s)-1,Math.floor((sicht.y+(H-my)/sicht.z)/s));
    for(let y=y0;y<=y1;y++)for(let x=x0;x<=x1;x++){
      const i=stueck(b.id,l,x,y,l==l0||l==b.n-1); if(!i)continue;
      const p=v=>Math.round(((v-sicht.x)*sicht.z+mx)*D), q=v=>Math.round(((v-sicht.y)*sicht.z+my)*D);
      g.drawImage(i,p(x*s),q(y*s),p((x+1)*s)-p(x*s),q((y+1)*s)-q(y*s))}
  }
  aufraeumen()}

/* ---- Zeichen auf der Karte ---- */
const ARTEN=[[X('Händler','Merchant'),'#e9c27a','H'],[X('Schmied','Smith'),'#c9d3d6',X('S','S')],[X('Kampfkunst-Lehrer','Combo master'),'#e58a6b','K'],[X('Pferdehändler','Horse trader'),'#b7a1e0','P']];
let ziele=[];
function portalAn(p){return p.a==1?true:p.b>=0&&stand.portale!=null?(stand.portale>>p.b&1)==1:null}
function zeichneZeichen(){
  ziele=[]; const gross=sicht.z*B().kx, drin=(x,y)=>x>-30&&y>-30&&x<W+30&&y<H+30;
  g.setTransform(D,0,0,D,0,0); g.lineJoin='round'; g.textAlign='center'; g.textBaseline='middle';
  if(ein.weg&&weg.length>1){g.beginPath();let neu=true;for(const p of weg){if(!p){neu=true;continue}const[x,y]=bild(p[0],p[1]);neu?g.moveTo(x,y):g.lineTo(x,y);neu=false}g.strokeStyle='rgba(3,16,15,.55)';g.lineWidth=5;g.stroke();g.strokeStyle='#3fd0c0';g.lineWidth=2.2;g.stroke()}
  if(ein.eingaenge&&gross>.55)for(const[ex,ey]of F.eingaenge){const[x,y]=bild(ex,ey);if(!drin(x,y))continue;g.beginPath();g.moveTo(x-7,y+7);g.lineTo(x-7,y-1);g.arc(x,y-1,7,Math.PI,0);g.lineTo(x+7,y+7);g.closePath();g.fillStyle='#03100f';g.fill();g.strokeStyle='#d8c7a4';g.lineWidth=1.8;g.stroke();ziele.push([x,y,{x:ex,y:ey,n:X('Eingang','Entrance'),u:X('Tür, Treppe oder Höhle','door, stairs or cave')}])}
  if(ein.haendler&&gross>.55)for(const p of F.haendler){const[x,y]=bild(p.x,p.y);if(!drin(x,y))continue;const a=ARTEN[p.a];g.beginPath();g.arc(x,y,9,0,7);g.fillStyle='#03100f';g.fill();g.strokeStyle=a[1];g.lineWidth=1.8;g.stroke();g.fillStyle=a[1];g.font='700 11px system-ui,sans-serif';g.fillText(a[2],x,y+.5);ziele.push([x,y,{...p,n:a[0],u:''}])}
  if(ein.portale)for(const p of F.portale){const[x,y]=bild(p.x,p.y);if(!drin(x,y))continue;const an=portalAn(p),r=gross>.3?9:6;g.beginPath();g.arc(x,y,r,0,7);g.fillStyle=an?'#12645d':'#03100f';g.fill();g.lineWidth=2.4;g.strokeStyle=an?'#7af0e2':'#8fa5a1';g.stroke();if(an){g.beginPath();g.arc(x,y,r*.4,0,7);g.fillStyle='#d9fffa';g.fill()}ziele.push([x,y,{...p,n:portalName(p),u:portalText(p)}])}
  const belegt=[];
  if(wahl)for(const p of wahl.p){const[x,y]=bild(p.x,p.y);if(!drin(x,y))continue;g.save();g.translate(x,y);g.rotate(Math.PI/4);g.fillStyle='#e9c27a';g.strokeStyle='#3a1a08';g.lineWidth=2;g.beginPath();g.rect(-6.5,-6.5,13,13);g.fill();g.stroke();g.restore();ziele.push([x,y,{...p,n:wahl.n,u:wahl.u}])}
  if(ein.orte){g.font='600 '+(gross>.4?15:13)+'px Palatino,"Palatino Linotype",Georgia,serif';for(const p of F.orte){const[x,y]=bild(p.x,p.y);if(!drin(x,y))continue;const w=g.measureText(p.n).width/2+5,r=[x-w,y-22,x+w,y-2];if(belegt.some(q=>r[0]<q[2]&&r[2]>q[0]&&r[1]<q[3]&&r[3]>q[1]))continue;belegt.push(r);g.strokeStyle='rgba(3,16,15,.92)';g.lineWidth=4;g.strokeText(p.n,x,y-12);g.fillStyle='#fff3d6';g.fillText(p.n,x,y-12);ziele.push([x,y-12,{...p,u:X('Ort','Place')}])}}
}
function portalName(p){return p.a==1?X('Tor bei ','Gate near ')+(p.n||'?'):p.n?'Portal '+p.n:X('Portal ohne Namen','Portal without a name')}
function portalText(p){const a=portalAn(p);return p.a==1?X('führt zum zweiten Tor','leads to the second gate'):a==null?X('Stand unbekannt','State unknown'):a?X('freigeschaltet','unlocked'):X('noch nicht freigeschaltet','not unlocked yet')}

/* ---- Bild ---- */
function groesse(){D=Math.min(3,devicePixelRatio||1);W=innerWidth;H=innerHeight;cv.width=Math.round(W*D);cv.height=Math.round(H*D);dreck=true}
let gleit=null;
function bild_malen(t){
  requestAnimationFrame(bild_malen); if(!F)return;
  if(gleit){const a=Math.min(1,(t-gleit.t)/gleit.d);held.x=gleit.x+(gleit.zx-gleit.x)*a;held.y=gleit.y+(gleit.zy-gleit.y)*a;if(a==1)gleit=null;dreck=true}
  if(folge&&held){const[u,v]=px(B(),held.x,held.y);if(Math.abs(u-sicht.x)+Math.abs(v-sicht.y)>.01){sicht.x=u;sicht.y=v;dreck=true}}
  if(!dreck)return; dreck=false;
  g.setTransform(1,0,0,1,0,0);g.fillStyle='#061719';g.fillRect(0,0,cv.width,cv.height);g.imageSmoothingQuality='high';
  zeichneKarte();zeichneZeichen();
  const h=$('held');h.style.display=held?'block':'none';if(held){const[x,y]=bild(held.x,held.y);h.style.transform='translate('+x+'px,'+y+'px)';$('pfeil').setAttribute('transform','rotate('+blick+')')}
}
function klemme(){const b=B();sicht.z=Math.max(zmin(),Math.min(zmax(),sicht.z));sicht.x=Math.max(0,Math.min(b.w,sicht.x));sicht.y=Math.max(0,Math.min(b.h,sicht.y));dreck=true}
function zoome(f,x,y){const[mx,my]=folge?mitte():[x??W/2,y??H/2],[ax,ay]=mitte(),z=sicht.z;let n=Math.max(zmin(),Math.min(zmax(),z*f));sicht.x+=(mx-ax)*(1/z-1/n);sicht.y+=(my-ay)*(1/z-1/n);sicht.z=n;klemme()}
function setFolge(an){folge=an;$('folge').classList.toggle('an',an);if(an&&held&&sicht.z*B().kx<.45){sicht.z=1/B().kx;klemme()}dreck=true}
function zuKarte(k){if(k==sicht.k)return;const a=B(),[x,y]=zurueck(a,sicht.x,sicht.y),z=sicht.z*a.kx;sicht.k=k;const b=B(),[u,v]=px(b,x,y);sicht.x=u;sicht.y=v;sicht.z=z/b.kx;ein.k=k;merke();klemme();zeigeHinweis()}
function zeige(p){setFolge(false);const m=p.map(q=>px(B(),q.x,q.y)),xs=m.map(q=>q[0]),ys=m.map(q=>q[1]),a=Math.min(...xs),b=Math.max(...xs),c=Math.min(...ys),d=Math.max(...ys);
  sicht.x=(a+b)/2;sicht.y=(c+d)/2;const h=H-90-$('blatt').offsetHeight;sicht.z=Math.min(1/B().kx,(W-110)/Math.max(1,b-a),(h-90)/Math.max(1,d-c));klemme()}

/* ---- Finger und Maus ---- */
const finger=new Map(); let start=null, schieb=false, tippt=0;
cv.addEventListener('pointerdown',e=>{cv.setPointerCapture(e.pointerId);finger.set(e.pointerId,[e.clientX,e.clientY]);if(finger.size==1){start=[e.clientX,e.clientY];schieb=false}});
cv.addEventListener('pointermove',e=>{const v=finger.get(e.pointerId);if(!v||!F)return;const n=[e.clientX,e.clientY];
  if(finger.size==1){if(!schieb&&Math.hypot(n[0]-start[0],n[1]-start[1])<8)return;if(!schieb){schieb=true;setFolge(false);v[0]=start[0];v[1]=start[1]}sicht.x-=(n[0]-v[0])/sicht.z;sicht.y-=(n[1]-v[1])/sicht.z;klemme()}
  else if(finger.size==2){schieb=true;const o=[...finger].find(q=>q[0]!=e.pointerId)[1],alt=Math.hypot(v[0]-o[0],v[1]-o[1]),neu=Math.hypot(n[0]-o[0],n[1]-o[1]);if(!folge){sicht.x-=(n[0]-v[0])/2/sicht.z;sicht.y-=(n[1]-v[1])/2/sicht.z}if(alt>8)zoome(neu/alt,(n[0]+o[0])/2,(n[1]+o[1])/2)}
  finger.set(e.pointerId,n)});
function los(e){if(!finger.delete(e.pointerId))return;if(finger.size==0&&!schieb&&e.type=='pointerup'&&F){const t=Date.now();if(t-tippt<300){zoome(2,e.clientX,e.clientY);tippt=0}else{tippt=t;tippe(e.clientX,e.clientY)}}}
cv.addEventListener('pointerup',los);cv.addEventListener('pointercancel',los);
cv.addEventListener('wheel',e=>{e.preventDefault();if(F)zoome(Math.exp(-e.deltaY*.0015),e.clientX,e.clientY)},{passive:false});
function tippe(x,y){let b=null,w=26;for(const z of ziele){const d=Math.hypot(z[0]-x,z[1]-y);if(d<w){w=d;b=z[2]}}zeigeInfo(b)}
let infoP=null;
function zeigeInfo(p){infoP=p;const i=$('info');i.hidden=!p;if(!p)return;const w=weite(p);i.replaceChildren(el('b',p.n),el('span',[p.u,schritte(w)].filter(Boolean).join(' · ')))}
$('info').onclick=()=>zeigeInfo(null);

/* ---- Liste unten ---- */
function el(t,x,k){const e=document.createElement(t);if(x!=null)e.textContent=x;if(k)e.className=k;return e}
const R=[['auftraege',X('Aufträge','Quests')],['portale',X('Portale','Portals')],['orte',X('Orte','Places')],['anzeige',X('Anzeige','View')]];
for(const[r,n]of R){const b=el('button',n);b.id='r-'+r;if(r=='auftraege'){const z=el('small','0');z.id='zahl-a';z.hidden=true;b.append(z)}b.onclick=()=>{reiter=reiter==r?null:r;zeigeListe(true)};$('reiter').append(b)}
function zeile(titel,unter,rechts,an,tun,zeichen){const b=el('button',null,'z'+(an?' an':''));if(zeichen)b.innerHTML=zeichen;const t=el('span',null,'t');t.append(el('b',titel));if(unter)t.append(el('span',unter));b.append(t);if(rechts)b.append(el('span',rechts,'w'));b.onclick=tun;return b}
const ring=an=>'<svg viewBox="0 0 22 22"><circle cx="11" cy="11" r="8" fill="'+(an?'#12645d':'#03100f')+'" stroke="'+(an?'#7af0e2':'#8fa5a1')+'" stroke-width="2.4"/>'+(an?'<circle cx="11" cy="11" r="3" fill="#d9fffa"/>':'')+'</svg>';
function zeigeListe(neu){
  if(!F)return; const l=$('liste'), oben=l.scrollTop; $('blatt').classList.toggle('auf',!!reiter);
  for(const[r]of R)$('r-'+r).classList.toggle('an',r==reiter);
  if(neu){dreck=true;setTimeout(()=>dreck=true,220);if(reiter)zeigeInfo(null)}
  $('info').style.bottom=$('rechts').style.bottom=reiter?'calc(46vh + 76px + env(safe-area-inset-bottom))':'';
  $('plus').hidden=$('minus').hidden=!!reiter;
  if(!reiter)return; const k=[], nah=a=>[...a].sort((p,q)=>(weite(p)??0)-(weite(q)??0));
  if(reiter=='auftraege'){const a=stand.auftraege||[];
    if(!a.length)k.push(el('div',stand.held&&stand.aus?X('Der Mod schickt keine Aufträge. Im Spiel: F11, Handykarte, Laufende Aufträge mitschicken.','The mod sends no quests. In the game: F11, Phone map, Send running quests.'):stand.held?X('Gerade läuft kein Auftrag.','No quest is running right now.'):X('Hier stehen deine laufenden Aufträge, sobald ein Held im Spiel ist.','Your running quests appear here once a hero is in the game.'),'leer'));
    for(const q of a){const n=q.p.length;k.push(zeile(q.t,n?n+(n==1?X(' Stelle auf der Karte',' spot on the map'):X(' Stellen auf der Karte',' spots on the map')):X('keine Stelle bekannt','no known spot'),'',wahl&&wahl.id==q.id,()=>{if(wahl&&wahl.id==q.id||!n){wahl=null}else{wahl={id:q.id,n:q.t,u:X('Stelle dieses Auftrags','Spot of this quest'),p:q.p.map(p=>({x:p[0],y:p[1]}))};zeige(wahl.p)}zeigeListe();dreck=true}))}
    if(a.some(q=>q.p.length))k.push(el('div',X('Die Stellen stammen aus den Spieldateien. Manche werden erst später wichtig oder sind schon erledigt.','The spots come from the game files. Some only matter later or are already done.'),'leer'))}
  if(reiter=='portale')for(const p of nah(F.portale))k.push(zeile(p.a==1||!p.n?portalName(p):p.n,portalText(p),schritte(weite(p)),false,()=>{zeige([p]);zeigeListe()},ring(portalAn(p))));
  if(reiter=='orte')for(const p of nah(F.orte))k.push(zeile(p.n,'',schritte(weite(p)),false,()=>{zeige([p]);zeigeListe()}));
  if(reiter=='anzeige')for(const[s,n,u]of[['orte',X('Ortsnamen','Place names')],['portale',X('Portale','Portals')],['haendler',X('Händler und Schmiede','Merchants and smiths'),X('erst sichtbar, wenn du näher heranzoomst','only visible when you zoom in')],['eingaenge',X('Eingänge','Entrances'),X('Türen, Treppen und Höhlen; sichtbar, wenn du näher heranzoomst','doors, stairs and caves; visible when you zoom in')],['weg',X('Mein Weg','My path'),X('Linie, wo du seit dem Öffnen warst','line where you have been since opening')]]){const z=zeile(n,u,'',false,()=>{ein[s]=!ein[s];merke();dreck=true;zeigeListe()});z.setAttribute('role','switch');z.setAttribute('aria-checked',!!ein[s]);z.append(el('span',null,'schalter'));k.push(z)}
  if(reiter=='anzeige')k.push(zeile(de?'English':'Deutsch',X('Diese Seite auf Englisch zeigen','Show this page in German'),'',false,()=>{ein.s=de?'en':'de';merke();location.reload()}));
  l.replaceChildren(...k); l.scrollTop=neu?0:oben}

/* ---- Kopf und Hinweise ---- */
function zeigeKopf(){
  const da=verbunden&&stand.held; document.body.classList.toggle('ohne',!da);
  if(da){$('stufe').textContent=stand.stufe;$('name').textContent=stand.held;$('uhr').textContent=stand.zeit||'';
    let o=null;if(held&&F)for(const p of F.orte){const w=weite(p);if(w<130&&(!o||w<o[0]))o=[w,p.n]}
    const t=[o&&o[1]!=stand.region?o[1]:null,stand.region,platz&&platz.e?X('Ebene ','Layer ')+platz.e:null].filter(Boolean).join(' · ');$('wo').textContent=t}
  if(platz&&platz.m>0){const a=Math.max(0,Math.min(1,platz.l/platz.m)),n=v=>v.toLocaleString(de?'de':'en');$('voll').style.transform='scaleX('+a+')';$('zahl').textContent=platz.l>0?n(platz.l)+' / '+n(platz.m):X('gefallen','fallen');document.body.classList.toggle('schwach',a>0&&a<.3)}
  const z=$('zahl-a'),n=(stand.auftraege||[]).length;z.hidden=!n;z.textContent=n;
  zeigeHinweis()}
function zeigeHinweis(){
  let t=null;
  if(tot)t=[X('Diese Adresse gilt nicht mehr','This address is no longer valid'),X('Die Handykarte wurde neu gestartet. Scanne den neuen Code am PC.','The phone map was restarted. Scan the new code on the PC.')];
  else if(!verbunden)t=[X('Keine Verbindung zum PC','No connection to the PC'),X('Ist die Handykarte am PC noch an? Dein Handy muss im selben WLAN sein. Ich versuche es weiter.','Is the phone map still on? Your phone must be in the same Wi-Fi. I keep trying.')];
  else if(!stand.spiel)t=[X('Warte auf das Spiel','Waiting for the game'),X('Starte Sacred mit dem Mod „Handykarte“ und lade einen Spielstand.','Start Sacred with the mod “Phone map” and load a savegame.')];
  else if(!stand.held)t=[X('Das Spiel läuft','The game is running'),X('Lade einen Spielstand, dann erscheint dein Held.','Load a savegame and your hero appears.')];
  else if(F&&held&&B().id=='papier'){const[u,v]=px(B(),held.x,held.y);if(u<0||v<0||u>B().w||v>B().h)t=[X('Hier ist die gezeichnete Karte leer','The drawn map is empty here'),X('Tippe rechts auf den Stapel, dann siehst du die Spielansicht.','Tap the layers button on the right for the game view.')]}
  const h=$('hinweis');h.hidden=!t;if(t)h.replaceChildren(el('b',t[0]),el('span',t[1]))}

/* ---- Verbindung ---- */
function oeffne(){
  if(leitung)leitung.close(); leitung=new EventSource('live'); letztes=Date.now(); const lebt=()=>{letztes=Date.now();if(!verbunden){verbunden=true;zeigeKopf()}};
  leitung.addEventListener('da',lebt);
  leitung.addEventListener('stand',e=>{const s=JSON.parse(e.data);if(!s.held){platz=null;held=null;gleit=null;weg=[];wahl=null;zeigeInfo(null)}stand=s;if(wahl&&!(s.auftraege||[]).some(q=>q.id==wahl.id))wahl=null;dreck=true;lebt();zeigeKopf();if(reiter)zeigeListe()});
  leitung.addEventListener('platz',e=>{const p=JSON.parse(e.data);platz=p;lebt();
    if(!held){held={x:p.x,y:p.y};weg=[[p.x,p.y]];if(folge)setFolge(true)}
    else{const zx=gleit?gleit.zx:held.x,zy=gleit?gleit.zy:held.y,w=Math.hypot(p.x-zx,p.y-zy);
      if(w>60){gleit=null;held={x:p.x,y:p.y};weg.push(null,[p.x,p.y])}
      else if(w>.05){const dx=(p.x-zx)-(p.y-zy),dy=((p.x-zx)+(p.y-zy))*B().ky/B().kx;if(w>.3)blick=Math.atan2(dx,-dy)*180/Math.PI;gleit={t:performance.now(),d:280,x:held.x,y:held.y,zx:p.x,zy:p.y};const l=weg[weg.length-1];if(!l||Math.hypot(l[0]-p.x,l[1]-p.y)>2)weg.push([p.x,p.y]);if(weg.length>4000)weg.splice(0,500)}}
    dreck=true;zeigeKopf();if(infoP)zeigeInfo(infoP)});
  leitung.onerror=()=>{verbunden=false;if(leitung.readyState==2){fetch('daten.json',{method:'HEAD'}).then(r=>{if(r.status==404){tot=true;zeigeKopf()}else setTimeout(oeffne,3000)}).catch(()=>setTimeout(oeffne,3000))}zeigeKopf()}}
setInterval(()=>{if(!tot&&Date.now()-letztes>25000){verbunden=false;zeigeKopf();oeffne()}},5000);
document.addEventListener('visibilitychange',()=>{if(!document.hidden&&!tot&&F&&(!leitung||leitung.readyState==2||Date.now()-letztes>12000))oeffne()});

/* ---- Los ---- */
const an=(i,t,f)=>{$(i).onclick=f;$(i).title=t;$(i).setAttribute('aria-label',t)};
an('folge',X('Beim Helden bleiben','Stay with the hero'),()=>setFolge(!folge));
an('plus',X('Näher heran','Zoom in'),()=>zoome(1.6));an('minus',X('Weiter weg','Zoom out'),()=>zoome(1/1.6));
an('wechsel',X('Andere Karte zeigen','Show the other map'),()=>F&&zuKarte(1-sicht.k));
addEventListener('resize',groesse);
async function los_gehts(){
  groesse();
  try{const r=await fetch('daten.json');if(r.status==404){tot=true;return zeigeKopf()}F=await r.json()}catch(e){zeigeHinweis();return setTimeout(los_gehts,3000)}
  sicht.k=ein.k==1?1:0;const b=B(),s=b.id=='spiel';sicht.x=s?25400:b.w/2;sicht.y=s?9200:b.h/2;sicht.z=s?W/23000:W/b.w;setFolge(true);klemme();zeigeListe();oeffne();requestAnimationFrame(bild_malen)}
los_gehts();
</script></body></html>
""";
    }
}

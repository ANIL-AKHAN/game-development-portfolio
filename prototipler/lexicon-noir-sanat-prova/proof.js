import {initEvidenceInteractions} from './evidence-interactions.js?v=4.0';
import {initRoomInteractions} from './room-interactions.js?v=4.0';
import {initDecorInteractions} from './decor-interactions.js?v=4.1';
const $=id=>document.getElementById(id), W=1774,H=887;
const g=window.gsap, reduced=matchMedia('(prefers-reduced-motion: reduce)');
let ready=false,on=false,chairJob,chainJob,roomModule;
const chainPose={r:0};
let statusTimer;function setStatus(text){clearTimeout(statusTimer);const notice=$('status');notice.textContent=text;notice.style.opacity='1';statusTimer=setTimeout(()=>{notice.style.opacity='0';},2300);}
async function loadVector(name,targetId){
 const response=await fetch(`assets/${name}.svg`);if(!response.ok)throw Error('Vektör eşya yüklenemedi.');
 const doc=new DOMParser().parseFromString(await response.text(),'image/svg+xml');if(doc.querySelector('parsererror'))throw Error('Vektör dosya okunamadı.');
 const root=doc.documentElement,target=$(targetId),idMap=new Map();
 for(const node of root.querySelectorAll('[id]')){const old=node.id,newId=name+'-'+old;idMap.set(old,newId);node.id=newId;}
 for(const node of root.querySelectorAll('*'))for(const attr of [...node.attributes]){let v=attr.value;for(const[old,next]of idMap)v=v.replaceAll(`url(#${old})`,`url(#${next})`);if(v!==attr.value)node.setAttribute(attr.name,v);}
 target.setAttribute('viewBox',root.getAttribute('viewBox'));
 target.append(...[...root.children].map(node=>document.importNode(node,true)));
 return target;
}
async function cacheChair(svg){
 // Kaynak varlık SVG olarak saklanır; hareket sırasında aynı çizimin hazır yüzeyi taşınır.
 const scale=Math.min(4,Math.max(2,devicePixelRatio*2)),width=Math.round(295*scale),height=Math.round(365*scale);
 const copy=svg.cloneNode(true);copy.setAttribute('xmlns','http://www.w3.org/2000/svg');copy.setAttribute('width',width);copy.setAttribute('height',height);copy.removeAttribute('id');
 const url=URL.createObjectURL(new Blob([new XMLSerializer().serializeToString(copy)],{type:'image/svg+xml'}));
 try{const image=new Image();image.src=url;await image.decode();const canvas=document.createElement('canvas');canvas.id='chairCache';canvas.width=width;canvas.height=height;canvas.setAttribute('aria-hidden','true');const ctx=canvas.getContext('2d');if(!ctx)throw Error('Sandalye çizim yüzeyi açılamadı.');ctx.drawImage(image,0,0,width,height);$('chair').append(canvas);svg.remove();$('chair').dataset.renderMode='cached-svg';}finally{URL.revokeObjectURL(url);}
}
function separateChain(svg){
 const ns='http://www.w3.org/2000/svg',defs=svg.querySelector('defs');
 const paint=document.createElementNS(ns,'g');paint.id='lampPaint';for(const node of [...svg.children])if(node!==defs)paint.append(node);defs.append(paint);
 const clip=document.createElementNS(ns,'clipPath');clip.id='chainClip';const rect=document.createElementNS(ns,'rect');for(const[k,v]of Object.entries({x:744,y:480,width:128,height:255}))rect.setAttribute(k,v);clip.append(rect);defs.append(clip);
 const mask=document.createElementNS(ns,'mask');mask.id='lampBodyMask';mask.setAttribute('maskUnits','userSpaceOnUse');mask.setAttribute('x','0');mask.setAttribute('y','0');mask.setAttribute('width','1254');mask.setAttribute('height','1254');
 mask.innerHTML='<rect width="1254" height="1254" fill="white"/><rect x="744" y="480" width="128" height="255" fill="black"/>';defs.append(mask);
 const body=document.createElementNS(ns,'use');body.setAttribute('href','#lampPaint');body.setAttribute('mask','url(#lampBodyMask)');svg.append(body);
 const chain=document.createElementNS(ns,'g');chain.id='chainPart';const clipGroup=document.createElementNS(ns,'g');clipGroup.setAttribute('clip-path','url(#chainClip)');const use=document.createElementNS(ns,'use');use.setAttribute('href','#lampPaint');clipGroup.append(use);chain.append(clipGroup);svg.append(chain);
}
function lamp(){if(!ready)return;on=!on;$('lampButton').textContent=on?'Lambayı kapat':'Lambayı aç';$('lampButton').setAttribute('aria-pressed',String(on));$('lamp').setAttribute('aria-pressed',String(on));
 g.to($('lampLight'),{attr:{opacity:on?1:0},duration:reduced.matches?0:.25,overwrite:true});
 g.to($('lampEmitter'),{attr:{opacity:on?0.88:0},duration:reduced.matches?0:.18,overwrite:true});
 chainJob?.kill();if(!reduced.matches){chainJob=g.timeline({onUpdate:()=>$('chainPart').setAttribute('transform',`rotate(${chainPose.r} 800 480)`)}).to(chainPose,{r:10,duration:.14}).to(chainPose,{r:-5,duration:.18}).to(chainPose,{r:0,duration:.35,ease:'power2.out'});}
 setStatus(on?'Lamba açık · Sandalyeye de dokunabilirsin.':'Lamba kapalı · Işık ve zincir birlikte tepki verir.');
}
function chair(){if(!ready)return;chairJob?.cancel();$('chair').dataset.motion='running';if(!reduced.matches){chairJob=$('chair').animate([{transform:'translate3d(0,0,0) rotate(0deg)',offset:0},{transform:'translate3d(0,-.8px,0) rotate(1.1deg)',offset:.25},{transform:'translate3d(0,0,0) rotate(-.28deg)',offset:.58},{transform:'translate3d(0,0,0) rotate(0deg)',offset:1}],{duration:320,easing:'cubic-bezier(.22,.61,.36,1)',fill:'none'});chairJob.onfinish=()=>{$('chair').dataset.motion='idle';};}else{$('chair').dataset.motion='idle';}
 setStatus('Sandalye yerinde hafifçe esneyip geri oturur.');
}
const camera={x:0,y:0,base:1,z:1};
function draw(){const r=$('viewport').getBoundingClientRect(),s=camera.base*camera.z;camera.x=Math.min(0,Math.max(r.width-W*s,camera.x));camera.y=Math.min(0,Math.max(r.height-H*s,camera.y));$('world').style.transform=`translate3d(${camera.x}px,${camera.y}px,0) scale(${s})`;$('scale').textContent=camera.z.toFixed(1).replace('.0','')+'×';$('minus').disabled=camera.z<=1;$('plus').disabled=camera.z>=2;}
function reset(){g.killTweensOf(camera);const r=$('viewport').getBoundingClientRect();camera.base=Math.max(r.width/W,r.height/H);camera.z=1;camera.x=r.width/2-810*camera.base;camera.y=(r.height-H*camera.base)/2;draw();}
function zoom(value,x,y){const r=$('viewport').getBoundingClientRect();x??=r.width/2;y??=r.height/2;const s=camera.base*camera.z,wx=(x-camera.x)/s,wy=(y-camera.y)/s;camera.z=Math.max(1,Math.min(2,value));camera.x=x-wx*camera.base*camera.z;camera.y=y-wy*camera.base*camera.z;draw();}
function focusProp(id){const frame=$('viewport').getBoundingClientRect(),el=$(id==='lamp'?'lampArt':id),rect=el.getBoundingClientRect();if(rect.left>=frame.left+12&&rect.right<=frame.right-12&&rect.top>=85&&rect.bottom<=frame.bottom-130)return;const points={lamp:[570,415],chair:[920,645],globe:[455,285],clock:[1500,170],curtains:[1090,300],cabinet:[1530,475],drawer:[1530,593],deskBooks:[435,508],sillBooks:[1125,423],teacup:[815,472],pencils:[720,445],ivy:[175,200],windowPlant:[1014,377],floorPlant:[90,685],landscapeFrame:[733,220],portraitFrame:[730,340]},point=points[id]||[810,443];g.to(camera,{x:frame.width/2-point[0]*camera.base*camera.z,y:frame.height*.45-point[1]*camera.base*camera.z,duration:reduced.matches?0:.35,ease:'power2.out',overwrite:true,onUpdate:draw});}
$('plus').onclick=()=>{g.killTweensOf(camera);zoom(camera.z+.2);};$('minus').onclick=()=>{g.killTweensOf(camera);zoom(camera.z-.2);};$('viewReset').onclick=reset;$('lampButton').onclick=()=>{focusProp('lamp');lamp();};$('chairButton').onclick=()=>{focusProp('chair');chair();};
$('moreButton').onclick=()=>{if(ready)$('propMenu').showModal();};$('closePropMenu').onclick=()=>$('propMenu').close();for(const choice of document.querySelectorAll('[data-focus-prop]'))choice.onclick=()=>{const id=choice.dataset.focusProp;$('propMenu').close();focusProp(id);roomModule?.act(id);};
const vp=$('viewport'),pointers=new Map();let gesture=null,multi=false;
function local(e){const r=vp.getBoundingClientRect();return{x:e.clientX-r.left,y:e.clientY-r.top};}
function pair(){const[a,b]=[...pointers.values()];return{x:(a.x+b.x)/2,y:(a.y+b.y)/2,d:Math.max(1,Math.hypot(a.x-b.x,a.y-b.y))};}
vp.addEventListener('pointerdown',e=>{if(e.button!==0)return;g.killTweensOf(camera);vp.setPointerCapture(e.pointerId);const p=local(e);pointers.set(e.pointerId,p);if(pointers.size===1){multi=false;gesture={p,x:camera.x,y:camera.y,moved:false,id:e.target.closest('[data-prop]')?.dataset.prop};}else if(pointers.size===2){multi=true;const q=pair();gesture={q,z:camera.z,wx:(q.x-camera.x)/(camera.base*camera.z),wy:(q.y-camera.y)/(camera.base*camera.z)};}});
vp.addEventListener('pointermove',e=>{if(!pointers.has(e.pointerId)||!gesture)return;const p=local(e);pointers.set(e.pointerId,p);if(pointers.size===2&&gesture.q){const q=pair();camera.z=Math.max(1,Math.min(2,gesture.z*q.d/gesture.q.d));camera.x=q.x-gesture.wx*camera.base*camera.z;camera.y=q.y-gesture.wy*camera.base*camera.z;draw();}else if(gesture.p){const dx=p.x-gesture.p.x,dy=p.y-gesture.p.y;if(Math.hypot(dx,dy)>7)gesture.moved=true;if(gesture.moved){camera.x=gesture.x+dx;camera.y=gesture.y+dy;draw();}}});
function release(e,cancel=false){if(!pointers.has(e.pointerId))return;const active=gesture;pointers.delete(e.pointerId);if(!cancel&&!multi&&!active?.moved){if(active?.id==='lamp')lamp();else if(active?.id==='chair')chair();else if(active?.id)roomModule?.act(active.id);}if(pointers.size){multi=true;const p=[...pointers.values()][0];gesture={p,x:camera.x,y:camera.y,moved:true};}else{gesture=null;multi=false;}}
vp.addEventListener('pointerup',e=>release(e));vp.addEventListener('pointercancel',e=>release(e,true));vp.addEventListener('lostpointercapture',e=>{if(pointers.has(e.pointerId))release(e,true);});
vp.addEventListener('wheel',e=>{e.preventDefault();const p=local(e);zoom(camera.z*Math.exp(-e.deltaY*.0015),p.x,p.y);},{passive:false});
for(const[id,fn]of[['lamp',lamp],['chair',chair]]){$(id).addEventListener('keydown',e=>{if(e.key==='Enter'||e.key===' '){e.preventDefault();fn();}});$(id).addEventListener('click',e=>{if(e.detail===0)fn();});}
document.addEventListener('visibilitychange',()=>g.globalTimeline.paused(document.hidden));
new ResizeObserver(reset).observe(vp);reset();
try{const [lampSvg,chairSvg]=await Promise.all([loadVector('lamba','lampArt'),loadVector('sandalye','chairArt')]);separateChain(lampSvg);await cacheChair(chairSvg);const baseModule=await initRoomInteractions({world:$('world'),status:setStatus,reduced});const decorModule=await initDecorInteractions({world:$('world'),status:setStatus,reduced});const evidenceModule=initEvidenceInteractions({world:$('world'),status:setStatus});roomModule={act(id){baseModule.act(id);decorModule.act(id);evidenceModule.act(id);}};ready=true;$('inventoryButton').disabled=false;$('lampButton').disabled=false;$('chairButton').disabled=false;$('moreButton').disabled=false;setStatus('Eşyalara dokun · Sürükleyerek odayı keşfet');}catch(error){setStatus('Eşyalar yüklenemedi. Sayfayı yenile.');console.error(error);}

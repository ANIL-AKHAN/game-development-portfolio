import {buildScene,registry} from './scene.js';
import {RoomMotion} from './motion.js';
import {decorateScene} from './art-direction.js';
const $ = id => document.getElementById(id);
const W=1774,H=887, saveKey='lexicon-room-demo-v1';
const clues={note:{title:'Katlanmış not',text:'“Pencereyi kapatma. Saat on birde arka kapıda buluşalım.” İmza yok. Notu diğer delillerle karşılaştırmak gerekecek.'},fabric:{title:'Yırtık kumaş',text:'Krem renkli kumaşın kenarında kırmızı bir dikiş var. Bir kıyafetten kopmuş olabilir.'},footprint:{title:'Ayak izi',text:'Çamurlu bir taban izi. Dışarıdan gelen birinin izi olabilir; tek başına kimlik kanıtı değil.'}};
$('world').innerHTML=buildScene();
decorateScene($('world'));
// Dokunma sınırı ayrı ekran koordinatından değil, eşyanın kendi SVG geometrisinden türetilir.
for(const group of $('world').querySelectorAll('[data-id]')){
 const body=group.querySelector(':scope > g'),box=body.getBBox();
 const width=Math.max(64,box.width+8),height=Math.max(64,box.height+8);
 const hit=document.createElementNS('http://www.w3.org/2000/svg','rect');
 for(const [key,value]of Object.entries({x:box.x+box.width/2-width/2,y:box.y+box.height/2-height/2,width,height,fill:'transparent',stroke:'none','pointer-events':'all'}))hit.setAttribute(key,value);
 hit.classList.add('hitShape');hit.dataset.box=JSON.stringify([box.x,box.y,box.width,box.height]);body.prepend(hit);
}
const motion=new RoomMotion($('world'));
let state={found:[],lamp:false,drawer:false,curtain:false,cabinet:false,chest:false}, storageOK=true;
try{const s=JSON.parse(localStorage.getItem(saveKey));if(s&&typeof s==='object'){state.found=[...new Set(Array.isArray(s.found)?s.found:[])].filter(k=>Object.hasOwn(clues,k));for(const k of ['lamp','drawer','curtain','cabinet','chest'])state[k]=s[k]===true;}}catch{}
const camera={x:0,y:0,z:1,base:1}; let ready=false,toastTimer,gesture=null,wasMulti=false;
const pointers=new Map();
function persist(){try{localStorage.setItem(saveKey,JSON.stringify(state));}catch{storageOK=false;}}
function toast(t){$('toast').textContent=t;$('toast').classList.add('visible');clearTimeout(toastTimer);toastTimer=setTimeout(()=>$('toast').classList.remove('visible'),2600);}
function render(){motion.sync(state);$('count').textContent=state.found.length+'/3';$('bagButton').setAttribute('aria-label',`Dosya. ${state.found.length} delil bulundu`);}
function bounds(){const r=$('viewport').getBoundingClientRect();const s=camera.base*camera.z;camera.x=Math.min(0,Math.max(r.width-W*s,camera.x));camera.y=Math.min(0,Math.max(r.height-H*s,camera.y));}
let lastHitScale=0;
function sizeHitTargets(){const scale=camera.base*camera.z;if(scale===lastHitScale)return;lastHitScale=scale;for(const hit of $('world').querySelectorAll('.hitShape')){const[x,y,w,h]=JSON.parse(hit.dataset.box),width=Math.max(w+8,48/scale),height=Math.max(h+8,48/scale);hit.setAttribute('x',x+w/2-width/2);hit.setAttribute('y',y+h/2-height/2);hit.setAttribute('width',width);hit.setAttribute('height',height);}}
function draw(){bounds();sizeHitTargets();$('world').style.transform=`translate(${camera.x}px,${camera.y}px) scale(${camera.base*camera.z})`;$('resetView').textContent=camera.z.toFixed(1).replace('.0','')+'×';$('zoomOut').disabled=camera.z<=1;$('zoomIn').disabled=camera.z>=2.5;const r=$('viewport').getBoundingClientRect(),width=r.width/(W*camera.base*camera.z);$('travelPosition').style.width=(width*100)+'%';$('travelPosition').style.left=(-camera.x/(W*camera.base*camera.z)*100)+'%';}
function resetCamera(){const r=$('viewport').getBoundingClientRect();camera.base=Math.max(r.width/W,r.height/H);camera.z=1;camera.x=r.width/2-775*camera.base;camera.y=(r.height-H*camera.base)/2;draw();}
function zoom(z,cx,cy){const r=$('viewport').getBoundingClientRect();cx??=r.width/2;cy??=r.height/2;const old=camera.base*camera.z,wx=(cx-camera.x)/old,wy=(cy-camera.y)/old;camera.z=Math.max(1,Math.min(2.5,z));camera.x=cx-wx*camera.base*camera.z;camera.y=cy-wy*camera.base*camera.z;draw();$('hint').classList.add('hidden');}
function sheet(tag,title,text,action,fn){$('sheetTag').textContent=tag;$('sheetTitle').textContent=title;$('sheetText').textContent=text;$('sheetContent').replaceChildren();$('sheetAction').hidden=!action;$('sheetAction').textContent=action||'';$('sheetAction').onclick=fn||null;if(!$('sheet').open)$('sheet').showModal();}
function close(){if($('sheet').open)$('sheet').close();}
function interact(id){if($('sheet').open)return;$('hint').classList.add('hidden');motion.trigger(id);if(clues[id]){const found=state.found.includes(id);sheet(found?'DOSYADA KAYITLI':'YENİ BULGU',clues[id].title,clues[id].text,found?'Odaya dön':'Dosyaya ekle',()=>{if(!state.found.includes(id)){state.found.push(id);persist();render();}close();toast(state.found.length===3?'Üç delil dosyada. Odayı keşfetmeye devam edebilirsin.':'Delil dosyaya eklendi.');});return;}
 if(['lamp','drawer','curtain','cabinet','chest'].includes(id)){state[id]=!state[id];persist();render();const names={lamp:'Lamba',drawer:'Çekmece',curtain:'Perde',cabinet:'Dolap',chest:'Sandık'};toast(names[id]+(state[id]?' açıldı.':' kapandı.'));if(id==='curtain')toast(state.curtain?'Perde kapandı.':'Perde açıldı.');return;}
 const label=registry.find(o=>o.id===id)?.label||'Eşya';toast(id==='globe'?'Küreye yeniden dokunarak hızlandırabilirsin.':label+' hareket etti.');
}
for(const el of $('world').querySelectorAll('[data-id]')){el.addEventListener('keydown',e=>{if(e.key==='Enter'||e.key===' '){e.preventDefault();interact(el.dataset.id);}});el.addEventListener('click',e=>{if(e.detail===0)interact(el.dataset.id);});}
function local(e){const r=$('viewport').getBoundingClientRect();return {x:e.clientX-r.left,y:e.clientY-r.top};}
function pair(){const [a,b]=[...pointers.values()];return {cx:(a.x+b.x)/2,cy:(a.y+b.y)/2,d:Math.max(1,Math.hypot(a.x-b.x,a.y-b.y))};}
const vp=$('viewport');
vp.addEventListener('pointerdown',e=>{if(e.button!==0)return;vp.setPointerCapture(e.pointerId);pointers.set(e.pointerId,local(e));if(pointers.size===1){wasMulti=false;const p=local(e);gesture={start:p,ox:camera.x,oy:camera.y,moved:false,id:e.target.closest('[data-id]')?.dataset.id};}else if(pointers.size===2){wasMulti=true;const p=pair();gesture={pinch:p,z:camera.z,wx:(p.cx-camera.x)/(camera.base*camera.z),wy:(p.cy-camera.y)/(camera.base*camera.z)};}});
vp.addEventListener('pointermove',e=>{if(!pointers.has(e.pointerId)||!gesture)return;const p=local(e);pointers.set(e.pointerId,p);if(pointers.size===2&&gesture.pinch){const q=pair();camera.z=Math.min(2.5,Math.max(1,gesture.z*q.d/gesture.pinch.d));camera.x=q.cx-gesture.wx*camera.base*camera.z;camera.y=q.cy-gesture.wy*camera.base*camera.z;draw();}else if(pointers.size===1&&gesture.start){const dx=p.x-gesture.start.x,dy=p.y-gesture.start.y;if(Math.hypot(dx,dy)>7)gesture.moved=true;if(gesture.moved){camera.x=gesture.ox+dx;camera.y=gesture.oy+dy;draw();vp.classList.add('dragging');$('hint').classList.add('hidden');}}});
function release(e,cancel=false){if(!pointers.has(e.pointerId))return;const g=gesture;pointers.delete(e.pointerId);if(!cancel&&!wasMulti&&!g?.moved&&g?.id)interact(g.id);if(!pointers.size){gesture=null;wasMulti=false;vp.classList.remove('dragging');}else{wasMulti=true;const p=[...pointers.values()][0];gesture={start:p,ox:camera.x,oy:camera.y,moved:true};}}
vp.addEventListener('pointerup',e=>release(e));vp.addEventListener('pointercancel',e=>release(e,true));vp.addEventListener('lostpointercapture',e=>{if(pointers.has(e.pointerId))release(e,true);});
vp.addEventListener('wheel',e=>{e.preventDefault();const p=local(e);zoom(camera.z*Math.exp(-e.deltaY*.0015),p.x,p.y);},{passive:false});
$('zoomIn').onclick=()=>zoom(camera.z+.25);$('zoomOut').onclick=()=>zoom(camera.z-.25);$('resetView').onclick=resetCamera;$('closeSheet').onclick=close;
$('bagButton').onclick=()=>{sheet('VAKA DOSYASI',state.found.length===3?'Üç delil toplandı':'Buldukların',state.found.length?'Buldukların burada saklanır. Bu demo oda keşfine odaklanır; sorgu ve suçlama henüz yok.':'Odadaki eşyaları incele. Bulduğun deliller burada görünecek.','Odaya dön',close);for(const id of state.found){const el=document.createElement('article');el.className='item';const title=document.createElement('strong');title.textContent='✓ '+clues[id].title;const p=document.createElement('p');p.textContent=clues[id].text;el.append(title,p);$('sheetContent').append(el);}};
function menu(){sheet('LEXICON NOIR · PROTOTİP','Odayı keşfet','Tek parmakla sürükle, iki parmakla yakınlaş. Bilgisayarda fare tekerleği veya +/− kullan. Eşyaya kısa dokun; sürüklemek eşya açmaz.','Odaya dön',close);const rows=[['Etkileşim yardımı',document.body.classList.contains('help')?'Kapat':'Göster',()=>{document.body.classList.toggle('help');close();toast('Yardım, delilsiz eşyaları da gösterir.');}],['Görünüm',document.body.classList.contains('phone')?'Geniş ekran':'Telefon',()=>{document.body.classList.toggle('phone');close();resetCamera();}],['Yeni deneme','Sıfırla',()=>{sheet('YENİ DENEME','Demoyu sıfırla?','Bulduğun üç delil ve eşya durumları sıfırlanacak.','Evet, sıfırla',()=>{state={found:[],lamp:false,drawer:false,curtain:false,cabinet:false,chest:false};motion.reset(state);persist();render();close();resetCamera();toast('Yeni deneme hazır.');});}]];for(const [label,txt,fn]of rows){const row=document.createElement('div');row.className='menuRow';const s=document.createElement('span');s.textContent=label;const b=document.createElement('button');b.textContent=txt;b.onclick=fn;row.append(s,b);$('sheetContent').append(row);}if(!storageOK)$('sheetText').textContent+=' Bu tarayıcıda kayıt kullanılamıyor; ilerleme yalnızca bu oturumda tutulur.';}
$('menuButton').onclick=menu;
document.addEventListener('keydown',e=>{if($('sheet').open||e.target.tagName==='BUTTON')return;if(['ArrowLeft','ArrowRight','ArrowUp','ArrowDown'].includes(e.key)){e.preventDefault();camera.x+=e.key==='ArrowLeft'?100:e.key==='ArrowRight'?-100:0;camera.y+=e.key==='ArrowUp'?100:e.key==='ArrowDown'?-100:0;draw();}if(e.key==='+')zoom(camera.z+.25);if(e.key==='-')zoom(camera.z-.25);});
new ResizeObserver(()=>{if(ready)resetCamera();}).observe(vp);
// Oda varsayılan olarak kullanılabilir alanı doldurur; telefon önizlemesi menüden açılır.
motion.sync(state,true);
window.addEventListener('pagehide',()=>motion.destroy(),{once:true});
ready=true;render();resetCamera();

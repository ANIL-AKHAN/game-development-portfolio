// Modül 03: mevcut boyalı çizimlerin önbelleklenmiş dekor katmanları.
export async function initDecorInteractions({world,status,reduced}){
 const g=window.gsap,objects=new Map(),jobs=new Map();
 const specs=[
  ['deskBooks','Masadaki kitaplar',357,472,155,72,77,65],
  ['sillBooks','Pencere kitapları',1073,402,103,40,50,37],
  ['teacup','Fincan',784,444,68,51,25,48],
  ['pencils','Kalemlik',687,408,65,76,32,44],
  ['ivy','Sarmaşık',24,0,302,402,150,12],
  ['windowPlant','Pencere çiçeği',952,311,124,130,62,86],
  ['floorPlant','Öndeki bitki',0,543,181,287,50,196],
  ['landscapeFrame','Manzara tablosu',671,145,123,147,61,10],
  ['portraitFrame','Portre tablosu',692,300,75,79,37,4],
 ];
 async function art(name,w,h){const response=await fetch(`assets/${name==='ivy'?'ivy-clean':name}.svg?v=4.1`);if(!response.ok)throw Error(`${name} yüklenemedi`);const doc=new DOMParser().parseFromString(await response.text(),'image/svg+xml');if(doc.querySelector('parsererror'))throw Error(`${name} okunamadı`);const svg=doc.documentElement;svg.setAttribute('width',w*3);svg.setAttribute('height',h*3);svg.setAttribute('preserveAspectRatio','none');const url=URL.createObjectURL(new Blob([new XMLSerializer().serializeToString(svg)],{type:'image/svg+xml'}));try{const image=new Image();image.src=url;await image.decode();const canvas=document.createElement('canvas');canvas.width=w*3;canvas.height=h*3;canvas.getContext('2d').drawImage(image,0,0,canvas.width,canvas.height);canvas.style.width=w+'px';canvas.style.height=h+'px';canvas.setAttribute('aria-hidden','true');return canvas;}finally{URL.revokeObjectURL(url);}}
 const names=[['deskBooks',155,72],['sillBooks',103,40],['teacup',68,51],['pencils',65,45],['ivy',302,402],['windowLeaves',124,91],['windowPot',71,51],['floorLeaves',181,214],['floorPot',101,105],['landscapeFrame',123,147],['portraitFrame',75,79]];
 const layers=new Map(await Promise.all(names.map(async([name,w,h])=>[name,await art(name,w,h)])));
 for(const[id,label,x,y,w,h,ox,oy]of specs){
  const el=document.createElement('button');el.id=id;el.type='button';el.className='roomProp decorProp';el.dataset.prop=id;el.dataset.motion='idle';el.dataset.taps='0';el.setAttribute('aria-label',label);Object.assign(el.style,{left:x+'px',top:y+'px',width:w+'px',height:h+'px'});
  let moving;
  if(id==='windowPlant'||id==='floorPlant'){
   const window=id==='windowPlant',pot=layers.get(window?'windowPot':'floorPot');moving=layers.get(window?'windowLeaves':'floorLeaves');Object.assign(pot.style,{left:window?'26px':'0',top:window?'79px':'182px'});el.append(pot,moving);
  }else{moving=layers.get(id);el.append(moving);}
  moving.style.transformOrigin=ox+'px '+oy+'px';moving.style.willChange='transform';moving.style.backfaceVisibility='hidden';
  el.addEventListener('click',e=>{if(e.detail===0)act(id);});world.insertBefore(el,world.querySelector('#curtains')||world.querySelector('#scene'));objects.set(id,{el,moving,label});
 }
 function act(id){const item=objects.get(id);if(!item)return;const{el,moving,label}=item;jobs.get(id)?.kill();el.dataset.taps=String(Number(el.dataset.taps)+1);el.dataset.motion='running';
  const finish=()=>{g.set(moving,{x:0,y:0,rotation:0});el.dataset.motion='idle';jobs.delete(id);};
  if(reduced.matches){finish();status(label+' · İncelendi.');return;}
  let keyframes;
  if(id.endsWith('Books'))keyframes=[{x:3,y:-.7,rotation:.35,duration:.13},{x:-.6,y:0,rotation:-.12,duration:.13},{x:0,y:0,rotation:0,duration:.13}];
  else if(id.endsWith('Frame'))keyframes=[{rotation:1.4,duration:.16},{rotation:-.9,duration:.19},{rotation:.3,duration:.16},{rotation:0,duration:.15}];
  else if(id==='teacup')keyframes=[{rotation:-3,duration:.12},{rotation:2,duration:.15},{rotation:-.7,duration:.12},{rotation:0,duration:.12}];
  else if(id==='pencils')keyframes=[{rotation:4,duration:.13},{rotation:-2.6,duration:.17},{rotation:1,duration:.14},{rotation:0,duration:.14}];
  else keyframes=[{rotation:id==='ivy'?1.2:2,duration:.17},{rotation:id==='ivy'?-.8:-1.3,duration:.21},{rotation:.45,duration:.17},{rotation:0,duration:.16}];
  jobs.set(id,g.to(moving,{keyframes,ease:'power1.inOut',overwrite:true,onComplete:finish}));status(label+' · Hafifçe hareket etti.');
 }
 reduced.addEventListener('change',()=>{if(reduced.matches)for(const[id,job]of jobs){job.kill();const{el,moving}=objects.get(id);g.set(moving,{x:0,y:0,rotation:0});el.dataset.motion='idle';}if(reduced.matches)jobs.clear();});
 window.addEventListener('pagehide',()=>{for(const job of jobs.values())job.kill();jobs.clear();},{once:true});
 return{act,objects};
}

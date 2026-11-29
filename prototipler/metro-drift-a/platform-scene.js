/* Onaylı panelsiz konseptin ilk gerçek zamanlı istasyon sahnesi.
 * Three r128; Blender kaynaklı kaykaycı assets/metro_skater.glb içinde.
 */
'use strict';
(() => {
 const T=THREE;
 class PlatformScene {
  constructor(canvas,container){
   this.canvas=canvas;this.container=container;this.scene=new T.Scene();this.scene.background=new T.Color('#30243e');this.scene.fog=new T.Fog('#998797',48,155);
   this.camera=new T.PerspectiveCamera(57,1,.1,190);this.camera.position.set(.12,3.05,-5.6);this.camera.lookAt(0,1.4,11.5);
   this.renderer=new T.WebGLRenderer({canvas,antialias:true,powerPreference:'high-performance'});this.renderer.setPixelRatio(Math.min(devicePixelRatio||1,1.7));this.renderer.outputEncoding=T.sRGBEncoding;this.renderer.toneMapping=T.ACESFilmicToneMapping;this.renderer.toneMappingExposure=.95;
   this.scene.add(new T.HemisphereLight('#dddfff','#6b4660',.65));
   const sun=new T.DirectionalLight('#fff0d5',1.05);sun.position.set(2,4.8,-3);sun.target.position.set(0,0,8);this.scene.add(sun,sun.target);
   this.renderer.shadowMap.enabled=true;this.renderer.shadowMap.type=T.PCFSoftShadowMap;sun.castShadow=true;sun.shadow.mapSize.set(1024,1024);Object.assign(sun.shadow.camera,{left:-10,right:10,top:10,bottom:-10,near:.1,far:38});sun.shadow.bias=-.0005;sun.shadow.normalBias=.02;
   const side=new T.DirectionalLight('#8cfaff',.30);side.position.set(8,4,12);this.scene.add(side);
   this.materials={};this.cache=new Map();this.modules=[];this.overhead=[];this.courseMeshes=null;this.assetReady=false;this.assetError=null;this.bones={};
   this.stationWidth=.72;this.world=new T.Group();this.world.scale.x=this.stationWidth;this.scene.add(this.world);this.makeEnvironment();this.makeWorld();this.riderRoot=new T.Group();this.scene.add(this.riderRoot);this.makeShadow();
   new T.GLTFLoader().load('assets/metro_skater.glb',g=>{
    this.rider=g.scene;this.riderRoot.add(this.rider);this.rider.traverse(o=>{if(o.isBone)this.bones[o.name]={node:o,rest:o.rotation.clone()};if(o.isMesh){o.frustumCulled=false;o.castShadow=true;o.receiveShadow=true;o.material.envMapIntensity=.32;}});
    this.bodyRoot=new T.Group();this.bodyRoot.name='RiderTrickPose';this.rider.add(this.bodyRoot);
    this.boardPivot=new T.Group();this.boardPivot.name='BoardTrickPivot';this.boardPivot.position.y=.145;this.rider.add(this.boardPivot);this.rider.updateMatrixWorld(true);
    for(const node of [...this.rider.children]){
     if(/^(Board_|Deck_edge|Truck|Wheel)/.test(node.name))this.boardPivot.attach(node);
     else if(node!==this.bodyRoot&&node!==this.boardPivot)this.bodyRoot.attach(node);
    }
    this.setupLegs();this.assetReady=true;this.canvas.dispatchEvent(new Event('metro-assets-ready'));
   },undefined,e=>{this.assetError='Kaykaycı modeli yüklenemedi.';this.canvas.dispatchEvent(new Event('metro-assets-ready'));console.error(this.assetError,e);});
   this.shield=new T.Mesh(new T.SphereGeometry(1.15,20,12),new T.MeshBasicMaterial({color:'#00e7f1',wireframe:true,transparent:true,opacity:.13}));this.shield.position.y=1;this.riderRoot.add(this.shield);
   this.resize(container.clientWidth,container.clientHeight);
  }
  mat(key,color,metal=0,rough=.65,emissive=null){if(this.materials[key])return this.materials[key];return this.materials[key]=new T.MeshStandardMaterial({color:new T.Color(color).convertSRGBToLinear(),metalness:metal,roughness:rough,envMapIntensity:.30,...(emissive?{emissive,emissiveIntensity:.7}:{})});}
  geo(key,make){if(!this.cache.has(key))this.cache.set(key,make());return this.cache.get(key);}
  makeEnvironment(){
   const room=new T.Scene();room.background=new T.Color('#776d7a').convertSRGBToLinear();
   for(const spec of [{p:[0,5,0],r:[Math.PI/2,0,0],c:'#fff0d2',s:3},{p:[6,1,0],r:[0,-Math.PI/2,0],c:'#b5e6ed',s:1.3},{p:[-6,1,0],r:[0,Math.PI/2,0],c:'#e6cbd6',s:1.1}]){
    const m=new T.Mesh(new T.PlaneGeometry(5,8),new T.MeshBasicMaterial({color:new T.Color(spec.c).convertSRGBToLinear().multiplyScalar(spec.s)}));m.position.set(...spec.p);m.rotation.set(...spec.r);room.add(m);
   }
   const pmrem=new T.PMREMGenerator(this.renderer);this.environmentTarget=pmrem.fromScene(room,.03);this.scene.environment=this.environmentTarget.texture;pmrem.dispose();room.traverse(o=>{if(o.isMesh){o.geometry.dispose();o.material.dispose();}});
  }
  box(parent,x,y,z,w,h,d,mat){const o=new T.Mesh(this.geo(`box:${w}:${h}:${d}`,()=>new T.BoxGeometry(w,h,d)),mat);o.position.set(x,y,z);o.receiveShadow=true;parent.add(o);return o;}
  roundBox(parent,x,y,z,w,h,d,mat,r=.08){
   r=Math.min(r,w/2-.001,h/2-.001);const geo=this.geo(`rounded:${w}:${h}:${d}:${r}`,()=>{
    const s=new T.Shape(),l=-w/2,b=-h/2,right=w/2,top=h/2;s.moveTo(l+r,b);s.lineTo(right-r,b);s.quadraticCurveTo(right,b,right,b+r);s.lineTo(right,top-r);s.quadraticCurveTo(right,top,right-r,top);s.lineTo(l+r,top);s.quadraticCurveTo(l,top,l,top-r);s.lineTo(l,b+r);s.quadraticCurveTo(l,b,l+r,b);
    const g=new T.ExtrudeGeometry(s,{depth:d,bevelEnabled:false,curveSegments:5,steps:1});g.translate(0,0,-d/2);return g;
   });const o=new T.Mesh(geo,mat);o.position.set(x,y,z);o.receiveShadow=true;parent.add(o);return o;
  }
  sidePanel(parent,x,y,z,w,h,depth,mat,r=.07){const o=this.roundBox(parent,x,y,z,w,h,depth,mat,r);o.rotation.y=Math.PI/2;return o;}
  cyl(parent,a,b,r,mat){const v=new T.Vector3(...a),end=new T.Vector3(...b),dir=end.clone().sub(v);const o=new T.Mesh(this.geo(`cyl:${r}:${dir.length().toFixed(3)}`,()=>new T.CylinderGeometry(r,r,dir.length(),8)),mat);o.position.copy(v.add(end).multiplyScalar(.5));o.quaternion.setFromUnitVectors(new T.Vector3(0,1,0),dir.normalize());parent.add(o);return o;}
  texture(kind){const c=document.createElement('canvas');c.width=c.height=1024;const d=c.getContext('2d'),floor=kind==='floor',ceiling=kind==='ceiling',tw=floor?256:128,th=floor?256:ceiling?256:64;
   d.fillStyle=floor?'#8d7d80':ceiling?'#94817e':'#b5aa98';d.fillRect(0,0,1024,1024);
   const tones=floor?['#ac9b98','#b3a19c','#ad9b9a','#b8a6a1']:ceiling?['#b9a59b','#c1aea2','#bba69e']:['#ddd2bb','#e7dcc7','#e2d6bf'];
   for(let y=0;y<1024;y+=th)for(let x=-tw;x<1024;x+=tw){const offset=!floor&&!ceiling&&Math.floor(y/th)%2?tw/2:0;const xx=x+offset;d.fillStyle=tones[(Math.floor((x+tw)/tw)*3+Math.floor(y/th)*7)%tones.length];d.fillRect(xx+2,y+2,tw-4,th-4);d.strokeStyle='#ffffff33';d.lineWidth=1;d.strokeRect(xx+3,y+3,tw-6,th-6);}
   for(let i=0;i<3600;i++){const x=(i*137)%1024,y=(i*73+Math.floor(i/11)*31)%1024;d.fillStyle=i%2?'#ffffff07':'#33252a07';d.fillRect(x,y,2,1);}
   const tex=new T.CanvasTexture(c);tex.wrapS=tex.wrapT=T.RepeatWrapping;tex.repeat.set(floor?4:ceiling?3:45,floor?40:ceiling?20:.75);tex.encoding=T.sRGBEncoding;tex.anisotropy=4;return tex;
  }
  vaultGeometry(ribbon=false){const points=[],indices=[],segments=40;
   for(let j=0;j<=segments;j++){const t=j*Math.PI/segments;for(const edge of [0,1]){
    const rx=7.3+(ribbon?edge*.15:0),ry=2.5+(ribbon?edge*.15:0);points.push(1.7+rx*Math.cos(t),3.2+ry*Math.sin(t),ribbon?0:edge?180:-14);
   }}
   for(let j=0;j<segments;j++){const i=j*2;indices.push(i,i+1,i+2,i+1,i+3,i+2);}
   const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(points,3));g.setIndex(indices);const uv=[];for(let j=0;j<=segments;j++)uv.push(j/segments,0,j/segments,1);g.setAttribute('uv',new T.Float32BufferAttribute(uv,2));g.computeVertexNormals();return g;
  }
  routeMap(){const c=document.createElement('canvas');c.width=768;c.height=384;const d=c.getContext('2d');d.fillStyle='#f5ead7';d.fillRect(0,0,768,384);d.fillStyle='#374354';d.font='bold 34px Arial';d.fillText('İSTASYON HATTI',35,48);d.strokeStyle='#09aeb7';d.lineWidth=12;d.beginPath();d.moveTo(60,295);d.lineTo(200,295);d.lineTo(340,160);d.lineTo(535,160);d.lineTo(695,82);d.stroke();d.font='18px Arial';for(const [i,p]of [[90,295],[205,290],[340,160],[495,160],[652,103]].entries()){d.fillStyle='#f5ead7';d.beginPath();d.arc(...p,12,0,Math.PI*2);d.fill();d.stroke();d.fillStyle='#374354';d.fillText(['PERON 1','AKTARMA','KADIKÖY','PERON 2','ÇIKIŞ'][i],p[0]-30,p[1]+38);}const tx=new T.CanvasTexture(c);tx.encoding=T.sRGBEncoding;const mesh=new T.Mesh(new T.PlaneGeometry(2,.95),new T.MeshBasicMaterial({map:tx}));mesh.rotation.y=Math.PI/2;return mesh;}
  windowMaterial(){
   if(this.materials.trainWindow)return this.materials.trainWindow;
   const c=document.createElement('canvas');c.width=256;c.height=192;const d=c.getContext('2d'),gradient=d.createLinearGradient(0,0,0,192);gradient.addColorStop(0,'#4d535a');gradient.addColorStop(.3,'#e7c898');gradient.addColorStop(1,'#4b6869');d.fillStyle=gradient;d.fillRect(0,0,256,192);
   d.fillStyle='#ffdfad';d.fillRect(7,13,242,7);d.fillStyle='#638183';for(let x=15;x<256;x+=58)d.fillRect(x,125,44,45);d.fillStyle='#c2dce136';d.beginPath();d.moveTo(15,0);d.lineTo(80,0);d.lineTo(180,192);d.lineTo(110,192);d.fill();
   const map=new T.CanvasTexture(c);map.encoding=T.sRGBEncoding;return this.materials.trainWindow=new T.MeshStandardMaterial({map,metalness:.2,roughness:.26,envMapIntensity:.3,emissiveMap:map,emissive:new T.Color('#ffffff'),emissiveIntensity:.35});
  }
  sign(text,sub,w=3.3,h=.83){const c=document.createElement('canvas');c.width=1024;c.height=256;const d=c.getContext('2d');d.fillStyle='#29243f';d.fillRect(0,0,1024,256);d.fillStyle='#05e6ed';d.fillRect(0,239,1024,8);d.textAlign='center';
   if(text==='KADIKÖY'){
    d.strokeStyle='#fff7f0';d.lineWidth=9;d.strokeRect(60,62,66,103);d.fillStyle='#fff7f0';d.fillRect(70,75,46,42);for(const x of [77,110]){d.beginPath();d.arc(x,146,7,0,Math.PI*2);d.fill();}d.font='bold 85px Arial';d.fillText(text,500,132);
    d.fillStyle='#05d8e0';d.fillRect(835,56,133,116);d.fillStyle='#29243f';d.font='bold 64px Arial';d.fillText('M5',901,136);d.fillStyle='#b4e9e7';d.font='25px Arial';d.fillText('PERON 01   •   METRO DRIFT',500,201);
   }else{d.font='bold 92px Arial';d.fillStyle='#fff7f0';d.fillText(text,512,125);d.font='bold 34px Arial';d.fillStyle='#69eef1';d.fillText(sub,512,198);}
   const tex=new T.CanvasTexture(c);tex.encoding=T.sRGBEncoding;const group=new T.Group();group.rotation.y=Math.PI;
   this.roundBox(group,0,0,-.035,w+.10,h+.10,.10,new T.MeshBasicMaterial({color:new T.Color('#43dbe1').convertSRGBToLinear()}),.10);
   this.roundBox(group,0,0,.025,w+.035,h+.035,.04,new T.MeshBasicMaterial({color:new T.Color('#312543').convertSRGBToLinear()}),.08);
   const mesh=new T.Mesh(new T.PlaneGeometry(w,h),new T.MeshBasicMaterial({map:tex}));mesh.position.z=.052;group.add(mesh);return group;
  }
  makeWorld(){
   const cream=this.mat('cream','#ddd0ba'),teal=this.mat('teal','#087f86',.12),metal=this.mat('metal','#59656a',.7,.35),violet=this.mat('violet','#47304f'),pink=this.mat('pink','#e93b9d',.1,.45,'#d00677'),cyan=this.mat('cyan','#23d6df',.2,.35,'#06bac7'),yellow=this.mat('yellow','#e6b52e',.1,.6);
   const floor=new T.MeshStandardMaterial({map:this.texture('floor'),roughness:.48,metalness:.12,envMapIntensity:.30});this.floor=this.box(this.world,-.55,-.12,85,10.1,.24,200,floor);
   for(const x of [-1.3,1.3])this.box(this.world,x,.005,85,.035,.008,200,this.mat('lane','#81788b',.15));
   this.box(this.world,4.55,-.015,85,.45,.1,200,yellow);this.box(this.world,6.9,-.42,85,4.2,.3,200,this.mat('track','#302e3a'));
   for(const x of [6,7.7])this.box(this.world,x,-.2,85,.09,.12,200,metal);
   const wallMat=new T.MeshStandardMaterial({map:this.texture('wall'),roughness:.58,envMapIntensity:.25});this.box(this.world,-5.6,3.2,85,.18,6.4,200,wallMat);this.box(this.world,-5.49,.65,85,.06,1.3,200,teal);this.box(this.world,-5.46,3.45,85,.07,.09,200,pink);
   const roof=new T.Mesh(this.vaultGeometry(),new T.MeshStandardMaterial({map:this.texture('ceiling'),roughness:.78,envMapIntensity:.25,side:T.DoubleSide}));roof.position.y=2.4;roof.receiveShadow=true;this.world.add(roof);
   for(let i=0;i<13;i++){
    const group=new T.Group();this.world.add(group);this.modules.push({group,index:i});
    // Ceiling ribs and a pair of practical lamps.
    // Substantial elliptic concrete arch, with an illuminated ceiling fixture.
    const arch=new T.Mesh(this.geo('arch-ribbon',()=>{const sh=new T.Shape();for(let j=0;j<=40;j++){const t=j*Math.PI/40,x=1.7+7.3*Math.cos(t),y=3.2+2.5*Math.sin(t);if(j===0)sh.moveTo(x,y);else sh.lineTo(x,y);}for(let j=40;j>=0;j--){const t=j*Math.PI/40;sh.lineTo(1.7+7.46*Math.cos(t),3.2+2.66*Math.sin(t));}sh.closePath();const g=new T.ExtrudeGeometry(sh,{depth:.26,bevelEnabled:true,bevelSize:.012,bevelThickness:.012,bevelSegments:1,steps:1});g.translate(0,0,-.13);return g;}),this.mat('arch-concrete','#b8a79c',0,.75));arch.position.y=2.4;group.add(arch);
    this.roundBox(group,0,7.73,0,.65,.18,2.6,metal,.06);this.roundBox(group,0,7.61,0,.48,.06,2.35,this.mat('lamp','#fff2d3',0,.5,'#ffe3b3'),.025);
    this.box(group,-4.8,3.6,1,.48,7.2,.55,cream);this.box(group,-4.79,3.15,1,.50,.28,.58,pink);this.box(group,-4.79,.6,1,.51,1.2,.59,teal);
    // Train carriage: cream upper body, teal skirt, repeated doors and windows.
    this.roundBox(group,6.85,1.47,0,3.15,3.45,11.7,cream,.32);this.box(group,5.25,.65,0,.045,1.25,11.6,teal);this.box(group,5.20,2.97,0,.065,.14,11.6,teal);
    const glass=this.windowMaterial();
    for(const z of [-4,-1.6,1.6,4]){this.sidePanel(group,5.24,2.05,z,1.65,1.08,.035,metal,.11);this.sidePanel(group,5.20,2.05,z,1.47,.91,.042,glass,.09);this.box(group,5.17,2.39,z,.045,.025,1.32,this.mat('warm','#ffd49e',0,.3,'#d3884e'));}
    for(const z of [-2.8,2.8]){this.sidePanel(group,5.18,1.53,z,.86,2.7,.06,cream,.10);this.sidePanel(group,5.13,2.02,z,.62,.87,.035,glass,.06);this.box(group,5.11,1.3,z,.03,.45,.025,metal);this.box(group,5.09,.22,z,.035,.08,.83,metal);}
    if(i%2===0){
     // Peron bench, map and electrical cabinet live outside the three lanes.
     for(const z of [-1.05,-.35,.35,1.05]){
      const shape=new T.Shape();shape.moveTo(-.34,.58);shape.lineTo(-.34,.04);shape.quadraticCurveTo(-.34,-.035,-.24,-.035);shape.lineTo(.30,-.035);shape.quadraticCurveTo(.36,-.025,.36,.045);shape.lineTo(.30,.07);shape.lineTo(-.22,.07);shape.quadraticCurveTo(-.26,.07,-.26,.13);shape.lineTo(-.26,.58);shape.closePath();
      const geo=this.geo('curved-seat',()=>{const g=new T.ExtrudeGeometry(shape,{depth:.59,bevelEnabled:true,bevelSize:.015,bevelThickness:.015,bevelSegments:2,steps:1,curveSegments:5});g.translate(0,0,-.295);return g;});const seat=new T.Mesh(geo,this.mat('seat','#a78c97',.35,.38));seat.position.set(-4.93,.84,z);seat.receiveShadow=true;group.add(seat);
     }
     for(const z of [-1.6,1.6])this.cyl(group,[-4.9,.1,z],[-4.9,.82,z],.045,metal);
     const map=this.routeMap();map.position.set(-5.43,2.4,-2);group.add(map);
     this.sidePanel(group,-5.42,1.4,4,1.05,2.65,.12,this.mat('serviceDoor','#b8b1a4',.4),.06);this.cyl(group,[-5.29,1.2,3.69],[-5.29,1.52,3.69],.025,metal);
    }
    if(i%2===0){const sign=this.sign('KADIKÖY','M5   /   PERON 01',4.5,1.03);sign.position.set(.3,6.2,1.5);group.add(sign);this.overhead.push({mesh:sign,group});this.cyl(group,[-1.4,6.8,1.5],[-1.4,7.9,1.5],.025,metal);this.cyl(group,[2,6.8,1.5],[2,7.9,1.5],.025,metal);}
   }
   // Side staircase and handrails: a distinct architectural landmark.
   const stair=new T.Group();this.stair=stair;this.world.add(stair);
   for(let i=0;i<11;i++){this.box(stair,-4.8,i*.075+.075,i*.39,1.4,i*.15+.15,.39,cream);this.box(stair,-4.8,i*.15+.153,i*.39-.17,1.35,.014,.035,metal);}
   for(const x of [-4.1,-5.5]){this.cyl(stair,[x,1.0,-.1],[x,2.7,4.1],.035,metal);for(const z of [0,1.5,3])this.cyl(stair,[x,z*.4+.1,z],[x,z*.4+1,z],.025,cyan);}
   const way=this.sign('↑  ÇIKIŞ','EXIT',1.6,.55);way.position.set(-4,3.1,4);stair.add(way);
   // Same-material scenery is batched within recycled modules.
   this.modules.forEach(({group})=>this.batchModule(group));
   const bumps=new T.InstancedMesh(this.geo('tactile-dot',()=>new T.SphereGeometry(.038,6,4)),yellow,840);const matrix=new T.Matrix4();let n=0;for(let i=0;i<420;i++)for(const x of [4.44,4.66]){matrix.makeScale(1,.35,1);matrix.setPosition(x,.044,-10+i*.4);bumps.setMatrixAt(n++,matrix);}bumps.count=n;bumps.receiveShadow=true;this.world.add(bumps);
  }
  batchModule(group){group.updateWorldMatrix(true,true);const inverse=group.matrixWorld.clone().invert();const buckets=new Map();group.traverse(o=>{if(o.isMesh&&o.material.isMeshStandardMaterial){const k=o.material.uuid;if(!buckets.has(k))buckets.set(k,[]);buckets.get(k).push(o);}});
   for(const list of buckets.values()){if(list.length<2)continue;const clones=list.map(o=>{let g=o.geometry.clone().applyMatrix4(inverse.clone().multiply(o.matrixWorld));if(g.index){const flat=g.toNonIndexed();g.dispose();g=flat;}return g;});const merged=T.BufferGeometryUtils.mergeBufferGeometries(clones,false);clones.forEach(g=>g.dispose());if(!merged)continue;const mesh=new T.Mesh(merged,list[0].material);mesh.castShadow=true;mesh.receiveShadow=true;group.add(mesh);list.forEach(o=>o.parent.remove(o));}
  }
  makeShadow(){const c=document.createElement('canvas');c.width=c.height=128;const d=c.getContext('2d');const g=d.createRadialGradient(64,64,4,64,64,62);g.addColorStop(0,'#21142299');g.addColorStop(1,'#21142200');d.fillStyle=g;d.fillRect(0,0,128,128);this.shadow=new T.Mesh(new T.PlaneGeometry(1.5,2.4),new T.MeshBasicMaterial({map:new T.CanvasTexture(c),transparent:true,depthWrite:false}));this.shadow.rotation.x=-Math.PI/2;this.shadow.position.y=.015;this.scene.add(this.shadow);}
  hazard(o){const g=new T.Group();const yellow=this.mat('hazard','#e8b824',.15,.45),dark=this.mat('hazardDark','#3e3440');
   if(o.type==='barrier'){
    for(const x of [-.8,.8]){this.box(g,x,.1,0,.30,.2,.52,yellow);this.box(g,x,.45,0,.14,.8,.16,yellow);}
    this.box(g,0,.87,0,1.78,.27,.18,yellow);
    for(let x=-.7;x<.8;x+=.36){const stripe=this.box(g,x,.87,-.105,.18,.27,.015,dark);stripe.rotation.z=-.5;}
   }else{
    this.roundBox(g,0,1.72,0,1.74,3.44,.65,yellow,.09);this.box(g,0,3.42,0,1.86,.13,.76,this.mat('caseTrim','#76645c',.5));
    for(const x of [-.88,.88])this.box(g,x,1.72,-.35,.08,3.3,.08,this.materials.caseTrim);
    this.box(g,.3,2.45,-.36,.7,.07,.08,dark);this.box(g,.58,2.2,-.36,.07,.50,.08,dark);
    for(let x=-.65;x<.7;x+=.33){const stripe=this.box(g,x,.88,-.34,.18,.5,.035,dark);stripe.rotation.z=-.5;}
    for(const x of [-.63,.63])this.box(g,x,.10,0,.22,.2,.62,this.mat('rubber','#332d39'));
   }
   g.traverse(o=>{if(o.isMesh){o.castShadow=true;o.receiveShadow=true;}});return g;
  }
  ridePlatform(o){const g=new T.Group(),w=2.288,h=o.height*1.6,r=o.ramp*1.4,end=o.length*1.4;
   const gold=this.mat('rampGold','#e8b824',.25,.5),top=this.mat('deckTop','#657b81',.25,.65),dark=this.mat('deckFrame','#303e4c',.5,.4);
   const shape=new T.Shape();shape.moveTo(0,0);shape.lineTo(r,h);shape.lineTo(end,h);shape.lineTo(end,0);shape.closePath();
   const geometry=new T.ExtrudeGeometry(shape,{depth:w,bevelEnabled:false});
   // Shape x is longitudinal distance, extrusion z is lane width.
   geometry.rotateY(-Math.PI/2);geometry.translate(w/2,0,0);
   const solid=new T.Mesh(geometry,top);g.add(solid);
   this.box(g,0,h+.015,r+(end-r)/2,w,.03,end-r,top);
   for(const x of [-w/2+.05,w/2-.05]){this.box(g,x,h+.025,r+(end-r)/2,.08,.05,end-r,gold);}
   for(let z=r+1;z<end;z+=3){this.box(g,0,h-.3,z,w+.04,.18,.12,dark);}
   // Alternating ribs make the inclined entrance legible at speed.
   for(let z=.7;z<r;z+=1.2){const rib=this.box(g,0,z/r*h+.025,z,w,.045,.12,gold);rib.rotation.x=-Math.atan(h/r);}
   g.traverse(n=>{if(n.isMesh){n.castShadow=true;n.receiveShadow=true;}});return g;
  }
  powerPickup(o){const g=new T.Group(),m=this.mat('power'+o.power,o.power==='magnet'?'#ee4fa7':o.power==='double'?'#edc55d':'#43dce8',.45,.25);
   const ring=new T.Mesh(new T.TorusGeometry(.43,.045,8,32),m);ring.rotation.y=Math.PI;g.add(ring);
   if(o.power==='magnet'){const u=new T.Mesh(new T.TorusGeometry(.22,.075,8,20,Math.PI),m);u.rotation.z=Math.PI;g.add(u);for(const x of [-.22,.22])this.box(g,x,.12,0,.15,.25,.15,m);}
   else if(o.power==='double'){const label=this.sign('×2','',.63,.48);label.rotation.y=Math.PI;g.add(label);}
   else {const shape=new T.Shape();shape.moveTo(-.24,.23);shape.lineTo(.24,.23);shape.lineTo(.19,-.08);shape.lineTo(0,-.28);shape.lineTo(-.19,-.08);shape.closePath();g.add(new T.Mesh(new T.ExtrudeGeometry(shape,{depth:.08,bevelEnabled:false}),m));}
   return g;
  }
  ensureCourse(s){if(this.courseMeshes)return;this.courseMeshes=s.objects.map(o=>{let g;if(o.type==='coin')g=new T.Mesh(this.geo('coin',()=>new T.OctahedronGeometry(.20)),this.mat('chip','#28eaf2',.45,.2,'#00c9de'));else if(o.type==='platform')g=this.ridePlatform(o);else if(o.type==='power')g=this.powerPickup(o);else g=this.hazard(o);g.scale.x=this.stationWidth;g.position.x=-o.lane*2.6*this.stationWidth;this.scene.add(g);return g;});}
  resize(w,h){this.camera.aspect=w/h;this.camera.updateProjectionMatrix();this.renderer.setSize(w,h,false);}
  setupLegs(){
   this.riderRoot.updateMatrixWorld(true);this.legs=[];
   for(const side of ['L','R']){
    const thigh=this.bones['Thigh'+side]?.node,shin=this.bones['Shin'+side]?.node,foot=this.bones['Foot'+side]?.node;if(!thigh||!shin||!foot)continue;
    const hip=thigh.getWorldPosition(new T.Vector3()),knee=shin.getWorldPosition(new T.Vector3()),ankle=foot.getWorldPosition(new T.Vector3());
    const rootInverse=this.riderRoot.getWorldQuaternion(new T.Quaternion()).invert();
    const pole=knee.clone().sub(hip.clone().lerp(ankle,.5)).normalize();
    this.legs.push({thigh,shin,foot,upper:hip.distanceTo(knee),lower:knee.distanceTo(ankle),target:this.riderRoot.worldToLocal(ankle.clone()),pole:pole.applyQuaternion(rootInverse),footRotation:rootInverse.clone().multiply(foot.getWorldQuaternion(new T.Quaternion()))});
   }
  }
  aimBone(bone,currentDirection,wantedDirection){
   const delta=new T.Quaternion().setFromUnitVectors(currentDirection.normalize(),wantedDirection.normalize());
   const world=delta.multiply(bone.getWorldQuaternion(new T.Quaternion()));
   const parent=bone.parent.getWorldQuaternion(new T.Quaternion()).invert();bone.quaternion.copy(parent.multiply(world));bone.updateMatrixWorld(true);
  }
  solveLegs(lift){
   this.riderRoot.updateMatrixWorld(true);const rootRotation=this.riderRoot.getWorldQuaternion(new T.Quaternion());
   for(const leg of this.legs||[]){
    const hip=leg.thigh.getWorldPosition(new T.Vector3()),knee=leg.shin.getWorldPosition(new T.Vector3());
    const target=this.riderRoot.localToWorld(leg.target.clone().add(new T.Vector3(0,lift,0)));
    const direction=target.clone().sub(hip),distance=T.MathUtils.clamp(direction.length(),Math.abs(leg.upper-leg.lower)+.001,leg.upper+leg.lower-.001);direction.normalize();
    let pole=leg.pole.clone().applyQuaternion(rootRotation);pole.addScaledVector(direction,-pole.dot(direction)).normalize();
    const along=(leg.upper*leg.upper+distance*distance-leg.lower*leg.lower)/(2*distance),height=Math.sqrt(Math.max(0,leg.upper*leg.upper-along*along));
    const wantedKnee=hip.clone().addScaledVector(direction,along).addScaledVector(pole,height);
    this.aimBone(leg.thigh,knee.clone().sub(hip),wantedKnee.clone().sub(hip));
    const actualKnee=leg.shin.getWorldPosition(new T.Vector3()),actualFoot=leg.foot.getWorldPosition(new T.Vector3());
    this.aimBone(leg.shin,actualFoot.sub(actualKnee),target.clone().sub(actualKnee));
    const parentRotation=leg.foot.parent.getWorldQuaternion(new T.Quaternion()).invert();leg.foot.quaternion.copy(parentRotation.multiply(rootRotation.clone().multiply(leg.footRotation)));leg.foot.updateMatrixWorld(true);
   }
  }
  sync(s){this.ensureCourse(s);const travel=s.distance*1.4;this.modules.forEach(({group,index})=>group.position.z=index*12-(travel%12));this.stair.position.z=34-(travel%72);this.overhead.forEach(({mesh,group})=>mesh.visible=group.position.z+mesh.position.z>9);
   this.courseMeshes.forEach((g,i)=>{const o=s.objects[i];g.visible=!o.hit&&o.z+(o.length||0)-s.distance> -3&&o.z-s.distance<125;g.position.z=(o.z-s.distance)*1.4;g.position.y=(o.y||0)*1.6+(['coin','power'].includes(o.type)?.88:0);if(o.type==='coin')g.rotation.y=s.distance*.07;if(o.type==='power'){g.rotation.y=Math.sin(s.time*2)*.3;g.position.y+=Math.sin(s.time*3)*.08;}});
   this.riderRoot.position.set(-s.x*2.6*this.stationWidth,s.y*1.6,0);this.riderRoot.rotation.x=-Math.atan((s.surfaceSlope||0)*1.6/1.4);this.riderRoot.rotation.z=(s.target-s.x)*.14;this.riderRoot.rotation.y=(s.target-s.x)*.12;this.riderRoot.visible=s.invulnerable<=0||Math.floor(s.distance*12)%2===0;this.shield.visible=s.shield;
   this.pose=window.MetroSkatePose.sample(s);
   if(this.bodyRoot){
    const p=this.pose;this.bodyRoot.position.y=p.bodyLift;this.boardPivot.position.y=.145+p.boardLift;this.boardPivot.rotation.set(p.pitch,p.yaw,p.roll);
    for(const [name,b] of Object.entries(this.bones)){
     b.node.rotation.copy(b.rest);
     if(name==='Spine'){b.node.rotation.y+=(s.target-s.x)*.10;b.node.rotation.x+=p.pop*.08+p.landing*.10-p.tuck*.08;}
     if(name==='Head')b.node.rotation.z+=Math.sin(s.distance*.18)*.035;
     if(name.startsWith('UpperArm'))b.node.rotation.z+=(name.endsWith('L')?1:-1)*(p.tuck*.16+p.landing*.035);
     if(name.startsWith('Forearm'))b.node.rotation.x+=Math.sin(s.distance*.7)*.025+p.tuck*.10;
    }
    this.solveLegs(p.footLift);
   }
   const actorX=-s.x*2.6*this.stationWidth;
   if(this.followId!==s.id){this.followId=s.id;this.followTime=s.time;this.followX=actorX;this.followY=s.y*1.6;}
   const dt=Math.max(0,s.time-this.followTime);this.followTime=s.time;
   this.followX+=(actorX-this.followX)*(1-Math.exp(-48*dt));this.followY+=(s.y*1.6-this.followY)*(1-Math.exp(-18*dt));
   this.camera.position.set(this.followX+.12,3.05+this.followY,-Math.max(6.8,3.2/this.camera.aspect));this.camera.lookAt(this.followX,1.4+this.followY,11.5);
   this.shadow.position.y=(s.grounded?s.y*1.6:0)+.015;
   this.shadow.position.x=actorX;this.shadow.material.opacity=1/(1+s.y*.5);this.renderer.render(this.scene,this.camera);
  }
 }
 window.MetroNeonScene=PlatformScene;
})();

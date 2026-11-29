/* Görsel sahne: özgün Metro Drift prototipinin Three.js geometri ve malzemelerinden
 * uyarlanmıştır. Hareket/kural sistemi game.js içinde bağımsızdır.
 * Yeni Blender/3D varlık üretimi yok; mevcut prosedürel sahne yeniden kullanılır. */
'use strict';
(() => {
const LANES=[2.6,0,-2.6];
class MetroNeonScene {
 constructor(canvas,container){
  this.canvas=canvas;this.container=container;this.tunnelSegments=[];this.obstacles=[];this.gems=[];
  this.currentSkin={boardColor:0x00f3ff,trailColor:0x00f3ff};this.playerX=0;this.playerY=.14;
  this.initThree();this.initWorld();this.initPlayer();this.courseMeshes=null;
  // Sabit ritim: dekor renkleri yeni açılışlarda rastgele değişmez.
  this.tunnelSegments.forEach((g,i)=>g.children[1].material.color.setHex(i%2?0xff0077:0x00f3ff));
  this.shieldMat.opacity=0;this.renderer.toneMappingExposure=1.18;
  this.riderGroup.scale.setScalar(.86);
  this.camera.position.set(0,3.8,-6.8);this.camera.lookAt(0,.8,6);
 }
  createSignTexture(title, subtitle, mainColorHex, bgHue) {
    const canvas = document.createElement('canvas');
    canvas.width = 512;
    canvas.height = 160;
    const ctx = canvas.getContext('2d');

    // Cyberpunk Gradient Background
    const grad = ctx.createLinearGradient(0, 0, 512, 160);
    grad.addColorStop(0, `rgba(${bgHue}, 0.85)`);
    grad.addColorStop(1, 'rgba(8, 4, 20, 0.95)');
    ctx.fillStyle = grad;
    ctx.fillRect(0, 0, 512, 160);

    // Glowing Neon Border
    ctx.strokeStyle = mainColorHex;
    ctx.lineWidth = 8;
    ctx.strokeRect(6, 6, 500, 148);

    ctx.strokeStyle = '#ffffff';
    ctx.lineWidth = 2;
    ctx.strokeRect(12, 12, 488, 136);

    // Main Text
    ctx.fillStyle = '#ffffff';
    ctx.font = '900 48px sans-serif';
    ctx.textAlign = 'center';
    ctx.shadowColor = mainColorHex;
    ctx.shadowBlur = 20;
    ctx.fillText(title, 256, 75);

    // Subtitle
    ctx.fillStyle = mainColorHex;
    ctx.font = '700 24px sans-serif';
    ctx.shadowBlur = 10;
    ctx.fillText(subtitle, 256, 125);

    return new THREE.CanvasTexture(canvas);
  }

  // --- Three.js Setup with Luminous Neon Lighting ---
  initThree() {
    this.scene = new THREE.Scene();

    // Vibrant synthwave horizon fog (Much brighter than pitch black!)
    this.scene.fog = new THREE.FogExp2(0x180b33, 0.007);

    const width = this.container.clientWidth;
    const height = this.container.clientHeight;

    this.camera = new THREE.PerspectiveCamera(65, width / height, 0.1, 260);
    this.camera.position.set(0, 3.8, -5.8);
    this.camera.lookAt(0, 1.4, 8);

    this.renderer = new THREE.WebGLRenderer({
      canvas: this.canvas,
      antialias: true,
      powerPreference: 'high-performance'
    });
    this.renderer.setSize(width, height);
    this.renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
    this.renderer.setClearColor(0x16082c);
    this.renderer.toneMapping = THREE.ACESFilmicToneMapping;
    this.renderer.toneMappingExposure = 1.35; // Rich bright exposure

    // 1. Hemisphere Light: Electric Cyan Sky + Hot Pink Ground bounce
    const hemiLight = new THREE.HemisphereLight(0x00f3ff, 0xff00aa, 2.2);
    this.scene.add(hemiLight);

    // 2. Main White Sunlight / Stage Light
    const mainSun = new THREE.DirectionalLight(0xffffff, 2.2);
    mainSun.position.set(0, 15, 10);
    this.scene.add(mainSun);

    // 3. Side Colorful Fill Lights
    const sideLightL = new THREE.DirectionalLight(0x00f3ff, 1.5);
    sideLightL.position.set(12, 8, 20);
    this.scene.add(sideLightL);

    const sideLightR = new THREE.DirectionalLight(0xff0077, 1.5);
    sideLightR.position.set(-12, 8, 20);
    this.scene.add(sideLightR);

    // 4. Player Follow Point Light (Bright halo following rider)
    this.playerLight = new THREE.PointLight(0x00f3ff, 4.0, 22);
    this.playerLight.position.set(0, 2.2, 0);
    this.scene.add(this.playerLight);

    // 5. Board Underglow Light
    this.underGlowLight = new THREE.PointLight(0x00ffcc, 2.8, 10);
    this.underGlowLight.position.set(0, 0.2, 0);
    this.scene.add(this.underGlowLight);

    this.clock = new THREE.Clock();
  }

  // --- World Generation (Rails, Roadbed, Glowing Arches & Signs) ---
  initWorld() {
    this.worldGroup = new THREE.Group();
    this.scene.add(this.worldGroup);

    // 1. Reflective Cyber Asphalt Roadbed Underneath Rails
    const roadGeo = new THREE.BoxGeometry(9.6, 0.15, 320);
    const roadMat = new THREE.MeshStandardMaterial({
      color: 0x140a28,
      metalness: 0.75,
      roughness: 0.25
    });
    this.roadBed = new THREE.Mesh(roadGeo, roadMat);
    this.roadBed.position.set(0, -0.05, 120);
    this.worldGroup.add(this.roadBed);

    // 2. High-Tech Glowing Floor Grid
    const gridGeo = new THREE.PlaneGeometry(16, 320, 16, 80);
    const gridMat = new THREE.MeshBasicMaterial({
      color: 0x00f3ff,
      wireframe: true,
      transparent: true,
      opacity: 0.42
    });
    this.floorGrid = new THREE.Mesh(gridGeo, gridMat);
    this.floorGrid.rotation.x = -Math.PI / 2;
    this.floorGrid.position.set(0, 0.02, 120);
    this.worldGroup.add(this.floorGrid);

    // 3. The 3 Vibrant Energy Rails (Cyan, Gold, Magenta)
    const railColors = [
      { color: 0x00f3ff, emissive: 0x00d8ff }, // Sol (Left): Electric Cyan
      { color: 0xffea00, emissive: 0xffcc00 }, // Orta (Center): Laser Gold
      { color: 0xff0077, emissive: 0xff0077 }  // Sağ (Right): Hot Neon Pink
    ];

    this.rails = [];
    LANES.forEach((x, i) => {
      // Main Glowing Laser Tube
      const railGeo = new THREE.CylinderGeometry(0.1, 0.1, 320, 12);
      const railMat = new THREE.MeshStandardMaterial({
        color: railColors[i].color,
        emissive: railColors[i].emissive,
        emissiveIntensity: 2.2,
        roughness: 0.1,
        metalness: 0.9
      });
      const rail = new THREE.Mesh(railGeo, railMat);
      rail.rotation.x = Math.PI / 2;
      rail.position.set(x, 0.12, 120);
      this.worldGroup.add(rail);
      this.rails.push(rail);

      // Rail Support Track Bed
      const baseGeo = new THREE.BoxGeometry(0.48, 0.08, 320);
      const baseMat = new THREE.MeshStandardMaterial({
        color: 0x221340,
        metalness: 0.8,
        roughness: 0.4
      });
      const baseMesh = new THREE.Mesh(baseGeo, baseMat);
      baseMesh.position.set(x, 0.04, 120);
      this.worldGroup.add(baseMesh);
    });

    // 4. Outer Boundary Laser Curbs (Track Edges)
    [-4.8, 4.8].forEach((x, idx) => {
      const curbGeo = new THREE.BoxGeometry(0.2, 0.4, 320);
      const curbMat = new THREE.MeshBasicMaterial({
        color: idx === 0 ? 0xff0077 : 0x00f3ff
      });
      const curb = new THREE.Mesh(curbGeo, curbMat);
      curb.position.set(x, 0.2, 120);
      this.worldGroup.add(curb);
    });

    // 5. Procedural Luminous Tunnel Ring Segments
    for (let z = 0; z < 180; z += 12) {
      this.spawnTunnelRing(z);
    }
  }

  spawnTunnelRing(z) {
    const ringGroup = new THREE.Group();
    const archRadius = 5.4;

    // Outer Octagonal Structural Arch (Lighter Violet/Silver)
    const archGeo = new THREE.RingGeometry(archRadius, archRadius + 0.45, 8, 1, 0, Math.PI);
    const archMat = new THREE.MeshStandardMaterial({
      color: 0x2e1a54,
      metalness: 0.6,
      roughness: 0.3,
      side: THREE.DoubleSide
    });
    const arch = new THREE.Mesh(archGeo, archMat);
    arch.position.set(0, 1.2, 0);
    ringGroup.add(arch);

    // Inner Glowing Neon Light Ring
    const neonStripGeo = new THREE.TorusGeometry(archRadius, 0.07, 8, 18, Math.PI);
    const neonPalette = [0x00f3ff, 0xff0077, 0xffea00, 0x00ff88];
    const chosenColor = neonPalette[Math.floor(Math.random() * neonPalette.length)];
    const neonMat = new THREE.MeshBasicMaterial({ color: chosenColor });
    const neonStrip = new THREE.Mesh(neonStripGeo, neonMat);
    neonStrip.position.set(0, 1.2, 0);
    ringGroup.add(neonStrip);

    // Vertical Neon Pillars on Side Walls
    [-4.9, 4.9].forEach(sideX => {
      const pillarGeo = new THREE.CylinderGeometry(0.08, 0.08, 5.0, 8);
      const pillarMat = new THREE.MeshBasicMaterial({
        color: sideX > 0 ? 0x00f3ff : 0xff0077
      });
      const pillar = new THREE.Mesh(pillarGeo, pillarMat);
      pillar.position.set(sideX, 2.5, 0);
      ringGroup.add(pillar);
    });

    // Holographic Cyberpunk Road Signs (Signs on tunnel walls)
    if (Math.random() > 0.45) {
      const signX = (Math.random() > 0.5) ? 4.7 : -4.7;
      const signGeo = new THREE.PlaneGeometry(2.4, 0.85);

      const signPresets = [
        { title: 'METRO 2099', sub: '⚡ DRIFT ZONE ⚡', col: '#00f3ff', bg: '0, 120, 200' },
        { title: '<< SOL RAY', sub: 'HİPER HIZ', col: '#00ff88', bg: '0, 180, 80' },
        { title: 'SAĞ RAY >>', sub: 'PLAZMA HATTI', col: '#ff0077', bg: '180, 0, 80' },
        { title: '▲ OLLIE JUMP ▲', sub: 'REFLEKS TESTİ', col: '#ffea00', bg: '180, 140, 0' }
      ];
      const preset = signPresets[Math.floor(Math.random() * signPresets.length)];
      const signTex = this.createSignTexture(preset.title, preset.sub, preset.col, preset.bg);

      const signMat = new THREE.MeshBasicMaterial({
        map: signTex,
        side: THREE.DoubleSide,
        transparent: true
      });
      const signMesh = new THREE.Mesh(signGeo, signMat);
      signMesh.position.set(signX, 3.4, 0);
      signMesh.rotation.y = (signX > 0) ? -Math.PI / 2 : Math.PI / 2;
      ringGroup.add(signMesh);
    }

    ringGroup.position.z = z;
    this.worldGroup.add(ringGroup);
    this.tunnelSegments.push(ringGroup);
  }

  // --- Player Setup (Hoverboard & Cyber Surfer) ---
  initPlayer() {
    this.playerGroup = new THREE.Group();

    // 1. Hoverboard Base
    const boardShape = new THREE.Shape();
    boardShape.moveTo(-0.42, -1.15);
    boardShape.lineTo(0.42, -1.15);
    boardShape.lineTo(0.54, 0.85);
    boardShape.lineTo(0, 1.35);
    boardShape.lineTo(-0.54, 0.85);
    boardShape.closePath();

    const extrudeSettings = { depth: 0.12, bevelEnabled: true, bevelSegments: 3, steps: 1, bevelSize: 0.05, bevelThickness: 0.05 };
    const boardGeo = new THREE.ExtrudeGeometry(boardShape, extrudeSettings);
    boardGeo.center();

    this.boardMat = new THREE.MeshStandardMaterial({
      color: 0x1f143d,
      metalness: 0.9,
      roughness: 0.15
    });
    this.boardMesh = new THREE.Mesh(boardGeo, this.boardMat);
    this.boardMesh.rotation.x = Math.PI / 2;
    this.boardMesh.position.y = 0.08;
    this.playerGroup.add(this.boardMesh);

    // Glowing Neon Edge Trim for Board
    const edgeGeo = new THREE.BoxGeometry(1.02, 0.05, 2.3);
    this.boardEdgeMat = new THREE.MeshBasicMaterial({ color: this.currentSkin.boardColor });
    this.boardEdge = new THREE.Mesh(edgeGeo, this.boardEdgeMat);
    this.boardEdge.position.y = 0.08;
    this.playerGroup.add(this.boardEdge);

    // Twin Thruster Nozzles & Glowing Jet Flames
    const thrusterGeo = new THREE.CylinderGeometry(0.14, 0.18, 0.38, 12);
    const thrusterMat = new THREE.MeshBasicMaterial({ color: 0x00f3ff });

    this.thrusterL = new THREE.Mesh(thrusterGeo, thrusterMat);
    this.thrusterL.rotation.x = Math.PI / 2;
    this.thrusterL.position.set(-0.28, 0.08, -1.1);
    this.playerGroup.add(this.thrusterL);

    this.thrusterR = new THREE.Mesh(thrusterGeo, thrusterMat);
    this.thrusterR.rotation.x = Math.PI / 2;
    this.thrusterR.position.set(0.28, 0.08, -1.1);
    this.playerGroup.add(this.thrusterR);

    // Rocket Jet Exhaust Cones
    const flameGeo = new THREE.ConeGeometry(0.12, 0.7, 8);
    const flameMat = new THREE.MeshBasicMaterial({ color: 0x00ffff });

    this.flameL = new THREE.Mesh(flameGeo, flameMat);
    this.flameL.rotation.x = -Math.PI / 2;
    this.flameL.position.set(-0.28, 0.08, -1.55);
    this.playerGroup.add(this.flameL);

    this.flameR = new THREE.Mesh(flameGeo, flameMat);
    this.flameR.rotation.x = -Math.PI / 2;
    this.flameR.position.set(0.28, 0.08, -1.55);
    this.playerGroup.add(this.flameR);

    // 2. Cyber Rider Silhouette
    this.riderGroup = new THREE.Group();

    // Torso / High-Tech Jacket
    const torsoGeo = new THREE.BoxGeometry(0.55, 0.85, 0.38);
    const torsoMat = new THREE.MeshStandardMaterial({
      color: 0x241547,
      roughness: 0.3,
      metalness: 0.5
    });
    const torso = new THREE.Mesh(torsoGeo, torsoMat);
    torso.position.y = 1.0;
    this.riderGroup.add(torso);

    // Chest Neon Cyber-Core
    const coreGeo = new THREE.CylinderGeometry(0.09, 0.09, 0.4, 8);
    const coreMat = new THREE.MeshBasicMaterial({ color: 0x00f3ff });
    const core = new THREE.Mesh(coreGeo, coreMat);
    core.position.set(0, 1.0, 0.18);
    this.riderGroup.add(core);

    // Helmet & Glowing Visor
    const headGeo = new THREE.BoxGeometry(0.38, 0.38, 0.42);
    const headMat = new THREE.MeshStandardMaterial({ color: 0x140a2b, roughness: 0.2 });
    const head = new THREE.Mesh(headGeo, headMat);
    head.position.y = 1.66;
    this.riderGroup.add(head);

    const visorGeo = new THREE.BoxGeometry(0.40, 0.14, 0.22);
    const visorMat = new THREE.MeshBasicMaterial({ color: 0x00f3ff });
    const visor = new THREE.Mesh(visorGeo, visorMat);
    visor.position.set(0, 1.66, 0.18);
    this.riderGroup.add(visor);

    // Dynamic Surfer Stance
    this.riderGroup.rotation.y = 0.32;
    this.playerGroup.add(this.riderGroup);

    // 3. Plasma Shield Sphere
    const shieldGeo = new THREE.SphereGeometry(1.6, 20, 20);
    this.shieldMat = new THREE.MeshBasicMaterial({
      color: 0x00f3ff,
      wireframe: true,
      transparent: true,
      opacity: 0.0
    });
    this.shieldMesh = new THREE.Mesh(shieldGeo, this.shieldMat);
    this.shieldMesh.position.y = 1.0;
    this.playerGroup.add(this.shieldMesh);

    // 4. Magnet Aura Ring
    const magnetGeo = new THREE.RingGeometry(1.6, 1.8, 24);
    this.magnetMat = new THREE.MeshBasicMaterial({
      color: 0xff00aa,
      side: THREE.DoubleSide,
      transparent: true,
      opacity: 0.0
    });
    this.magnetRing = new THREE.Mesh(magnetGeo, this.magnetMat);
    this.magnetRing.rotation.x = -Math.PI / 2;
    this.magnetRing.position.y = 0.15;
    this.playerGroup.add(this.magnetRing);

    this.playerGroup.position.set(this.playerX, this.playerY, 0);
    this.scene.add(this.playerGroup);
  }

  createObstacle(laneIndex, z, type) {
    const x = LANES[laneIndex];
    const group = new THREE.Group();

    if (type === 'ELECTRIC_ARC') {
      // Low barrier: Can be jumped over with Ollie or dodged
      // 1. Hazard Base Stands
      [-0.8, 0.8].forEach(sx => {
        const postGeo = new THREE.BoxGeometry(0.18, 0.55, 0.18);
        const postMat = new THREE.MeshStandardMaterial({ color: 0x332000, metalness: 0.8 });
        const post = new THREE.Mesh(postGeo, postMat);
        post.position.set(sx, 0.28, 0);
        group.add(post);
      });

      // 2. High-Voltage Glowing Yellow Plasma Beam
      const barGeo = new THREE.CylinderGeometry(0.12, 0.12, 1.85, 12);
      const barMat = new THREE.MeshBasicMaterial({ color: 0xffea00 });
      const bar = new THREE.Mesh(barGeo, barMat);
      bar.rotation.z = Math.PI / 2;
      bar.position.set(0, 0.48, 0);
      group.add(bar);

      // 3. Central Flashing Hazard Spark
      const sparkGeo = new THREE.SphereGeometry(0.24, 8, 8);
      const sparkMat = new THREE.MeshBasicMaterial({ color: 0xff3300 });
      const spark = new THREE.Mesh(sparkGeo, sparkMat);
      spark.position.set(0, 0.52, 0);
      group.add(spark);

      // 4. Floating Hologram Warning Sign "⚠️ ZIPLA"
      const signTex = this.createSignTexture('⚠️ ZIPLA', 'OLLIE JUMP', '#ffea00', '180, 120, 0');
      const signGeo = new THREE.PlaneGeometry(1.6, 0.5);
      const signMat = new THREE.MeshBasicMaterial({ map: signTex, transparent: true });
      const sign = new THREE.Mesh(signGeo, signMat);
      sign.position.set(0, 1.25, 0);
      group.add(sign);

      group.userData = {
        type: 'ELECTRIC_ARC',
        canJump: true,
        height: 0.85,
        lane: laneIndex
      };
    } else {
      // Tall Laser Barrier: Cannot jump, MUST change lane
      // Glowing Neon Pink Energy Forcefield
      const wallGeo = new THREE.BoxGeometry(1.85, 4.0, 0.16);
      const wallMat = new THREE.MeshBasicMaterial({
        color: 0xff0066,
        transparent: true,
        opacity: 0.88
      });
      const wall = new THREE.Mesh(wallGeo, wallMat);
      wall.position.set(0, 2.0, 0);
      group.add(wall);

      // White Caution Frame
      const frameGeo = new THREE.BoxGeometry(2.05, 4.2, 0.2);
      const frameMat = new THREE.MeshBasicMaterial({ color: 0xffffff, wireframe: true });
      const frame = new THREE.Mesh(frameGeo, frameMat);
      frame.position.set(0, 2.0, 0);
      group.add(frame);

      // Floating Hologram Warning Sign "⛔ DRIFT AT"
      const signTex = this.createSignTexture('⛔ DRIFT AT', 'ŞERİT DEĞİŞTİR', '#ff0066', '200, 0, 70');
      const signGeo = new THREE.PlaneGeometry(1.8, 0.55);
      const signMat = new THREE.MeshBasicMaterial({ map: signTex, transparent: true });
      const sign = new THREE.Mesh(signGeo, signMat);
      sign.position.set(0, 3.2, 0);
      group.add(sign);

      group.userData = {
        type: 'LASER_BARRIER',
        canJump: false,
        height: 4.5,
        lane: laneIndex
      };
    }

    group.position.set(x, 0, z);
    this.worldGroup.add(group);
    this.obstacles.push({ mesh: group, z: z, lane: laneIndex, data: group.userData });
  }

  createGem(laneIndex, z) {
    const x = LANES[laneIndex];

    // High-Glow Rhythm Diamond (Double-Faceted Octahedron)
    const gemGeo = new THREE.OctahedronGeometry(0.42, 0);
    const gemMat = new THREE.MeshStandardMaterial({
      color: 0x00f3ff,
      emissive: 0x00d8ff,
      emissiveIntensity: 2.4,
      metalness: 0.8,
      roughness: 0.1
    });
    const gem = new THREE.Mesh(gemGeo, gemMat);
    gem.position.set(x, 0.85, z);

    // Glowing Halo Ring around Gem
    const haloGeo = new THREE.TorusGeometry(0.55, 0.03, 8, 16);
    const haloMat = new THREE.MeshBasicMaterial({ color: 0x00ffff });
    const halo = new THREE.Mesh(haloGeo, haloMat);
    halo.rotation.x = Math.PI / 2;
    gem.add(halo);

    this.worldGroup.add(gem);
    this.gems.push({
      mesh: gem,
      x: x,
      z: z,
      lane: laneIndex,
      initialY: 0.85,
      rotationSpeed: 0.05
    });
  }


 resize(width,height){this.camera.aspect=width/height;this.camera.updateProjectionMatrix();this.renderer.setSize(width,height,false);}
 sync(s){
  if(!this.courseMeshes){this.courseMeshes=s.objects.map(o=>{
   if(o.type==='coin'){this.createGem(o.lane+1,o.z);return this.gems[this.gems.length-1].mesh;}
   this.createObstacle(o.lane+1,o.z,o.type==='block'?'LASER_BARRIER':'ELECTRIC_ARC');
   const mesh=this.obstacles[this.obstacles.length-1].mesh;mesh.scale.x=.84;if(o.type==='barrier')mesh.scale.y=1.73;return mesh;
  });}
  const active=s.state==='RUNNING';const t=s.distance;
  this.playerGroup.position.set(-s.x*2.6,.14+s.y*1.6,0);
  this.playerGroup.rotation.z=(s.target-s.x)*.18;
  this.playerGroup.rotation.y=(s.target-s.x)*.12;
  this.riderGroup.rotation.z=(s.target-s.x)*-.12;
  this.shieldMat.opacity=s.shield?.17:0;
  this.magnetMat.opacity=s.upgrade==='magnet'?.35:0;
  this.magnetRing.rotation.z=t*.05;
  this.flameL.scale.y=this.flameR.scale.y=active?1+Math.sin(t*6)*.2:.4;
  this.playerLight.position.x=this.underGlowLight.position.x=-s.x*2.6;
  this.playerLight.position.y=2.2+s.y*1.6;
  this.floorGrid.position.z=120-(t*1.4%4);
  this.tunnelSegments.forEach((g,i)=>{g.position.z=i*12-(t*1.4%12);});
  s.objects.forEach((o,i)=>{const mesh=this.courseMeshes[i];mesh.visible=!o.hit&&o.z-t> -3&&o.z-t<180;mesh.position.z=(o.z-t)*1.4;
   if(o.type==='coin'){mesh.rotation.y=t*.09+i*.4;mesh.rotation.z=Math.sin(t*.1+i)*.12;mesh.position.y=1.05;}
   else mesh.position.y=.14;
  });
  this.playerGroup.visible=s.invulnerable<=0||Math.floor(t*12)%2===0;
  this.renderer.render(this.scene,this.camera);
 }
}
window.MetroNeonScene=MetroNeonScene;
})();

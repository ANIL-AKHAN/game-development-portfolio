/* Metro Drift A: bağımsız tarayıcı demosu. Dış bağımlılık ve ağ isteği yok. */
'use strict';
(() => {
 const $ = id => document.getElementById(id), canvas=$('world');
 const scene=new window.MetroNeonScene(canvas,$('game'));
 const Model=window.MetroRunModel;
 const STEP=1/120, FINISH=Model.FINISH, STORAGE='metro-drift-a-demo-v1';
 const TYPES={shield:['Kalkan','Bir çarpışmayı engeller.'],magnet:['Mıknatıs','Yakındaki çipleri çeker.'],double:['Çip Çarpanı','Topladığın çipler 8 saniye boyunca ×2.']};
 let width=390,height=844,ratio=1,session,gesture=null,last=0,acc=0,frame=0;
 let saved={best:0,wallet:0,lastRun:null},storageOK=true;
 try {const v=JSON.parse(localStorage.getItem(STORAGE)); if(v&&Number.isSafeInteger(v.best)&&v.best>=0&&Number.isSafeInteger(v.wallet)&&v.wallet>=0)saved={best:v.best,wallet:v.wallet,lastRun:typeof v.lastRun==='string'?v.lastRun:null};}catch{storageOK=false;}
 function makeSession(){return Model.create();}
 function setState(state){session.state=state;gesture=null;acc=0;renderMenu();updateHUD();}
 function command(action){return Model.command(session,action);}
 function update(dt){const s=session;
  if(s.state==='COUNTDOWN'){s.countdown-=dt;$('sheet').querySelector('h2').textContent=String(Math.max(1,Math.ceil(s.countdown)));if(s.countdown<=0)setState('RUNNING');return;}
  Model.step(s,dt);if(s.state==='RESULT'&&!s.paid){settle();setState('RESULT');}
 }
 function score(){return Math.floor(session.distance)+session.chips*10;}
 function settle(){const s=session;if(s.paid)return;s.paid=true;if(saved.lastRun===s.id)return;saved={best:Math.max(saved.best,score()),wallet:saved.wallet+s.chips,lastRun:s.id};try{localStorage.setItem(STORAGE,JSON.stringify(saved));}catch{storageOK=false;}}
 function finish(won,reason){session.reason=reason;session.won=won;settle();setState('RESULT');}
 function pause(){if(!['RUNNING','COUNTDOWN'].includes(session.state))return;session.resumeState='RUNNING';setState('PAUSED');}
 function beginCountdown(){session.countdown=3;setState('COUNTDOWN');}
 function updateHUD(){const s=session;$('score').textContent=score();$('chips').textContent=String(s.chips);$('destination').textContent='BİTİŞE';$('distance').textContent=`${Math.ceil(Math.max(0,FINISH-s.distance))} m`;$('progress').max=FINISH;$('progress').value=s.distance;
 $('ability').textContent=Object.entries(s.effects).filter(([k,v])=>v>0).map(([k,v])=>`${TYPES[k][0]} · ${Math.ceil(v)} sn`).join('  /  ');$('pause').disabled=!['RUNNING','COUNTDOWN'].includes(s.state);}
 function renderMenu(){const s=session,overlay=$('overlay'),sheet=$('sheet');overlay.dataset.state=s.state;overlay.hidden=s.state==='RUNNING';if(overlay.hidden)return;
  if(s.state==='READY')sheet.innerHTML=`<div class="kicker">KADIKÖY / PERON 01</div><h1>METRO<br><span>DRIFT.</span></h1><span class="preview-badge">01 İSTASYON / 360 METRE</span><div class="instructions"><b>↔</b><span>Ekranda sağa / sola kaydır.<br>Şerit değiştir, bloklardan kaç.</span><b>↑</b><span>Yukarı kaydır, kaykay hareketi yap.<br>Rampalara çık, yoldaki güçleri topla.</span></div><button class="primary" id="start">KOŞUYA BAŞLA →</button><p class="fine">Bilgisayar: ← → / A D · Zıpla: ↑ / W / Boşluk<br>Yerel rekor: ${saved.best} · Cüzdan: ${saved.wallet} çip<br>Kaydırma demosu · Yerel rekor</p>`;
  if(s.state==='PAUSED')sheet.innerHTML='<div class="kicker">AKIŞ BEKLEYEBİLİR</div><h2>Koşu duraklatıldı.</h2><p>Hazır olduğunda devam et. Hareket başlamadan önce üç saniyen var.</p><button class="primary" id="resume">DEVAM ET →</button>';
  if(s.state==='COUNTDOWN')sheet.innerHTML=`<div class="kicker">HAZIR OL</div><h2>3</h2><p>Birazdan koşu devam edecek.</p>`;
  if(s.state==='RESULT')sheet.innerHTML=`<div class="kicker">${s.won?'ROTA TAMAMLANDI':'BİR KOŞU DAHA?'}</div><h2>${s.won?'Akışı yakaladın.':'Rota burada bitti.'}</h2><p>${s.reason}</p><div class="stats"><div><small>KOŞU SKORU</small><strong>${score()}</strong></div><div><small>MESAFE</small><strong>${Math.floor(s.distance)} m</strong></div><div><small>BU KOŞUDA</small><strong>+${s.chips} çip</strong></div><div><small>YEREL REKOR</small><strong>${saved.best}</strong></div></div><button class="primary" id="restart">YENİDEN KOŞ →</button><button class="secondary" id="menu">ANA MENÜ</button><p class="fine">Cüzdan: ${saved.wallet} çip · ${storageOK?'Bu tarayıcıda saklanır.':'Kalıcı kayıt kullanılamıyor; yalnız bu oturumda.'}</p>`;
  const bind=(id,fn)=>{const el=$(id);if(el)el.onclick=fn;};
  bind('start',()=>{if(!scene.assetReady)return;setState('RUNNING');$('gesture').focus({preventScroll:true});});
  if($('start')){$('start').disabled=!scene.assetReady;$('start').textContent=scene.assetError?'MODEL YÜKLENEMEDİ':scene.assetReady?'KOŞUYA BAŞLA →':'KAYKAYCI HAZIRLANIYOR…';}
  bind('restart',()=>{session=makeSession();setState('RUNNING');$('gesture').focus({preventScroll:true});});
  bind('menu',()=>{session=makeSession();setState('READY');});bind('resume',beginCountdown);
  if(s.state!=='COUNTDOWN')sheet.querySelector('.primary:not(:disabled),.card')?.focus({preventScroll:true});
 }
 function resize(){const b=canvas.getBoundingClientRect();width=b.width;height=b.height;scene.resize(width,height);}
 function draw(){scene.sync(session);}
 $('gesture').addEventListener('pointerdown',e=>{if(session.state!=='RUNNING'||gesture||!e.isPrimary||e.button!==0)return;gesture={id:e.pointerId,x:e.clientX,y:e.clientY,used:false};$('gesture').setPointerCapture(e.pointerId);});
 $('gesture').addEventListener('pointermove',e=>{if(!gesture||gesture.id!==e.pointerId||gesture.used)return;const dx=e.clientX-gesture.x,dy=e.clientY-gesture.y,threshold=width*.065;
  if(Math.max(Math.abs(dx),Math.abs(dy))<threshold)return;
  if(Math.abs(dx)>Math.abs(dy)*1.2){gesture.used=true;command(dx<0?'left':'right');}
  else if(Math.abs(dy)>Math.abs(dx)*1.2){gesture.used=true;if(dy<0)command('jump');}
 });
 for(const event of ['pointerup','pointercancel','lostpointercapture'])$('gesture').addEventListener(event,e=>{if(gesture?.id===e.pointerId)gesture=null;});
 document.addEventListener('keydown',e=>{const map={ArrowLeft:'left',a:'left',A:'left',ArrowRight:'right',d:'right',D:'right',ArrowUp:'jump',w:'jump',W:'jump',' ':'jump'};if(e.key==='Escape'){pause();return;}if(session.state==='RUNNING'&&map[e.key]){e.preventDefault();if(!e.repeat)command(map[e.key]);}});
 $('pause').onclick=pause;window.addEventListener('blur',pause);document.addEventListener('visibilitychange',()=>{if(document.hidden)pause();});window.addEventListener('resize',resize);
 function loop(t){const dt=last?Math.min((t-last)/1000,.1):0;last=t;frame++;acc+=dt;while(acc>=STEP){acc-=STEP;update(STEP);}updateHUD();draw();requestAnimationFrame(loop);}
 canvas.addEventListener('metro-assets-ready',()=>{if(session?.state==='READY')renderMenu();});
 session=makeSession();resize();setState('READY');requestAnimationFrame(loop);
 // Salt-okunur durum: otomatik inceleme oyun girdileriyle aynı komut yolunu kullanır.
 window.metroDemo=Object.freeze({snapshot:()=>({state:session.state,assetReady:scene.assetReady,assetError:scene.assetError,distance:session.distance,x:session.x,y:session.y,target:session.target,vy:session.vy,jumpCount:session.jumpCount,jumpElapsed:session.jumpElapsed,landing:session.landing,presentation:scene.pose?{...scene.pose}:null,score:score(),chips:session.chips,upgrade:session.upgrade,shield:session.shield,grounded:session.grounded,surfaceId:session.surfaceId,effects:{...session.effects},collected:{...session.collected},roofDistance:session.roofDistance,wallet:saved.wallet,best:saved.best,objects:session.objects.filter(o=>!o.hit).map(o=>({...o}))})});
})();

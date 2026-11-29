/* Deterministic runner rules: elevated surfaces, gravity, collision and pickups.
 * Canonical units are independent of the scene's presentation scale. */
'use strict';
(() => {
 const FINISH=360,GRAVITY=20,JUMP_SPEED=7.4;
 const POWER_SECONDS={magnet:8,double:8,shield:12};
 function course(){const a=[];
  const platform=(lane,z,length,height)=>a.push({type:'platform',lane,z,length,ramp:8,height});
  platform(0,30,32,1.05);platform(1,94,28,1.2);platform(-1,158,28,.9);platform(0,226,30,1.15);platform(1,294,30,1.2);
  const coins=(lane,zs,y=0)=>zs.forEach(z=>a.push({type:'coin',lane,z,y}));
  coins(0,[12,16,20,24]);coins(0,[42,46,50,54,58],1.05);coins(-1,[68,71,74]);coins(1,[104,108,112,116],1.2);coins(0,[136,140,144]);coins(-1,[169,173,177,181],.9);coins(1,[204,208,212]);coins(0,[238,242,246,250],1.15);coins(-1,[274,278,282]);coins(1,[306,310,314,318],1.2);coins(-1,[334,338,342]);
  for(const [lane,z,type,height] of [[-1,78,'barrier',.65],[0,132,'block',2.5],[-1,202,'barrier',.65],[1,268,'block',2.5],[0,342,'barrier',.65]])a.push({type,lane,z,height,y:0});
  for(const [power,lane,z,y] of [['magnet',0,18,0],['shield',0,48,1.05],['double',1,110,1.2],['shield',0,140,0],['magnet',-1,174,.9],['double',1,210,0],['magnet',0,244,1.15],['shield',-1,280,0],['double',1,312,1.2]])a.push({type:'power',power,lane,z,y});
  return a.map((o,id)=>({...o,id,hit:false}));
 }
 function create(){return {id:globalThis.crypto?.randomUUID?.()||`${Date.now()}-${Math.random()}`,state:'READY',distance:0,time:0,x:0,target:0,y:0,vy:0,grounded:true,surfaceId:null,surfaceSlope:0,jumpCount:0,jumpElapsed:0,trickActive:false,landing:0,chips:0,shield:false,effects:{magnet:0,double:0,shield:0},collected:{magnet:0,double:0,shield:0},invulnerable:0,paid:false,objects:course(),reason:'',won:false,roofDistance:0,platformLandings:0,countdown:0};}
 function surfaceAt(s,x,z){let result={height:0,slope:0,id:null};
  for(const o of s.objects){if(o.type!=='platform'||Math.abs(x-o.lane)>.44||z<o.z||z>o.z+o.length)continue;
   const progress=Math.min(1,(z-o.z)/o.ramp),height=o.height*progress;
   if(height>=result.height)result={height,slope:progress<1?o.height/o.ramp:0,id:o.id};
  }return result;
 }
 function command(s,action){if(s.state!=='RUNNING')return false;
  if(action==='jump'){if(!s.grounded)return false;s.grounded=false;s.vy=JUMP_SPEED;s.jumpCount++;s.jumpElapsed=0;s.trickActive=true;s.landing=0;return true;}
  if(!['left','right'].includes(action)||Math.abs(s.x-s.target)>.001)return false;
  const next=Math.max(-1,Math.min(1,s.target+(action==='left'?-1:1)));if(next===s.target)return false;s.target=next;return true;
 }
 function swept(from,to,lo,hi){let enter=0,exit=1;for(let k=0;k<3;k++){
  const d=to[k]-from[k];if(Math.abs(d)<1e-10){if(from[k]<lo[k]||from[k]>hi[k])return false;continue;}
  let a=(lo[k]-from[k])/d,b=(hi[k]-from[k])/d;if(a>b)[a,b]=[b,a];enter=Math.max(enter,a);exit=Math.min(exit,b);if(enter>exit)return false;
 }return enter<=1&&exit>=0;}
 function finish(s,won,reason){s.state='RESULT';s.won=won;s.reason=reason;}
 function hit(s,reason){if(s.invulnerable>0)return true;if(s.effects.shield>0){s.effects.shield=0;s.shield=false;s.invulnerable=1;return true;}finish(s,false,reason);return false;}
 function land(s,height,id){if(!s.grounded){s.landing=.18;if(id!==null)s.platformLandings++;}s.grounded=true;s.y=height;s.vy=0;s.trickActive=false;}
 function step(s,dt){if(s.state!=='RUNNING')return;
  s.time+=dt;s.landing=Math.max(0,s.landing-dt);s.invulnerable=Math.max(0,s.invulnerable-dt);
  for(const k of Object.keys(s.effects))s.effects[k]=Math.max(0,s.effects[k]-dt);s.shield=s.effects.shield>0;
  const speed=s.distance<180?12:15,prevX=s.x,prevY=s.y,prevZ=s.distance,wasGrounded=s.grounded;
  const prev=[prevX,prevY+.5,prevZ];s.distance=Math.min(FINISH,s.distance+speed*dt);
  const delta=s.target-s.x;s.x+=Math.sign(delta)*Math.min(Math.abs(delta),dt/.18);
  let surface=surfaceAt(s,s.x,s.distance);
  // Ramp ascent must be continuous. A lateral approach into the raised solid is a collision.
  const permittedRise=speed*dt*.18+.008;
  if(s.grounded){
   if(surface.height>s.y+permittedRise){
    if(!hit(s,'Yükseltilmiş platformun yanına çarptın. Ön rampadan çıkabilir veya üstüne zıplayabilirsin.'))return;
    s.x=prevX;s.target=Math.round(prevX);surface=surfaceAt(s,s.x,s.distance);
   }
   if(surface.height>=s.y-.025&&surface.height<=s.y+permittedRise){s.y=surface.height;s.vy=0;}
   else if(surface.height<s.y-.025){s.grounded=false;s.trickActive=false;s.vy=0;}
  }
  if(!s.grounded){
   const before=s.y;s.y+=s.vy*dt-GRAVITY*.5*dt*dt;s.vy-=GRAVITY*dt;
   if(s.trickActive)s.jumpElapsed+=dt;
   if(s.vy<=0&&before>=surface.height-.001&&s.y<=surface.height)land(s,surface.height,surface.id);
   else if(surface.id!==null&&s.y<surface.height-.025&&before<surface.height-.01){
    if(!hit(s,'Platformun yanına çarptın. Tahtanın platform seviyesini aşması gerekiyor.'))return;
    s.x=prevX;s.target=Math.round(prevX);surface=surfaceAt(s,s.x,s.distance);
   }
   if(s.y<0)land(s,0,null);
  }
  s.surfaceId=s.grounded?surface.id:null;s.surfaceSlope=s.grounded?surface.slope:0;
  if(s.grounded&&surface.id!==null)s.roofDistance+=s.distance-prevZ;
  const current=[s.x,s.y+.5,s.distance];
  for(const o of s.objects){
   if(o.hit||o.type==='platform'||o.z<s.distance-3||o.z>s.distance+4)continue;
   if(o.type==='coin'||o.type==='power'){
    const magnet=o.type==='coin'&&s.effects.magnet>0,radius=magnet?1.45:o.type==='coin'?.37:.40,vertical=magnet?1.6:.65,center=(o.y||0)+.55;
    if(swept(prev,current,[o.lane-radius,center-vertical,o.z-.55],[o.lane+radius,center+vertical,o.z+.55])){
     o.hit=true;if(o.type==='coin')s.chips+=s.effects.double>0?2:1;
     else {s.effects[o.power]=POWER_SECONDS[o.power];s.collected[o.power]++;s.shield=s.effects.shield>0;}
    }
   }else if(swept(prev,current,[o.lane-.52,(o.y||0)-.5,o.z-.65],[o.lane+.52,(o.y||0)+o.height+.5,o.z+.65])){
    if(!hit(s,`${o.type==='block'?'Yüksek bakım kasası':'Alçak bariyer'} ile çarpıştın. ${o.type==='block'?'Şerit değiştirerek kaçabilirsin.':'Zıpla veya şerit değiştir.'}`))return;o.hit=true;
   }
  }
  s.shield=s.effects.shield>0;
  if(s.distance>=FINISH)finish(s,true,'İstasyon rotasını tamamladın. Rampalar ve yol güçleriyle yeni bir rota dene.');
 }
 function score(s){return Math.floor(s.distance)+s.chips*10;}
 window.MetroRunModel=Object.freeze({create,command,step,surfaceAt,score,FINISH,POWER_SECONDS});
})();

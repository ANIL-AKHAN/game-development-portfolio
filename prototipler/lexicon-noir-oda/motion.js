// SVG parçaları doğrudan dönüştürülür. Durum görselleri değiştirilmez.
import {poseCurtain} from './art-direction.js';
export class RoomMotion {
  constructor(root){
    this.root=root;this.gsap=window.gsap;if(!this.gsap)throw new Error('Yerel hareket kütüphanesi yüklenemedi.');
    this.models=new Map();this.jobs=new Map();this.angle=0;this.speed=0;this.elapsed=0;this.clockKick=0;
    this.reduceQuery=matchMedia('(prefers-reduced-motion: reduce)');this.reduced=this.reduceQuery.matches;
    this.reduceQuery.addEventListener('change',e=>{this.reduced=e.matches;if(this.reduced){this.speed=0;for(const job of this.jobs.values()){job.progress(1);job.kill();}this.jobs.clear();}});
    this.continents=[
      [[-165,65],[-125,72],[-80,52],[-55,48],[-80,15],[-103,23],[-120,49]],
      [[-79,12],[-48,-2],[-35,-15],[-56,-52],[-70,-37],[-76,-5]],
      [[-18,35],[11,38],[36,31],[49,8],[35,-17],[18,-35],[9,-8],[-12,8]],
      [[-10,37],[-1,59],[25,70],[52,58],[105,72],[153,53],[143,34],[116,21],[104,1],[77,9],[55,31],[30,42]],
      [[112,-12],[137,-10],[154,-28],[132,-39],[115,-30]],
      [[-51,60],[-43,82],[-20,75],[-31,59]]
    ];
    const land=root.querySelector('#globeLand');this.land=this.continents.map(()=>{const path=document.createElementNS('http://www.w3.org/2000/svg','path');land.append(path);return path;});
    this.ticker=(_,delta)=>this.tick(Math.min(delta/1000,.05));this.gsap.ticker.add(this.ticker);
    this.visibility=()=>{this.gsap.globalTimeline.paused(document.hidden);};document.addEventListener('visibilitychange',this.visibility);
    this.drawGlobe();
  }
  node(id){return this.root.querySelector('#part-'+id);}
  model(id,px=0,py=0){if(!this.models.has(id))this.models.set(id,{x:0,y:0,r:0,sx:1,sy:1,px,py});return this.models.get(id);}
  apply(id){const m=this.models.get(id),n=this.node(id);if(!n||!m)return;if(id==='curtainLeft'||id==='curtainRight')poseCurtain(this.root,id,m.fold??0);n.setAttribute('transform',`translate(${m.x} ${m.y}) translate(${m.px} ${m.py}) rotate(${m.r}) scale(${m.sx} ${m.sy}) translate(${-m.px} ${-m.py})`);}
  stop(id){const old=this.jobs.get(id);if(old){old.kill();this.jobs.delete(id);}}
  to(id,vars,immediate=false,px=0,py=0){this.stop(id);const m=this.model(id,px,py);if(immediate||this.reduced){Object.assign(m,vars);this.apply(id);return;}
    this.jobs.set(id,this.gsap.to(m,{...vars,duration:.58,ease:'power2.inOut',overwrite:true,onUpdate:()=>this.apply(id),onComplete:()=>this.jobs.delete(id)}));
  }
  wiggle(id,{r=5,x=0,y=0,px=0,py=0}={}){this.stop(id);const m=this.model(id,px,py);if(this.reduced)return;
    const job=this.gsap.timeline({onUpdate:()=>this.apply(id),onComplete:()=>this.jobs.delete(id)});
    job.to(m,{r,x,y,duration:.15,ease:'power2.out'}).to(m,{r:-r*.45,x:-x*.25,y:0,duration:.22,ease:'sine.inOut'}).to(m,{r:0,x:0,y:0,duration:.36,ease:'power2.out'});this.jobs.set(id,job);
  }
  sync(state,immediate=false){
    const prev=this.lastState||{};
    if(prev.lamp!==state.lamp||immediate){this.gsap.to(this.root.querySelector('#lampGlow'),{attr:{opacity:state.lamp?1:0},duration:immediate||this.reduced?0:.3,overwrite:true});if(!immediate)this.wiggle('chain',{r:13,px:42,py:-94});}
    if(prev.curtain!==state.curtain||immediate){this.to('curtainLeft',{fold:state.curtain?1:0},immediate);this.to('curtainRight',{fold:state.curtain?1:0},immediate);}
    if(prev.drawer!==state.drawer||immediate)this.to('drawer',{y:state.drawer?34:0,x:state.drawer?7:0},immediate);
    if(prev.cabinet!==state.cabinet||immediate){this.to('doorLeft',{sx:state.cabinet?0.16:1},immediate);this.to('doorRight',{sx:state.cabinet?0.16:1},immediate);}
    if(prev.chest!==state.chest||immediate)this.to('chestLid',{r:state.chest?-48:0},immediate,-49,-15);
    this.lastState={...state};
  }
  trigger(id){
    if(id==='globe'){if(this.reduced){this.angle+=.8;this.drawGlobe();}else this.speed=Math.min(this.speed+4.5,12);return;}
    if(id==='clock'){this.clockKick=1;return;}
    if(id.startsWith('books-')){this.wiggle(id,{r:0,x:0,y:-14});return;}
    const presets={chair:{r:2,px:0,py:65},cup:{r:-4,py:18},ink:{r:3},pencils:{r:7,py:-8},plant:{r:3,px:0,py:-15},flowers:{r:4},vase:{r:3,py:31},frame:{r:5},portrait:{r:5,py:-39},frameShelf:{r:3,py:64},bust:{r:2},deskBooks:{r:0,x:8},windowBooks:{r:0,x:-8},cabinetBooks:{r:3},paper:{r:-2,y:-4},note:{r:0,y:-6},fabric:{r:-2,y:-7}};
    if(id==='pencils')this.wiggle('pencilTips',{r:9,py:-7});else if(presets[id])this.wiggle(id,presets[id]);
  }
  tick(dt){if(document.hidden)return;this.elapsed+=dt;
    if(this.speed>.008){const next=this.speed*Math.exp(-1.2*dt);this.angle+=(this.speed-next)/1.2;this.speed=next;this.drawGlobe();}else this.speed=0;
    if(!this.reduced){const m=this.model('pendulum',0,46);m.r=Math.sin(this.elapsed*3.3)*(8+this.clockKick*13);this.clockKick*=Math.exp(-3*dt);this.apply('pendulum');}
    if(Math.floor(this.elapsed)!==this.lastSecond){this.lastSecond=Math.floor(this.elapsed);const now=new Date();this.to('hourHand',{r:(now.getHours()%12)*30+now.getMinutes()*.5+40},true);this.to('minuteHand',{r:now.getMinutes()*6+now.getSeconds()*.1-10},true);}
  }
  drawGlobe(){const radius=46;for(let i=0;i<this.continents.length;i++){
    let points=this.continents[i].map(([lo,la])=>{const lat=la*Math.PI/180,lon=lo*Math.PI/180+this.angle;return [Math.cos(lat)*Math.sin(lon),-Math.sin(lat),Math.cos(lat)*Math.cos(lon)];});
    const clipped=[];for(let j=0;j<points.length;j++){const a=points[j],b=points[(j+1)%points.length];if(a[2]>=0)clipped.push(a);if((a[2]>=0)!==(b[2]>=0)){const t=a[2]/(a[2]-b[2]);clipped.push([a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t,0]);}}
    this.land[i].setAttribute('d',clipped.length>2?clipped.map((p,j)=>(j?'L':'M')+(p[0]*radius).toFixed(2)+' '+(p[1]*radius).toFixed(2)).join(' ')+'Z':'');
  }}
  reset(state){for(const job of this.jobs.values())job.kill();this.jobs.clear();for(const [id,m]of this.models){Object.assign(m,{x:0,y:0,r:0,sx:1,sy:1});this.apply(id);}this.speed=0;this.angle=0;this.drawGlobe();this.sync(state,true);}
  destroy(){this.gsap.ticker.remove(this.ticker);document.removeEventListener('visibilitychange',this.visibility);for(const job of this.jobs.values())job.kill();}
}

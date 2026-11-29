/* Yalnız sunum: skor, zıplama fiziği ve çarpışma bu modülden etkilenmez. */
'use strict';
(() => {
 const clamp=v=>Math.max(0,Math.min(1,v)),smooth=v=>v*v*(3-2*v);
 const names=['Kickflip','360 Shove-it','Heelflip'];
 function sample(s){
  const airborne=s.trickActive!==undefined?s.trickActive:(s.y>.0001||s.vy>0),p=airborne?clamp(s.jumpElapsed/.74):0;
  const kind=Math.max(0,s.jumpCount-1)%names.length,turn=airborne?smooth(clamp((p-.08)/.78)):0;
  const tuck=airborne?Math.sin(Math.PI*p)**2:0,landing=s.landing>0?Math.sin(Math.PI*clamp(s.landing/.18)):0;
  const pop=airborne&&p<.18?Math.sin(Math.PI*p/.18):0;
  return {airborne,progress:p,trick:airborne?names[kind]:null,
   roll:airborne?(kind===0?turn*Math.PI*2:kind===2?-turn*Math.PI*2:0):0,
   yaw:kind===1?turn*Math.PI*2:0,pitch:airborne?Math.sin(p*Math.PI*2)*.13+pop*.14:0,
   bodyLift:tuck*.10-pop*.035-landing*.055,boardLift:tuck*.025,
   footLift:tuck*.38,pop,tuck,landing};
 }
 window.MetroSkatePose=Object.freeze({sample});
})();

// B referansındaki ahşap, kumaş ve seramik dilini ortak malzemelerle uygular.
const P=(d,fill,extra='')=>`<path d="${d}" fill="${fill}" ${extra}/>`;
const E=(cx,cy,rx,ry,fill,extra='')=>`<ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}" fill="${fill}" ${extra}/>`;
const R=(x,y,w,h,fill,extra='')=>`<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="3" fill="${fill}" ${extra}/>`;
const G=(id,s)=>`<g id="part-${id}">${s}</g>`;
const leg=(x,y,h=195)=>`<g transform="translate(${x} ${y})">${P(`M-15 0Q-22 17 -12 32L-9 47Q-18 60 -10 76L-8 ${h-15}Q-15 ${h} 0 ${h+4}Q18 ${h} 8 ${h-15}L12 76Q21 60 10 46L12 31Q22 14 15 0Z`,'url(#wood)')}${E(0,37,15,8,'url(#gold)')}${P(`M-6 78L-5 ${h-17}`,'none','stroke="#efb363" stroke-width="4" opacity=".6"')}</g>`;
export const deskMarkup=`<g id="deskFurniture">
${E(680,775,333,42,'#173243','stroke="none" opacity=".23"')}
${leg(883,532,171)}${leg(968,513,154)}
${P('M408 562L566 603L565 749L422 715Z','url(#wood)')}
${P('M430 592L548 621L547 720L441 696Z','#bd7949','stroke="#edb76c" stroke-width="3"')}
${P('M448 620L528 639L528 691L452 673Z','none','stroke="#8d5139" stroke-width="2"')}
${P('M572 607L865 539L863 577L571 647Z','url(#wood)')}
${P('M602 609L836 555L834 574L602 628Z','#b36c42','stroke="#edb064" stroke-width="2"')}
${E(708,594,13,4,'url(#gold)','transform="rotate(-13 708 594)"')}
${leg(588,601,180)}${leg(407,566,181)}
${P('M351 529L850 454L1020 505L1020 528L586 632L352 579Z','#93553c','stroke-width="5"')}
${P('M352 529L850 454L1020 505L586 612L352 562Z','url(#wood)','stroke-width="5"')}
${P('M365 530L850 467L995 507L585 598Z','#879163','stroke="#e7b56b" stroke-width="4"')}
${P('M370 532L849 472L978 508L585 591Z','url(#deskLeather)','stroke-width="1.5" stroke="#536c58"')}
${P('M355 561L586 612L1019 506','none','stroke="#f4c37c" stroke-width="5"')}
${P('M360 573L585 625L1008 526','none','stroke="#6c4738" stroke-width="2"')}
</g>`;

function lamp(){return E(0,22,43,12,'#2b3d39','stroke="none" opacity=".22"')+E(0,18,39,10,'url(#brass)')+E(0,12,32,8,'url(#gold)')+P('M-24 10Q-18 2 -10 -1L-8 -9H9L11 0Q22 3 27 10Z','url(#brass)')+P('M-5 -6L-5 -103Q-6 -119 -24 -121L-32 -121V-130L-21 -130Q8 -130 8 -103L7 -6Z','url(#brass)')+E(1,-34,10,6,'url(#gold)')+E(1,-39,8,4,'#f5d07d')+P('M-2 -51V-95','none','stroke="#fff1ac" stroke-width="2.5"')+G('lampShade',P('M-61 -92Q-62 -128 -37 -139Q-6 -151 31 -139Q57 -128 64 -100L65 -89Z','url(#lampGreen)','stroke-width="3"')+E(2,-90,63,9,'#e6d777','stroke-width="2.5"')+E(3,-90,47,4,'#fff1b5','stroke="none"')+P('M-47 -106Q-40 -131 -17 -133L-22 -116Z','#c0d779','stroke="none" opacity=".7"')+P('M16 -139Q39 -132 48 -105L37 -101Q26 -125 16 -139Z','#337e42','stroke="none" opacity=".55"')+E(-44,-112,5,5,'#83b951','stroke="#4f843e" stroke-width="1.5"'))+G('chain',P('M42 -94V-39','none','stroke="#c99647" stroke-width="2.5"')+P('M44 -90V-41','none','stroke="#fce2a0" stroke-width="1"')+E(42,-35,4,6,'url(#gold)','stroke-width="2"'));}
function chair(){return E(0,57,90,15,'#183f4c','stroke="none" opacity=".22"')+
P('M-43 -52Q-56 12 -78 64L-62 68Q-35 11 -24 -44M48 -57Q66 8 87 60L102 57Q81 -4 65 -65','url(#wood)','stroke-width="4"')+
P('M-62 -57L-87 22L-74 27L-42 -48M31 -66L48 17L61 14L49 -67','url(#wood)','stroke-width="3"')+
P('M-69 -28Q-6 -14 66 -35','none','stroke="#b87945" stroke-width="10"')+
P('M-72 -98Q-17 -126 65 -114Q98 -109 94 -88Q76 -48 -19 -39Q-78 -39 -89 -60Q-103 -80 -72 -98Z','url(#wood)','stroke-width="4"')+
P('M-70 -96Q-10 -119 61 -108Q82 -103 78 -88Q56 -60 -19 -53Q-66 -51 -78 -65Q-88 -81 -70 -96Z','url(#cushion)','stroke="#8e5348" stroke-width="2"')+
P('M-57 -89Q-9 -103 48 -98M-13 -101L-8 -62','none','stroke="#e6a58a" stroke-width="2" opacity=".6"')+
E(-10,-81,3,2,'#a3544f','stroke="none"')+
P('M-64 -89L-46 -248M65 -106L95 -269','none','stroke="#654536" stroke-width="15"')+
P('M-64 -89L-46 -248M65 -106L95 -269','none','stroke="url(#wood)" stroke-width="10"')+
[-22,9,40,69].map((x,i)=>P(`M${x-8} -103L${x+13} ${-242-i*5}`,'none','stroke="#704b35" stroke-width="11"')+P(`M${x-9} -105L${x+12} ${-242-i*5}`,'none','stroke="url(#edge)" stroke-width="7"')).join('')+
P('M-56 -251Q-35 -279 21 -292Q76 -307 105 -287Q117 -277 104 -266Q52 -283 -31 -231Q-49 -219 -57 -233Z','url(#wood)','stroke-width="4"')+
P('M-46 -251Q7 -286 65 -289Q86 -290 100 -281','none','stroke="#f3bd72" stroke-width="4"')+
P('M-82 -90L-92 -136Q-94 -150 -76 -151L-35 -141L-15 -145M75 -113L92 -153Q99 -168 112 -159','none','stroke="#674738" stroke-width="14"')+
P('M-82 -90L-92 -136Q-94 -150 -76 -151L-35 -141L-15 -145M75 -113L92 -153Q99 -168 112 -159','none','stroke="url(#edge)" stroke-width="9"');}
function cup(){let flower='';for(let i=0;i<6;i++){const a=i*Math.PI/3;flower+=E(Math.cos(a)*8,-9+Math.sin(a)*8,3.4,6.3,'#d7745d',`stroke="none" transform="rotate(${i*60-90} ${Math.cos(a)*8} ${-9+Math.sin(a)*8})"`);}return E(1,19,38,8,'#293e43','stroke="none" opacity=".2"')+E(0,15,36,9,'url(#ceramic)')+E(0,14,26,4,'none','stroke="#c5a778" stroke-width="1.4"')+P('M23 -25Q48 -32 43 -12Q40 2 25 1','none','stroke="#ad885d" stroke-width="9"')+P('M23 -26Q45 -31 39 -12Q36 -2 25 -2','none','stroke="#ffe9b7" stroke-width="6"')+P('M-27 -31Q-26 -11 -21 5Q0 19 22 5Q26 -10 27 -31Z','url(#ceramic)','stroke-width="2.5"')+E(0,-31,27,7,'#b08356','stroke="#725741" stroke-width="2"')+E(0,-32,23,4,'#745d46','stroke="none"')+P('M-20 -23L-16 1','none','stroke="#fff0ce" stroke-width="3.5"')+flower+E(0,-9,3,3,'#f3c36e','stroke="none"');}
function bust(){return P('M-34 -1Q-30 -20 -14 -26L-11 -42Q-25 -57 -20 -74Q-18 -91 1 -93Q23 -91 24 -73L19 -50L10 -42L11 -27Q28 -23 34 -2Z','url(#stone)','stroke-width="2.5"')+P('M-5 -43Q-13 -20 -7 -14L-24 -8L0 -2L16 -10L7 -22L8 -42Z','#b9b396','stroke="none"')+P('M-8 -82Q-23 -65 -10 -43L-19 -50L-25 -71Q-27 -93 -4 -98Q22 -104 29 -78L19 -65L14 -82L2 -78Z','#e5d8ad','stroke-width="2.5"')+[-16,-6,4,14,22].map((x,i)=>E(x,-84+(i%2)*-8,6,7,'#e6d5a6','stroke="#acaa88" stroke-width="1.5"')).join('')+P('M8 -67L15 -60L8 -58M2 -51Q10 -47 14 -52M-6 -69L0 -70','none','stroke="#92937e" stroke-width="1.5"')+R(-38,0,78,12,'url(#stone)')+R(-42,12,86,8,'#ac9c7d')+P('M-32 3H33','none','stroke="#fff0c4" stroke-width="2"');}
function frame(w,h){const x=-w/2;return P(`M${x} 5Q${x-5} -1 ${x+4} -3L-12 -3Q-8 -12 0 -7Q8 -12 12 -3H${w/2-4}Q${w/2+5} -1 ${w/2} 5V${h-3}Q${w/2+5} ${h+3} ${w/2-4} ${h+3}H${x+4}Q${x-5} ${h+3} ${x} ${h-3}Z`,'url(#wood)','stroke-width="2.8"')+R(x+5,3,w-10,h-3,'url(#gold)','stroke="#b47b43" stroke-width="1.5"')+R(x+11,9,w-22,h-15,'#e8be7c','stroke="#8e6748" stroke-width="2"')+P(`M${x+13} ${h-10}V${h*.6}L-15 ${h*.52}V${h*.37}L-8 ${h*.27}L-2 ${h*.37}V${h*.65}L9 ${h*.47}L16 ${h*.55}V${h*.34}L22 ${h*.24}L28 ${h*.34}V${h-10}Z`,'#6b777d','stroke="none"')+P(`M${x+5} ${h-1}H${w/2-5}M${x+6} 4H${w/2-6}`,'none','stroke="#f1bb72" stroke-width="2"');}
function door(){return R(0,0,132,147,'url(#wood)','stroke-width="2.8"')+P('M13 13H35Q40 24 52 23H110V129H26Q23 120 13 119Z','#b97547','stroke="#754b3a" stroke-width="2.5"')+P('M16 17H32Q39 28 52 27H106M17 30V114','none','stroke="#e8b06a" stroke-width="2"')+P('M113 60Q99 57 102 77Q104 92 114 88','none','stroke="#6e5336" stroke-width="7"')+P('M113 59Q101 57 105 77Q107 87 114 85','none','stroke="url(#brass)" stroke-width="4"');}

export function curtainPanel(id){return `<g id="part-${id}"><path id="${id}-body" fill="url(#red)" stroke-width="3"/><path id="${id}-folds" fill="none" stroke="#8b3d4c" stroke-width="2.5" opacity=".55"/><path id="${id}-sheen" fill="none" stroke="#ffb08c" stroke-width="3" opacity=".38"/><g id="${id}-tie">${P('M16 230Q43 242 71 229L75 242Q43 258 17 243Z','url(#gold)','stroke-width="2"')}${P('M45 249Q51 253 46 280L38 300L52 304L59 281L57 250Z','url(#gold)','stroke-width="2"')}${P('M42 282L47 298M48 280L52 297','none','stroke="#a2713d" stroke-width="1.2"')}</g></g>`;}

export function poseCurtain(root,id,fold){
 const t=Math.max(0,Math.min(1,fold)),mix=(a,b)=>a+(b-a)*t;
 const top=mix(175,233),waist=mix(61,233),bottom=mix(106,233);
 root.querySelector('#'+id+'-body').setAttribute('d',`M0 0H${top}C${mix(167,233)} 88 ${mix(110,233)} 174 ${waist} 237C${mix(68,233)} 324 ${mix(85,233)} 386 ${bottom} 443Q${bottom*.5} 455 0 443Z`);
 let folds='',sheen='';for(let j=1;j<5;j++){const a=j/5;folds+=`M${top*a} 5Q${waist*a+12*(1-t)} 166 ${waist*a} 236Q${bottom*a-6} 345 ${bottom*a} 443`;sheen+=`M${top*a+5} 7Q${waist*a+19*(1-t)} 165 ${waist*a+4} 231`;}
 root.querySelector('#'+id+'-folds').setAttribute('d',folds);root.querySelector('#'+id+'-sheen').setAttribute('d',sheen);root.querySelector('#'+id+'-tie').setAttribute('opacity',1-t);
}

export function decorateScene(root){const svg=root.querySelector('#roomSvg'),defs=svg.querySelector('defs');
defs.insertAdjacentHTML('beforeend',`<linearGradient id="brass" x2="1" y2=".2"><stop stop-color="#9d6935"/><stop offset=".3" stop-color="#f5cc72"/><stop offset=".5" stop-color="#ffe1a2"/><stop offset=".72" stop-color="#cb9444"/><stop offset="1" stop-color="#a66b32"/></linearGradient><linearGradient id="lampGreen" x2="1" y2=".4"><stop stop-color="#447e34"/><stop offset=".3" stop-color="#a8c949"/><stop offset=".55" stop-color="#85b63d"/><stop offset="1" stop-color="#387d41"/></linearGradient><linearGradient id="ceramic" x2="1" y2=".3"><stop stop-color="#c4ad7b"/><stop offset=".25" stop-color="#ffe9b5"/><stop offset=".55" stop-color="#ffefc6"/><stop offset="1" stop-color="#d2af75"/></linearGradient><linearGradient id="stone" x2="1" y2=".5"><stop stop-color="#eee1b8"/><stop offset=".5" stop-color="#d8ccaa"/><stop offset="1" stop-color="#a5a58b"/></linearGradient><linearGradient id="cushion" x2="0" y2="1"><stop stop-color="#e89a80"/><stop offset=".6" stop-color="#d4836d"/><stop offset="1" stop-color="#a96359"/></linearGradient><linearGradient id="deskLeather" x2=".6" y2="1"><stop stop-color="#9ba268"/><stop offset="1" stop-color="#6d815e"/></linearGradient><pattern id="paintGrain" width="89" height="33" patternUnits="userSpaceOnUse"><path d="M4 13Q18 8 40 12T84 13M12 26Q40 20 72 25M36 5L57 5" fill="none" stroke="#693f34" stroke-width="1" opacity=".16"/><path d="M2 17Q28 14 59 17M44 29L80 29" fill="none" stroke="#ffd88b" stroke-width="1.2" opacity=".16"/></pattern><pattern id="wallPaint" width="91" height="77" patternUnits="userSpaceOnUse"><path d="M5 9L22 6L31 12M51 22L76 18M13 57L36 54L49 61M68 68L82 64" fill="none" stroke="#82b7ac" stroke-width="2.5" opacity=".08"/></pattern><filter id="contact" x="-.25" y="-.25" width="1.5" height="1.65" color-interpolation-filters="sRGB"><feDropShadow dx="1.5" dy="3.5" stdDeviation="1.7" flood-color="#163845" flood-opacity=".22"/></filter>`);
svg.querySelector(':scope > g').setAttribute('stroke-width','2.8');
const replacements={lamp:lamp(),chair:chair(),cup:cup(),bust:bust(),frame:frame(82,102),frameShelf:frame(77,66),ink:P('M-20 -3V-18Q-19 -24 -9 -25V-33H10V-25Q22 -23 22 -17V-3Q0 6 -20 -3Z','url(#sphere)','stroke-width="2.5"')+E(1,-33,13,4,'#334d58','stroke-width="2"')+P('M-13 -19L-14 -5','none','stroke="#b1c8b5" stroke-width="3"')};
for(const[id,body]of Object.entries(replacements))root.querySelector('#part-'+id).innerHTML=body;
root.querySelector('#part-doorLeft').innerHTML=door();root.querySelector('#part-doorRight').innerHTML=`<g transform="scale(-1 1)">${door()}</g>`;
const furniture=svg.querySelector(':scope > g');
furniture.insertAdjacentHTML('beforeend',`<g stroke="#27414a" stroke-width="2.8">${P('M1424 653H1723V667H1424Z','url(#wood)')}${P('M1434 666L1431 686L1447 688L1456 666M1693 666L1701 686L1718 683L1714 666Z','url(#wood)')}${P('M1433 658H1716','none','stroke="#efb96f" stroke-width="3"')}</g>`);
// Dökümlü kasnak ve pervaz çizgileri mimariyle eşyaların ayrıntı seviyesini eşitler.
svg.querySelector('[fill=\"url(#wall)\"]').insertAdjacentHTML('afterend',`<g fill="none" stroke="#7bb4ad" stroke-width="2" opacity=".3" pointer-events="none">${P('M593 509V572L941 584V488M1315 489V585L1401 588V490','none')}${P('M613 526V558L922 569V510M1332 509V569L1385 571V510','none')}</g>`);
// Kumaş iki aynalanmış kanattan oluşur; hareket motoru aynı yolları biçimlendirir.
root.querySelector('#part-curtain').innerHTML=curtainPanel('curtainLeft')+`<g transform="translate(463 0) scale(-1 1)">${curtainPanel('curtainRight')}</g>`;
poseCurtain(root,'curtainLeft',1);poseCurtain(root,'curtainRight',1);
// Ortak ahşap dokusu, statik ve hareketli bütün parçaların içinde aynı yoğunlukta kullanılır.
for(const node of [...svg.querySelectorAll('[fill="url(#wood)"],[fill="url(#edge)"],[fill="url(#floor)"]')]){const grain=node.cloneNode(false);grain.removeAttribute('id');grain.setAttribute('fill','url(#paintGrain)');grain.setAttribute('stroke','none');grain.setAttribute('pointer-events','none');node.after(grain);}
const wall=svg.querySelector('[fill="url(#wall)"]');const wash=wall.cloneNode(false);wash.setAttribute('fill','url(#wallPaint)');wash.setAttribute('stroke','none');wash.setAttribute('pointer-events','none');wall.after(wash);
for(const group of svg.querySelectorAll('[data-id] > g'))group.setAttribute('filter','url(#contact)');
// Temas gölgeleri nesnelerin ayak/kaide noktasını yüzeye bağlar.
const contacts=[['lamp',0,27,41,6],['cup',0,22,32,5],['ink',0,5,22,4],['pencils',0,14,25,5],['deskBooks',0,4,62,5],['globe',0,51,30,5],['vase',0,35,23,4],['flowers',0,28,24,4]];
for(const[id,x,y,rx,ry]of contacts){const outer=root.querySelector(`[data-id="${id}"]`);outer.insertAdjacentHTML('afterbegin',E(x,y,rx,ry,'#183e47','stroke="none" opacity=".17" pointer-events="none"'));}
}

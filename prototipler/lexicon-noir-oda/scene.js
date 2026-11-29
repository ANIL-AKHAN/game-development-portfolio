// B paletinde, tek kaynaklı ve parçalara ayrılmış SVG sahne.
import {deskMarkup} from './art-direction.js';
export const registry=[];
const outline='#173243';
const p=(d,fill,extra='')=>`<path d="${d}" fill="${fill}" ${extra}/>`;
const rect=(x,y,w,h,fill,extra='')=>`<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="3" fill="${fill}" ${extra}/>`;
const ellipse=(x,y,rx,ry,fill,extra='')=>`<ellipse cx="${x}" cy="${y}" rx="${rx}" ry="${ry}" fill="${fill}" ${extra}/>`;
const part=(id,body)=>`<g id="part-${id}">${body}</g>`;
function item(id,label,x,y,body){registry.push({id,label});return `<g data-id="${id}" role="button" tabindex="0" aria-label="${label}" transform="translate(${x} ${y})"><title>${label}</title>${part(id,body)}</g>`;}
function book(x,y,h,c,w=24){return `<g transform="rotate(${(x%3)-1} ${x+w/2} ${y})">${p(`M${x+2} ${y-h}Q${x+w/2} ${y-h-3} ${x+w} ${y-h}V${y-2}Q${x+w/2} ${y+2} ${x} ${y-1}V${y-h+4}Z`,c,'stroke-width="2"')}${p(`M${x+4} ${y-h+5}V${y-5}`,'none','stroke="#fff1bb" stroke-width="2" opacity=".4"')}${p(`M${x+w-3} ${y-h+4}V${y-5}`,'none','stroke="#253e46" stroke-width="3" opacity=".3"')}${rect(x+4,y-h+13,w-7,3,'#e6bc70','stroke="none"')}${rect(x+4,y-12,w-7,2,'#e6bc70','stroke="none"')}${rect(x+7,y-h+25,w-12,12,'#e9cb8b','stroke="none" opacity=".55"')}</g>`;}
function leaf(x,y,a){return `<g transform="translate(${x} ${y}) rotate(${a})">${p('M0 0Q-25 -33 -5 -47Q22 -37 0 0','#91aa4b')}${p('M0 -2L-5 -38','none','stroke="#426d41" stroke-width="2"')}</g>`;}
function frame(w,h){return rect(-w/2,0,w,h,'url(#gold)','stroke-width="5"')+rect(-w/2+9,9,w-18,h-18,'#e4bc7a')+p(`M${-w/2+12} ${h-14}V${h*.64}L-10 ${h*.35}L15 ${h*.6}L30 ${h*.42}L${w/2-12} ${h*.7}V${h-14}Z`,'#556b75')+ellipse(17,25,11,11,'#f8d18b','stroke="none"');}
function flowers(){let s='';for(let i=0;i<6;i++){const x=(i-2.5)*15,y=-38-(i%3)*16;s+=p(`M0 7Q${x} -10 ${x} ${y}`,'none','stroke="#57804d" stroke-width="4"');for(let k=0;k<5;k++){const a=k*1.256;s+=ellipse(x+Math.cos(a)*7,y+Math.sin(a)*7,7,7,i%2?'#ef786f':'#f4aa62','stroke="none"');}s+=ellipse(x,y,4,4,'#ffda80','stroke="none"');}return s;}
export function buildScene(){registry.length=0;
let s=`<svg id="roomSvg" width="1774" height="887" viewBox="0 0 1774 887" xmlns="http://www.w3.org/2000/svg" aria-label="Vektörel çalışma odası"><defs>
<linearGradient id="wall" x2="0" y2="1"><stop stop-color="#338f93"/><stop offset="1" stop-color="#246b75"/></linearGradient>
<linearGradient id="wood" x2="1" y2=".4"><stop stop-color="#edac59"/><stop offset=".45" stop-color="#bd713d"/><stop offset="1" stop-color="#8c4c36"/></linearGradient>
<linearGradient id="edge" x2="0" y2="1"><stop stop-color="#efb65e"/><stop offset=".4" stop-color="#cc7e40"/><stop offset="1" stop-color="#9b5038"/></linearGradient>
<linearGradient id="floor" x2="0" y2="1"><stop stop-color="#c5804c"/><stop offset="1" stop-color="#f2b773"/></linearGradient>
<linearGradient id="red" x2="1" y2="0"><stop stop-color="#a84651"/><stop offset=".35" stop-color="#ed8171"/><stop offset=".7" stop-color="#be555b"/><stop offset="1" stop-color="#f2997c"/></linearGradient>
<linearGradient id="gold" x2="1" y2="1"><stop stop-color="#ffe0a0"/><stop offset=".5" stop-color="#e7a84b"/><stop offset="1" stop-color="#aa6b31"/></linearGradient>
<linearGradient id="sky" x2="0" y2="1"><stop stop-color="#8da7d8"/><stop offset="1" stop-color="#c1c6e0"/></linearGradient>
<radialGradient id="sphere" cx=".3" cy=".25"><stop stop-color="#73c3d0"/><stop offset=".7" stop-color="#438aaf"/><stop offset="1" stop-color="#28506c"/></radialGradient>
<radialGradient id="shine"><stop stop-color="#fff1a4" stop-opacity=".65"/><stop offset="1" stop-color="#ffcc55" stop-opacity="0"/></radialGradient>
<pattern id="grain" width="67" height="21" patternUnits="userSpaceOnUse"><path d="M3 9Q22 1 61 8M12 17Q40 11 56 15" fill="none" stroke="#633c34" stroke-width="1" opacity=".18"/></pattern>
<clipPath id="globeClip"><circle cx="0" cy="0" r="47"/></clipPath>
<filter id="shadow" x="-.3" y="-.3" width="1.6" height="1.6"><feDropShadow dx="3" dy="6" stdDeviation="3" flood-color="#102b38" flood-opacity=".25"/></filter>
</defs><g stroke="${outline}" stroke-width="4" stroke-linejoin="round" stroke-linecap="round">
${rect(0,0,1774,650,'url(#wall)')}${p('M0 0L580 88V645L0 705Z','#256773')}
${p('M0 0L580 75L1774 6V36L580 108L0 26Z','#71a8ad')}${p('M0 28L580 109L1774 41','none','stroke="#9ac3bd" stroke-width="8"')}
${p('M0 650L580 605L1774 650V887H0Z','url(#floor)')}
${p('M0 625L580 588L1774 628V650L580 613L0 674Z','#42838a')}
${Array.from({length:6},(_,i)=>p(`M0 ${665+i*43}L1774 ${650+i*49}`,'none','stroke="#a56743" stroke-width="2"')).join('')}
${Array.from({length:11},(_,i)=>p(`M${80+i*154} 646L${-200+i*230} 887`,'none','stroke="#a56743" stroke-width="2"')).join('')}
${p('M25 753L978 623L1312 709L961 887L310 887Z','#294c68','stroke="#e1b56c" stroke-width="9"')}
${p('M93 759L973 649L1260 719L938 865L338 865Z','none','stroke="#8da5a0" stroke-width="3"')}
${Array.from({length:24},(_,i)=>{let x=110+i*43,y=752-i*5;return p(`M${x} ${y}l10 -7l10 7l-10 7Z`,'#c6ac75','stroke="none"');}).join('')}
<g id="shelves">${rect(25,124,505,522,'url(#wood)','stroke-width="7"')}${rect(47,148,463,352,'#433945')}${rect(49,508,456,118,'#9b633f')}
${[44,278,506].map(x=>rect(x,136,17,504,'url(#edge)')).join('')}${[256,365,480,503].map(y=>rect(36,y,486,16,'url(#edge)')).join('')}
${p('M20 132Q43 98 112 113Q157 77 201 109Q245 108 277 137Q335 102 370 122Q411 81 449 116Q500 111 531 143L531 157L20 146Z','url(#wood)','stroke-width="6"')}
${p('M54 529H252V608H54ZM301 530H485V608H301Z','none','stroke="#e5a653" stroke-width="4"')}${ellipse(241,565,5,11,'url(#gold)')}${ellipse(313,565,5,11,'url(#gold)')}</g>`;
const colors=['#ba5c5b','#4d7d8b','#d6ad68','#78864c','#737496'];
for(let row=0;row<3;row++)for(let col=0;col<2;col++){let body='';for(let j=0;j<6;j++)body+=book(j*31,0,58+(j*13+row*9)%33,colors[(j+row+col)%5],25);s+=item(`books-${row}-${col}`,`Raf kitapları ${row*2+col+1}`,70+col*242,254+row*111,body);}
// Dönen küre: kara parçaları her karede küre yüzeyine yeniden izdüşürülür.
s+=item('globe','Dünya küresi',216,315,`<g transform="translate(0 -29)"><path d="M-16 -60Q63 -52 57 2Q53 47 -12 57" fill="none" stroke="#e9b35e" stroke-width="9"/><circle r="48" fill="url(#sphere)"/><g clip-path="url(#globeClip)" id="globeLand" fill="#e8bb6b" stroke="#b58b4c" stroke-width="1"></g><g clip-path="url(#globeClip)" opacity=".3" stroke="#e3f0dc" stroke-width="1" fill="none"><ellipse rx="47" ry="16"/><ellipse rx="22" ry="47"/><path d="M-47 0H47M0 -47V47"/></g><circle r="48" fill="none" stroke-width="4"/></g>${p('M-6 24L-8 37H8L6 24','url(#gold)')}${ellipse(0,41,29,8,'url(#gold)')}`);
s+=item('plant','Sarmaşık',208,90,`<path d="M0 0Q60 -20 88 23T99 109Q93 152 126 182" fill="none" stroke="#4c7d4b" stroke-width="6"/>${Array.from({length:11},(_,i)=>leaf((i<6?i*15:92+(i-6)*6),i<6?i*6:40+(i-6)*30,i%2?70:-60)).join('')}`);
s+=item('bust','Dekoratif büst',146,434,`${p('M-30 0L-25 -20L-12 -26L-11 -40Q-28 -49 -17 -72Q0 -93 20 -73L23 -50L13 -41L15 -25L32 -14L36 0Z','#d8c3a0')}${p('M-20 -61Q-32 -91 0 -88Q29 -87 25 -60L15 -71L5 -65L-2 -73L-15 -65Z','#efe0b8')}${p('M4 -57L10 -50L5 -47M-4 -39Q4 -35 11 -39','none','stroke="#96866e" stroke-width="2"')}${rect(-39,0,81,15,'#b29c81')}`);
s+=item('frameShelf','Raftaki çerçeve',418,395,frame(77,66));
s+=item('frame','Duvar tablosu',716,169,frame(82,102));
s+=item('portrait','Oval portre',722,320,`${ellipse(0,0,35,43,'url(#wood)')}${ellipse(0,0,26,33,'#efd5a3')}${p('M-18 22Q-14 6 -5 7L-5 -1Q-22 -14 -5 -23Q14 -26 17 -12L13 0L6 4L7 12L18 23Z','#394557','stroke="none"')}`);
// Pencere ve iki kanat perde: arkasında perde resmi bulunmaz.
s+=p('M955 447V246Q963 112 1122 105Q1278 106 1284 246V448Z','url(#wood)','stroke-width="9"');
s+=p('M976 430V245Q984 129 1122 126Q1259 129 1263 245V430Z','url(#sky)');
for(let i=0;i<8;i++){const x=985+i*37,y=300-(i%3)*25;s+=p(`M${x} 430V${y}l18 -25l18 25V430Z`,i%2?'#657f9f':'#58718c','stroke="none"');s+=rect(x+12,y+13,9,15,'#edc27c','stroke="none"');}
s+=p('M976 248H1263M976 339H1263M1120 128V434M1048 154V430M1194 157V430','none','stroke="#8f603f" stroke-width="10"');
s+=rect(950,438,350,19,'url(#wood)','stroke-width="6"');
const curtainShape=p('M0 0H210L208 443Q158 459 106 441Q50 460 0 440Z','url(#red)','stroke-width="5"')+p('M29 8Q43 215 28 438M80 5Q96 225 82 443M135 7Q116 250 137 442M182 7Q169 220 184 440','none','stroke="#a64552" stroke-width="4" opacity=".65"');
s+=item('curtain','Perdeler',897,90,part('curtainLeft',curtainShape)+`<g transform="translate(253 0)">${part('curtainRight',curtainShape)}</g>`);
s+=p('M880 80L1375 65','none','stroke="#f5bd65" stroke-width="12"')+ellipse(880,80,11,11,'url(#gold)')+ellipse(1375,65,11,11,'url(#gold)');
s+=item('windowBooks','Pencere kitapları',1185,432,`${rect(-55,-18,109,16,'#8c9c65')}${rect(-48,-34,96,15,'#bd6d51')}${p('M-42 -28H41M-45 -10H42','none','stroke="#f9d9a0" stroke-width="5"')}`);
s+=item('flowers','Pencere çiçekleri',1050,422,flowers()+p('M-28 -3H29L20 22H-19Z','#e3b16c')+p('M-22 6H23','none','stroke="#edcc96" stroke-width="5"'));
// Sağ dolabın içi, menteşeleri ve tek parça çekmece.
s+=rect(1424,387,299,279,'url(#wood)','stroke-width="7"')+rect(1440,406,265,145,'#394049')+rect(1440,559,264,76,'#3b3540')+rect(1418,381,316,18,'url(#wood)','stroke-width="6"');
s+=item('cabinet','Dolap kapakları',1440,404,part('doorLeft',rect(0,0,132,147,'url(#wood)')+rect(11,13,110,120,'none','stroke="#e5a254" stroke-width="3"')+ellipse(117,72,5,12,'url(#gold)'))+`<g transform="translate(264 0)">${part('doorRight',rect(-132,0,132,147,'url(#wood)')+rect(-120,13,108,120,'none','stroke="#e5a254" stroke-width="3"')+ellipse(-117,72,5,12,'url(#gold)'))}</g>`);
s+=item('drawer','Dolap çekmecesi',1440,560,`${p('M0 0L264 0L264 60H0Z','#62483e')}${p('M0 0L264 0L273 20L-9 20Z','#9f744b')}${p('M-9 20H273V76H-9Z','url(#wood)')}${p('M12 31H253V65H12Z','none','stroke="#e7ae63" stroke-width="3"')}${p('M92 44Q132 69 174 44','none','stroke="#263c46" stroke-width="12"')}${p('M92 42Q132 65 174 42','none','stroke="#f2c875" stroke-width="6"')}`);
s+=item('chest','Küçük sandık',1594,367,`${rect(-49,-15,98,35,'#2c646e')}${p('M-48 0H49M-25 -14V18M27 -14V18','none','stroke="#e9b565" stroke-width="4"')}${part('chestLid',p('M-49 -15Q-45 -40 0 -40Q46 -40 49 -15Z','#366f79')+p('M-46 -18H45','none','stroke="#e9b565" stroke-width="4"'))}${rect(-6,-9,12,16,'url(#gold)')}`);
s+=item('vase','Vazo ve dallar',1684,359,flowers()+p('M-12 -10H12L11 1Q29 22 18 31H-18Q-29 22 -11 1Z','#e7c482')+p('M-9 12L7 23M6 9L-7 26','none','stroke="#bd6956" stroke-width="3"'));
s+=item('cabinetBooks','Dolap üstü kitapları',1487,379,book(0,0,60,'#b25e5d')+book(28,0,68,'#c2a55f')+book(56,0,54,'#577e85'));
s+=item('clock','Duvar saati',1584,137,`${p('M-58 -40Q-70 -66 -33 -65Q-19 -97 0 -84Q23 -98 34 -64Q73 -66 61 -38L48 145Q0 172 -48 145Z','url(#wood)','stroke-width="6"')}${rect(-29,43,58,92,'#413e47')}${part('pendulum',p('M0 46V113','none','stroke="#d1aa64" stroke-width="6"')+ellipse(0,116,17,19,'url(#gold)'))}${ellipse(0,0,49,49,'#efd7a4')}${Array.from({length:12},(_,i)=>{const a=i*Math.PI/6;return p(`M${Math.sin(a)*39} ${-Math.cos(a)*39}L${Math.sin(a)*43} ${-Math.cos(a)*43}`,'none','stroke-width="3"');}).join('')}${part('hourHand',p('M0 0L-17 -21','none','stroke-width="5"'))}${part('minuteHand',p('M0 0L6 -35','none','stroke-width="3"'))}${ellipse(0,0,4,4,'#173243')}`);
// Masa: eşyalar masadan bağımsız düğümler; sabit kopyaları yok.
s+=deskMarkup;
s+=item('deskBooks','Masa kitapları',480,531,rect(-54,-16,118,18,'#427b7c')+rect(-48,-36,112,20,'#d19058')+rect(-56,-55,110,18,'#a95856')+p('M-45 -25H57M-47 -47H45M-47 -8H55','none','stroke="#ead2a0" stroke-width="4"'));
s+=`<ellipse id="lampGlow" cx="618" cy="490" rx="176" ry="112" fill="url(#shine)" stroke="none" opacity="0" pointer-events="none"/>`;
s+=item('lamp','Masa lambası',600,478,`${ellipse(0,20,37,11,'url(#gold)')}${p('M-18 14Q0 0 -4 -11L-5 -109H7L8 -13Q12 3 27 14Z','url(#gold)')}${part('lampShade',p('M-58 -91Q-51 -143 0 -143Q56 -143 65 -96Z','#779a39')+p('M-58 -91Q0 -78 65 -96','none','stroke="#d5d36b" stroke-width="5"')+p('M-36 -102Q-35 -124 -10 -128','none','stroke="#b8cb5d" stroke-width="7"'))}${part('chain',p('M42 -94V-39','none','stroke="#dfba61" stroke-width="3"')+ellipse(42,-35,5,6,'#f3cc74'))}`);
s+=item('ink','Mürekkep şişesi',731,481,`${p('M-17 0V-16L-10 -21V-35H9V-21L18 -16V0Z','#27576c')}${rect(-12,-36,25,9,'#173243')}${p('M-10 -14V-4','none','stroke="#79a6ae" stroke-width="3"')}`);
s+=item('pencils','Kalemlik',788,473,`${part('pencilTips',p('M-15 -6L-27 -63M-3 -7L-7 -76M8 -7L14 -71M18 -7L28 -60','none','stroke="#e7b55e" stroke-width="7"')+p('M-27 -65L-29 -73M-7 -78V-85M14 -73L17 -80M29 -62L33 -69','none','stroke="#eed9b0" stroke-width="5"'))}${p('M-24 -30H26L20 9H-19Z','url(#wood)')}`);
s+=item('cup','Çay fincanı',872,469,`${ellipse(0,17,37,8,'url(#gold)')}${p('M23 -24Q48 -31 40 -8Q34 4 24 -2','none','stroke="#f9df9d" stroke-width="9"')}${p('M-26 -32H27L22 7Q0 18 -20 5Z','#f6d9a0')}${ellipse(0,-32,27,7,'#a4754e')}${p('M-9 -11L8 -15M-1 -21L2 0','none','stroke="#cf7763" stroke-width="5"')}`);
s+=item('paper','Masa kâğıdı',752,511,p('M-68 -6L25 -22L76 -1L-20 16Z','#f3dfb1')+p('M-40 -4L16 -13M-25 2L36 -8','none','stroke="#b29373" stroke-width="2"'));
s+=item('note','Katlanmış zarf',670,545,`${p('M-48 -8L25 -24L51 -5L-23 14Z','#f8dfad')}${part('noteFlap',p('M-48 -8L-2 2L25 -24Z','#ffebc4','stroke-width="2"'))}`);
s+=item('chair','Ahşap sandalye',980,731,`${ellipse(0,45,94,21,'#15394a','stroke="none" opacity=".23"')}${p('M-48 -47L-79 61H-58L-25 -40M38 -43L72 56H92L60 -46','url(#wood)','stroke-width="6"')}${p('M-69 -50Q-110 -70 -92 -111L-56 -155L84 -141L77 -72Q20 -24 -69 -50Z','url(#wood)','stroke-width="6"')}${p('M-70 -75Q-5 -107 67 -85Q28 -42 -60 -61Z','#bf6860')}${p('M-48 -92L-34 -252M-11 -101L10 -265M28 -110L51 -273M63 -111L88 -282','none','stroke="#c78b47" stroke-width="13"')}${p('M-44 -248Q12 -307 97 -286L111 -267Q30 -274 -35 -225Z','url(#wood)','stroke-width="6"')}${p('M-84 -122Q-55 -151 -19 -123M65 -138Q92 -174 110 -149','none','stroke="#db9b50" stroke-width="12"')}`);
s+=item('fabric','Halıdaki kumaş',740,788,`${p('M-63 7L-30 -17L-13 -11L17 -30L49 -19L65 -10L30 7L5 27L-13 21L-41 31Z','#f1d6a0')}${part('fabricEdge',p('M-13 21L23 -1L36 -25','none','stroke="#d77765" stroke-width="6"'))}`);
s+=item('footprint','Zemindeki ayak izi',1310,771,`<g transform="rotate(27)">${p('M-19 -15Q-28 -50 -2 -59Q20 -55 21 -26L15 -4H-13Z','#9c7957','stroke="none"')}${rect(-13,7,28,25,'#9c7957','stroke="none"')}${p('M-17 -35H18M-18 -23H17M-5 -54V-4M-10 16H10','none','stroke="#d7a06a" stroke-width="3"')}</g>`);
s+='</g></svg>';return s;
}

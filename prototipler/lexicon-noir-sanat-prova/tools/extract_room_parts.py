"""Onaylı oda rasterini vektöre çevirir; eşya geometrilerini SVG uzayında ayırır."""
import copy
import json
import re
import xml.etree.ElementTree as ET
from pathlib import Path
import vtracer
from PIL import Image

assets=Path(__file__).resolve().parents[1]/'assets'
ns='http://www.w3.org/2000/svg'
ET.register_namespace('',ns)
full=assets/'oda-vektor-kaynak.svg'
if not full.exists():
    vtracer.convert_image_to_svg_py(str(assets/'oda-temiz.png'),str(full),colormode='color',hierarchical='stacked',mode='spline',filter_speckle=3,color_precision=7,layer_difference=12,path_precision=2)
root=ET.parse(full).getroot()
image=Image.open(assets/'oda-temiz.png').convert('RGB')
paths=[]
for node in root:
    d=node.get('d','');numbers=[float(v) for v in re.findall(r'-?\d+(?:\.\d+)?',d)]
    if len(numbers)<2:continue
    trans=[float(v) for v in re.findall(r'-?\d+(?:\.\d+)?',node.get('transform',''))]
    tx,ty=(trans+[0,0])[:2]
    xs=numbers[0::2];ys=numbers[1::2]
    paths.append((node,(min(xs)+tx,min(ys)+ty,max(xs)+tx,max(ys)+ty)))

def runs_mask(bounds,kind):
    x1,y1,x2,y2=bounds;rows=[]
    for y in range(y1,y2):
        good=[]
        for x in range(x1,x2):
            r,g,b=image.getpixel((x,y))
            if kind=='clock':ok=r>30 and r>g*.85 and r>b*.75
            else:ok=r>135 and g>100 and g>b*1.45 and r<g*1.95
            if ok:good.append(x)
        if kind=='clock' and good:rows.append(f'M{max(x1,min(good)-2)} {y}h{min(x2,max(good)+3)-max(x1,min(good)-2)}v1H{max(x1,min(good)-2)}Z')
        elif good:
            start=prev=good[0]
            for x in good[1:]+[x2+10]:
                if x>prev+3:
                    a=max(x1,start-2);b=min(x2,prev+3);rows.append(f'M{a} {max(y1,y-1)}h{b-a}v3H{a}Z');start=x
                prev=x
    return ''.join(rows)

parts={
 'globe':([405,230,505,342],None),
 'globeBall':([411,239,493,321],'M411 280a41 41 0 1 0 82 0a41 41 0 1 0 -82 0'),
 'clock':([1426,35,1575,311],'clock'),
 'tieLeft':([849,294,930,408],'gold'),
 'tieRight':([1228,295,1297,418],'gold'),
 'doorLeft':([1384,399,1529,550],None),
 'doorRight':([1530,399,1675,550],None),
 'drawer':([1383,555,1676,632],None),
}
manifest={}
for name,(bounds,mask) in parts.items():
    x1,y1,x2,y2=bounds
    out=ET.Element(f'{{{ns}}}svg',{'viewBox':f'{x1} {y1} {x2-x1} {y2-y1}','width':str(x2-x1),'height':str(y2-y1)})
    defs=ET.SubElement(out,f'{{{ns}}}defs')
    clip=ET.SubElement(defs,f'{{{ns}}}clipPath',id='partClip')
    if mask in ('clock','gold'):mask=runs_mask(bounds,mask)
    if mask:ET.SubElement(clip,f'{{{ns}}}path',d=mask)
    else:ET.SubElement(clip,f'{{{ns}}}rect',x=str(x1),y=str(y1),width=str(x2-x1),height=str(y2-y1))
    group=ET.SubElement(out,f'{{{ns}}}g',{'clip-path':'url(#partClip)'})
    count=0
    for node,(a,b,c,d) in paths:
        if c<x1 or a>x2 or d<y1 or b>y2:continue
        group.append(copy.deepcopy(node));count+=1
    # Hareketli sarkaç aralığı kaynak gövdeden ayrılır; arkasındaki cam ayrı çizilir.
    if name=='clock':
        m=ET.SubElement(defs,f'{{{ns}}}mask',id='clockBodyMask',maskUnits='userSpaceOnUse',x=str(x1),y=str(y1),width=str(x2-x1),height=str(y2-y1))
        ET.SubElement(m,f'{{{ns}}}rect',x=str(x1),y=str(y1),width=str(x2-x1),height=str(y2-y1),fill='white')
        ET.SubElement(m,f'{{{ns}}}rect',x='1473',y='181',width='53',height='81',fill='black')
        group.set('mask','url(#clockBodyMask)')
    target=assets/(name+'.svg');ET.ElementTree(out).write(target,encoding='utf-8',xml_declaration=True)
    manifest[name]={'bounds':bounds,'paths':count,'bytes':target.stat().st_size}
(assets/'room-parts.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
print(json.dumps(manifest,indent=2))

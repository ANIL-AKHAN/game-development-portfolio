"""Mevcut boyalı kaynak yollarından dekor SVG katmanları üretir; raster yazmaz."""
import copy,json,re,xml.etree.ElementTree as ET
from pathlib import Path
from PIL import Image

assets=Path(__file__).resolve().parents[1]/'assets'
ns='http://www.w3.org/2000/svg'; ET.register_namespace('',ns)
root=ET.parse(assets/'oda-vektor-kaynak.svg').getroot()
im=Image.open(assets/'oda-ikinci-modul.png').convert('RGB')
paths=[]
for node in root:
    numbers=[float(v) for v in re.findall(r'-?\d+(?:\.\d+)?',node.get('d',''))]
    if len(numbers)<2:continue
    trans=[float(v) for v in re.findall(r'-?\d+(?:\.\d+)?',node.get('transform',''))]
    tx,ty=(trans+[0,0])[:2];xs=numbers[0::2];ys=numbers[1::2]
    paths.append((node,(min(xs)+tx,min(ys)+ty,max(xs)+tx,max(ys)+ty)))

def foliage(bounds,flowers=False):
    x1,y1,x2,y2=bounds;points=set()
    for y in range(y1,y2):
        for x in range(x1,x2):
            r,g,b=im.getpixel((x,y))
            # Sarmaşıkta sıcak kitaplık/kitap renklerini yaprak diye seçme.
            green=g>r*(.96 if bounds[0]==24 else .82) and g>b*1.16 and r>35
            if bounds[0]==24:
                # Sarmaşığın uzamsal silüeti; yakındaki yeşil kitapları dışarıda tut.
                limit=326 if y<105 else (225 if y<195 else (166 if y<280 else 139))
                green=green and x<limit
            red=flowers and r>g*1.2 and r>b*1.6 and r>120
            if green or red:
                for dx in range(-2,3):
                    for dy in range(-2,3):
                        if x1<=x+dx<x2 and y1<=y+dy<y2:points.add((x+dx,y+dy))
    rows=[]
    for y in range(y1,y2):
        start=None
        for x in range(x1,x2+1):
            inside=(x,y) in points
            if inside and start is None:start=x
            if not inside and start is not None:
                rows.append(f'M{start} {y}h{x-start}v1H{start}Z');start=None
    return ''.join(rows)

parts={
 'deskBooks':([357,472,512,544],'M367 477Q418 467 494 476L502 503L509 508L510 533Q438 551 360 530L357 514L366 504Q358 490 367 477Z'),
 'sillBooks':([1073,402,1176,442],'M1081 407L1156 402L1165 408L1163 420L1171 421L1176 435L1158 442L1073 439L1073 426L1080 421Z'),
 'teacup':([784,444,852,495],'M787 447Q805 440 827 448L831 456Q850 444 851 463Q852 480 830 482L826 491Q810 498 790 488Z M831 460L830 475Q844 473 844 462Q843 457 831 460Z'),
 'pencils':([687,408,752,453],'M700 451L687 431Q685 422 693 424L707 450Z M707 451L700 417Q701 410 708 414L716 450Z M716 449L718 415Q724 407 729 414L724 450Z M724 449L740 415Q747 408 750 416L733 450Z'),
 'ivy':([24,0,326,402],'green'),
 'windowLeaves':([952,311,1076,402],'flowers'),
 'windowPot':([978,390,1049,441],'M978 392L1049 393L1037 431Q1011 446 991 431Z'),
 'floorLeaves':([0,543,181,757],'green'),
 'floorPot':([0,725,101,830],'M0 733Q38 717 91 729Q108 743 92 759L80 808Q62 835 13 822L0 813Z'),
 'landscapeFrame':([671,145,794,292],'M676 163L706 158Q711 145 725 150Q736 140 745 151L755 158L782 158Q794 161 791 176L791 282Q789 292 776 288L681 289Q671 287 674 276L674 176Q669 166 676 163Z'),
 'portraitFrame':([692,300,767,379],'M730 301C776 303 778 372 734 378C688 380 681 307 730 301Z'),
 'clueNote':([587,496,756,539],'M589 508L675 498L754 516L667 536Z'),
 'clueCloth':([610,775,741,830],'M612 804L632 793L636 785L664 784L678 776L701 780L710 775L722 781L738 783L733 791L716 797L713 810L698 818L688 828L676 821L664 820L659 811L646 814L639 808L626 811Z'),
 'clueFootprint':([1370,751,1464,831],'M1390 790Q1398 773 1416 760Q1447 745 1456 766Q1464 782 1435 807Z M1385 797L1418 814L1409 826Q1390 834 1376 820Z'),
}
manifest={}
for name,(bounds,mask) in parts.items():
    x1,y1,x2,y2=bounds
    out=ET.Element(f'{{{ns}}}svg',{'viewBox':f'{x1} {y1} {x2-x1} {y2-y1}','width':str(x2-x1),'height':str(y2-y1)})
    defs=ET.SubElement(out,f'{{{ns}}}defs');clip=ET.SubElement(defs,f'{{{ns}}}clipPath',id='decorClip')
    if mask in ('green','flowers'):mask=foliage(bounds,mask=='flowers')
    ET.SubElement(clip,f'{{{ns}}}path',d=mask,**{'clip-rule':'evenodd'})
    group=ET.SubElement(out,f'{{{ns}}}g',{'clip-path':'url(#decorClip)'})
    for node,(a,b,c,d) in paths:
        if not(c<x1 or a>x2 or d<y1 or b>y2):group.append(copy.deepcopy(node))
    target=assets/(name+'.svg');ET.ElementTree(out).write(target,encoding='utf-8',xml_declaration=True)
    manifest[name]={'bounds':bounds,'paths':len(group),'bytes':target.stat().st_size}
(assets/'decor-parts.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
print(json.dumps(manifest,indent=2))

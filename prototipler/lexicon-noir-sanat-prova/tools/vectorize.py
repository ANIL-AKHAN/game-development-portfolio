"""Üretilmiş saydam eşya görsellerini yeniden üretilebilir SVG yollara dönüştürür.
Pillow yalnızca boyut/alpha sınırı okumak için kullanılır; raster dosyalar değiştirilmez.
"""
import json
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

import vtracer
from PIL import Image

assets = Path(__file__).resolve().parents[1] / 'assets'
NS = 'http://www.w3.org/2000/svg'
ET.register_namespace('', NS)
manifest_path=assets / 'vector-manifest.json'
manifest = json.loads(manifest_path.read_text(encoding='utf-8')) if manifest_path.exists() else {}
for name in (sys.argv[1:] or ('lamba', 'sandalye')):
    source = assets / f'{name}-kaynak.png'
    target = assets / f'{name}.svg'
    with Image.open(source) as im:
        assert im.mode == 'RGBA', 'Saydam kaynak gerekli'
        size = im.size
        # Alpha kanalının renk izleyicide opak lekeye dönüşmesini önleyen vektör silüet.
        # Bu yalnızca SVG geometri üretimidir; kaynak raster dosyaya yazılmaz.
        alpha=list(im.getchannel('A').get_flattened_data())
        rectangles=[]
        active={}
        for y in range(size[1]):
            spans=[];start=None
            for x in range(size[0]+1):
                inside=x<size[0] and alpha[y*size[0]+x]>=96
                if inside and start is None:start=x
                if not inside and start is not None:spans.append((start,x));start=None
            fresh={}
            for span in spans:fresh[span]=active.pop(span,y)
            for (x1,x2),start_y in active.items():rectangles.append((x1,start_y,x2,y))
            active=fresh
        for (x1,x2),start_y in active.items():rectangles.append((x1,start_y,x2,size[1]))
        bounds=(min(r[0] for r in rectangles),min(r[1] for r in rectangles),max(r[2] for r in rectangles),max(r[3] for r in rectangles))
    vtracer.convert_image_to_svg_py(
        str(source), str(target), colormode='color', hierarchical='stacked',
        mode='spline', filter_speckle=2, color_precision=7, layer_difference=8,
        corner_threshold=60, length_threshold=4, max_iterations=10,
        splice_threshold=45, path_precision=2,
    )
    tree = ET.parse(target)
    root = tree.getroot()
    shapes=list(root)
    for child in shapes:root.remove(child)
    defs=ET.SubElement(root,f'{{{NS}}}defs')
    clip=ET.SubElement(defs,f'{{{NS}}}clipPath',id='alphaSilhouette')
    ET.SubElement(clip,f'{{{NS}}}path',d=''.join(f'M{x1} {y1}h{x2-x1}v{y2-y1}h{x1-x2}Z' for x1,y1,x2,y2 in rectangles))
    group=ET.SubElement(root,f'{{{NS}}}g',{'clip-path':'url(#alphaSilhouette)'})
    group.extend(shapes)
    x1, y1, x2, y2 = bounds
    root.set('viewBox', f'{x1} {y1} {x2-x1} {y2-y1}')
    root.set('width', str(x2-x1))
    root.set('height', str(y2-y1))
    tree.write(target, encoding='utf-8', xml_declaration=True)
    manifest[name] = {'source_size': size, 'bounds': bounds,
                      'paths': len(root.findall(f'.//{{{NS}}}path')),
                      'bytes': target.stat().st_size}
(assets / 'vector-manifest.json').write_text(json.dumps(manifest, indent=2), encoding='utf-8')
print(json.dumps(manifest, indent=2))

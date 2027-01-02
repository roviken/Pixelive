"""Offline Town8 walk checks, using top-left cell coordinates and the alpha floor."""
import csv
import json
from pathlib import Path
from statistics import median
from PIL import Image, ImageChops

DIRECTIONS = 'N NE E SE S SW W NW'.split()
DEFAULTS = [
    'm_body_0 m_face_0 m_hair_0 m_coat_0 m_shoe_0 u_scarf_0'.split(),
    'f_body_0 f_face_0 f_hair_3 f_hat_0 f_coat_0 f_shoe_0'.split(),
]


def measure(parts, frame):
    def points(image, lo=0, hi=144):
        return [(x, y) for y in range(lo, hi) for x in range(96) if image.getpixel((x,y))[3]]

    def center(coords):
        return tuple(sum(v)/len(v) for v in zip(*coords))

    floor = frame.getbbox()[3]-1
    sx = median(x for x,y in points(frame,floor,floor+1))
    coat = parts['coat']
    top = coat.getbbox()[1]
    spans = []
    for y in range(top,top+12):
        left,_,right,_ = coat.crop((0,y,96,y+1)).getbbox()
        spans.append((right-left,(left+right-1)/2,y))
    _, ax, ay = max(spans,key=lambda v:v[0])
    cx,cy = center(points(coat,top+8,top+23))
    hair = parts['hair']
    hx,hy = center(points(hair,*hair.getbbox()[1::2]))
    face = parts['face']
    iris = [(x,y) for x,y in points(face,30,60)
            if face.getpixel((x,y))[:3] in ((118,103,181),(181,85,47))]
    ex,ey = center(iris) if iris else (None,None)
    return dict(sole_x=sx,sole_y=floor,hair_x=hx,hair_y=hy,eye_x=ex,eye_y=ey,
                shoulder_x=ax,shoulder_y=ay,chest_x=cx,chest_y=cy,
                eye_above_floor=floor-ey if iris else None,
                eye_from_sole_x=ex-sx if iris else None,shoulder_above_floor=floor-ay)


def run(folder, report=None, baseline=False, ownership=None):
    from visible import contours, sequence
    visible_rows = []
    spec = json.loads((folder/'manifest.json').read_text())
    layers = {l['item']:l for l in spec['layers']}
    groups = DEFAULTS.copy()
    for sex in 'mf':
        for i in range(6):
            groups.append([sex+'_body_0',sex+'_face_0'] +
                          [f'{prefix}_{slot}_{(i+j)%6}' for j,slot in
                           enumerate('hair hat pin coat shoe scarf bag glass'.split())
                           for prefix in ['u' if slot in ('bag','scarf','glass') else sex]])
    assert set().union(*groups)==set(layers)
    result = []
    maxima = {}
    for index,names in enumerate(groups):
        images = {k:Image.open(folder/(k+'.png')).convert('RGBA') for k in names}
        for row,direction in enumerate(DIRECTIONS):
            seq = []
            samples = []
            for f in range(8):
                out = Image.new('RGBA',(96,144))
                parts = {}
                foreground = Image.new("L",out.size)
                for k in sorted(names,key=lambda k:layers[k].get('orderByDirection',[layers[k]['order']]*8)[row]):
                    p = images[k].crop((96*f,144*row,96*f+96,144*row+144))
                    parts[k.split('_')[1]] = p
                    if layers[k]['dye']:
                        tint = (61,43,79,255) if k.startswith('m') else (148,64,58,255)
                        p = ImageChops.multiply(p,Image.new('RGBA',p.size,tint))
                    if k.split('_')[1]=='shoe':
                        shoe = k
                    elif 'shoe' in parts:
                        foreground = ImageChops.lighter(foreground,p.getchannel('A'))
                    out.alpha_composite(p)
                if ownership is not None:
                    samples.append(contours(ownership[shoe,row,f],parts['shoe'],foreground,out,row))
                m = measure(parts,out)
                if not baseline:
                    assert m['sole_y']==131 and parts['shoe'].getbbox()[3]==132,(index,direction,f,m)
                    assert (m['eye_y'] is not None)==(2<=row<=6)
                seq.append(m)
                result.append(dict(group=index,direction=direction,column=f,**m))
            if samples:
                sequence(samples,(index,direction),baseline)
                for f,sample in enumerate(samples):
                    visible_rows.append(dict(group=index,shoe=shoe,direction=direction,column=f,**sample))
            for key in seq[0]:
                if key in ('sole_x','eye_from_sole_x') or seq[0][key] is None:
                    continue
                values = [m[key] for m in seq]
                jumps = [abs(a-b) for a,b in zip(values,values[1:]+values[:1])]
                stats = (max(jumps),max(values)-min(values),jumps[-1])
                maxima[key] = tuple(map(max,zip(maxima.get(key,(0,0,0)),stats)))
                if not baseline:
                    assert stats[0]<=1 and stats[1]<=2,(index,direction,key,values)
    if visible_rows:
        for stage in ('packed','outfit'):
            hidden = [(s['group'],s['direction'],s['column'],foot) for s in visible_rows
                      for foot in ('right','left') if s[stage+'_'+foot] is None]
            print(stage,'fully hidden',len(hidden),'max visible step',
                  max(s[stage+'_'+foot+'_delta'] or 0 for s in visible_rows for foot in ('right','left')))
        if report:
            with report.with_suffix('.visible.csv').open('w',newline='') as f:
                writer=csv.DictWriter(f,fieldnames=list(visible_rows[0]))
                writer.writeheader()
                writer.writerows(visible_rows)
    if report:
        with report.open('w',newline='') as f:
            writer = csv.DictWriter(f,fieldnames=list(result[0]))
            writer.writeheader()
            writer.writerows(result)
    print('14 outfits x 8 directions x 8 frames, max step / span / seam', maxima)
    return maxima


if __name__=='__main__':
    run(Path(__file__).resolve().parents[2]/'client/Assets/Pixelive/Resources/Town8')

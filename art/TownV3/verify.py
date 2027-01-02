from pathlib import Path
from PIL import Image
import json,hashlib,re
r=Path(__file__).resolve().parent
catalog=set(re.findall(r't\["(.*?)"\] = d;',(r/'../../client/Assets/Pixelive/PixeliveTailorLayers.cs').read_text('utf8')))
readme=(r/'README.md').read_text(encoding='utf-8')
assert '??' not in readme and '\ufffd' not in readme and 'west_cap' in readme
previous={}
for name,count in [('04-facing',82)]:
 folder=r/'../../client/Assets/Pixelive/Resources/Town8'
 manifest=json.loads((folder/'manifest.json').read_text())
 hashes={}
 orders={}
 for l in manifest['layers']:
  key=l['item'];slot=key.split('_')[1]
  p=folder/(key+'.png')
  assert l['path']=='Town8/'+key
  hashes[key]=hashlib.sha256(p.read_bytes()).hexdigest()
  im=Image.open(p)
  assert im.size==(1152,1152) and im.mode=='RGBA'
  if l['dye']:
   assert slot=='hair'
   assert im.getchannel(0).tobytes()==im.getchannel(1).tobytes()==im.getchannel(2).tobytes()
  for i in range(8):
   order=l.get('orderByDirection',[l['order']]*8)[i]
   assert orders.setdefault((i,order),slot)==slot
   cells=[im.crop((96*f,144*i,96*f+96,144*i+144)) for f in range(12)]
   for cell in cells:
    b=cell.getbbox()
    if b:assert 0<b[0]<b[2]<96 and 0<b[1]<b[3]<144
   if slot in ['body','shoe','coat']:
    assert len({c.tobytes() for c in cells[:8]})>=6,(key,i)
 assert len(hashes)==count and hashes.items()>=previous.items()
 for gif in folder.parent.glob('*.gif'):
  a=Image.open(gif);assert a.n_frames==(8 if 'walk' in gif.name else 4) and a.info['loop']==0
 previous=hashes
 print(name,len(hashes))
assert set(hashes)==catalog
assert dict(line.split() for line in (r/'04-facing/coverage.txt').read_text().splitlines()) == hashes

for sex in 'mf':
 for style in range(6):
  names=[k for k in hashes if k[0]==sex and k.split('_')[1] in ('body','shoe','coat') and (k.endswith(str(style)) or 'body' in k)]
  out=Image.new('RGBA',(1152,1152))
  for key in sorted(names,key=lambda k:['body','shoe','coat'].index(k.split('_')[1])):out.alpha_composite(Image.open(folder/(key+'.png')))
  for i in range(8):
   assert len({out.crop((96*f,144*i,96*f+96,144*i+144)).tobytes() for f in range(8)})==8,(sex,style,i)
print('All 12 body/coat/shoe sets have 8 distinct walk poses in each direction.')
from PIL import ImageChops
from collections import Counter
import csv
root=r/'04-facing'
totals=[Counter(),Counter()]
def cell(img,row,f):return img.crop((96*f,144*row,96*f+96,144*row+144))
def check(im,row):
 c=Counter()
 for i in range(12):
  a=cell(im,row,i).transpose(Image.Transpose.FLIP_LEFT_RIGHT)
  b=cell(im,8-row,i)
  # Count only visible RGBA data. Fully transparent cells are not evidence.
  if not a.getbbox() and not b.getbbox():c['empty']+=1;continue
  if not a.getbbox() or not b.getbbox():c['one_side']+=1;continue
  if a.tobytes()==b.tobytes():c['mirror']+=1;continue
  c['distinct']+=1
  for offset in (-1,1):
   shifted=Image.new('RGBA',b.size)
   shifted.paste(a,(offset,0))
   if shifted.tobytes()==b.tobytes():c['shift_only']+=1;break
 return c
fields=['mirror','distinct','empty','one_side','shift_only']
with (root/'mirror.csv').open(newline='') as file:
 report=list(csv.DictReader(file))
 assert len(report)==246
 for entry in report:
  key=entry['item']
  row=['NE/NW','E/W','SE/SW'].index(entry['pair'])+1
  c=check(Image.open(folder/(key+'.png')).convert('RGBA'),row)
  totals[1].update(c)
  assert all(int(entry['new_'+k])==c[k] for k in fields),(key,row,c)
  assert not c['mirror'],(key,row)
  if '_pin_' in key:assert c['one_side']==12
  if key.split('_')[1] in ['body','coat','shoe']:assert c['distinct']-c['shift_only']>=6,(key,row,c)
print(totals[1])
# Capture both soles before overlap, then compare all packed cells.
from build import draw
ownership={}
for sex in 'mf':
 for style in range(6):
  loaded={}
  shoe=f'{sex}_shoe_{style}'
  for row in range(8):
   soles=[[],[]]
   for f in range(12):
    masks={}
    owners=Image.new("L",(96,144))
    pose=draw(row,f,sex,style,boot_masks=masks,owners=owners)
    if f<8:ownership[shoe,row,f]=owners
    for foot in (0,1):
     y=masks[foot].getbbox()[3]-1
     if f<8:
      soles[foot].append(y)
      assert (y==131)==((f+4*foot)%8<4),(shoe,row,f,foot,y)
     else:
      assert y==131
    for key,p in pose.items():
     if key.startswith('u_') and sex=='f':continue
     if key.split('_')[1] in ('body','face') and style:continue
     if key not in loaded:loaded[key]=Image.open(folder/(key+'.png')).convert('RGBA')
     assert cell(loaded[key],row,f).tobytes()==p.tobytes(),(key,row,f)
   for ys in soles:
    assert max(abs(ys[i]-ys[i-1]) for i in range(8))<=3,(shoe,row,ys)
   if row==0:
    assert len({cell(loaded[shoe],row,f).tobytes() for f in range(8)})==8,shoe
print('Runtime SHA-256, all 82 regenerated sheets, north poses and both soles passed.')

from gait import run
run(folder,ownership=ownership)

from PIL import Image,ImageDraw,ImageChops
import json,math,os
from pathlib import Path
# Rebuild only the supplied male sample. Do not overwrite future manifest entries.
dest = Path(__file__).resolve().parents[2] / "client/Assets/Pixelive/Resources/Town8"
dest.mkdir(parents=True, exist_ok=True)
ids='m_body_0 m_shoe_0 m_coat_0 m_face_0 m_hair_0 u_scarf_0'.split()
sheets=[Image.new('RGBA',(1152,1152)) for i in ids]
ink='#261b32'; skin='#ffd4af'; blush='#ed937f'; purple='#57406c'; light='#826090'; dark='#392a50'; gold='#ffbd42'; cream='#ffedbd'
def draw(row,f):
 global d
 parts=[Image.new('RGBA',(96,144)) for i in ids]
 def layer(i):
  global d
  d=ImageDraw.Draw(parts[i])
 def oval(x,y,w,h,c,b=None):d.ellipse((x-w,y-h,x+w,y+h),c,b,2)
 def box(x,y,w,h,c,b=None,r=2):d.rounded_rectangle((x,y,x+w-1,y+h-1),r,c,b,2)
 def poly(c,*p):d.polygon(p,c)
 def line(c,w,*p):d.line(p,c,w,joint='curve')
 a=min(row,8-row); side=a==2; back=a<2
 dx=[0,.72,1,.72,0][a]; dy=[-1,-.71,0,.71,1][a]
 walk=f<8
 t=f if walk else 8
 bob=[0,2,0,-2,0,2,0,-2,0,-1,-1,0][f]
 sway=[0,1,2,1,0,-1,-2,-1,0,0,0,0][f]
 X=48+round(sway*abs(dy)); Y=85+bob; H=48+bob
 def phase(i):return (t+4*i)%8 if walk else 8
 def pos(s,z,r):return round(48+dx*z+s*abs(dy)*r),round(dy*z*.34-s*dx*1.5)
 legs=[]
 for i,s in enumerate([-1,1]):
  k=phase(i); stride=[16,8,0,-8,-16,-13,-2,10,0][k]
  x,z=pos(s,stride,8); y=131+z if walk else 131; y=y-[0,0,0,0,1,7,10,6,0][k]
  knee,q=pos(s,[8,6,2,-2,-6,1,9,11,0][k],8)
  legs.append((z,x,y,k,knee,106+q+bob-[0,1,0,0,0,3,6,4,0][k],X+round(s*7*abs(dy))))
 for z,x,y,k,j,h,u in sorted(legs):
  layer(0)
  for c,w in [(ink,15),('#49344a',11),('#775064',6)]:
   line(c,w,(u,Y+6),(j,h),(x,y-10))
   oval(j,h,w//2,w//2,c)
  layer(1)
  toe=round(dx*6); tilt=round(dx*[-3,0,0,0,2,4,2,-2,0][k])
  l=x-7; r=x+7+toe
  box(l,y-18,15,16,'#944d38',ink,4)
  poly(ink,(l,y-7),(x+5,y-10),(r,y-7+tilt),(r+1,y-2+tilt),(r-1,y+tilt),(l+1,y),(l-1,y-2))
  poly('#bc6741',(l+1,y-6),(x+4,y-8),(r-2,y-6+tilt),(r-1,y-3+tilt),(l+1,y-3))
  line('#f5a65d',2,(x,y-6),(x+4,y-6))
  box(x-8,y-21,17,7,cream,ink)
  for v in [-13,-10]:line(gold,1,(x-3,v+y),(x+4,v+y+2));line(gold,1,(x+4,v+y),(x-3,v+y+2))
 layer(0);oval(X,Y-6,12,19,skin,ink)
 layer(2)
 def arm(s):
  k=phase(int(s<0)); reach=[14,11,2,-8,-14,-10,-2,8,0][k]
  u=X+round(s*16*abs(dy)); v=Y-15
  e=u+round(dx*(reach*.45-4)+s*4*abs(dy)); j=v+14+round(dy*reach*.22)
  w=u+round(dx*reach+s*5*abs(dy)); h=v+26+round(dy*reach*.45)-abs(reach)//4
  for color,width in [(ink,16),(dark,12),(purple,9)]:
   line(color,width,(u,v),(e,j),(w,h));oval(e,j,width//2,width//2,color)
  oval(w,h+4,6,6,'#85453e',ink);box(w-7,h-5,15,8,cream,ink)
  line(light,2,(u-3,v),(e-3,j-2))
 arm(1 if dx else (1 if phase(0)<4 else -1))
 w=14 if side else 18
 b=Y+14; lag=[-1,0,2,1,-1,0,2,1,0,0,1,2][f]
 for n,c in [(0,ink),(2,purple)]:
  poly(c,(X-w+n,Y-14),(X-10,Y-23+n),(X+10,Y-23+n),(X+w-n,Y-14),(X+w+3-n,b-n+lag),(X,b+4-n),(X-w-3+n,b-n-lag))
 line(dark,4,(X-w,b-4-lag),(X,b),(X+w,b-4+lag))
 line(light,1,(X-w,b-6-lag),(X,b-2),(X+w,b-6+lag))
 m=X+round(dx*12)
 if a>=3:
  line(ink,3,(m,Y-18),(m,b+1))
  for v in [-10,-2,6]:
   box(m-6,Y+v,13,5,ink);box(m-5,Y+v+1,11,2,gold);box(m-3,Y+v,3,4,cream)
  for angle in range(0,180,45):
   i=round(5*math.cos(math.radians(angle)));j=round(5*math.sin(math.radians(angle)))
   line(gold,1,(m-11-i,Y-9-j),(m-11+i,Y-9+j))
 else:
  line(dark,2,(X,Y-13),(X,b-2));box(X-9,Y,19,6,dark,ink);box(X-6,Y+2,3,2,gold)
 arm(-1 if dx else (-1 if phase(0)<4 else 1))
 layer(0)
 oval(X,H,24,22,blush,ink);oval(X,H-2,22,21,skin)
 layer(3)
 if a>=2:
  for i in ([-11,11] if a==4 else [-3,16] if a==3 else [16]):
   x=X+i
   line('#562c37',2,(x-4,H-2),(x+1,H-4),(x+4,H-3))
   oval(x,H+11,5,2,'#ffa18d')
   if f==11:line(ink,2,(x-4,H+6),(x+4,H+6));continue
   oval(x,H+5,5,6,'#fff7e6');oval(x,H+5,4,6,ink);oval(x,H+7,3,3,'#7667b5');box(x-2,H+1,3,3,'white');box(x+1,H+7,2,2,cream)
  q=X+round(17*dx);line('#a55050',1,(q-3,H+13),(q,H+14),(q+3,H+13))
 layer(4)
 def gray(n):return (n,n,n,255)
 oval(X,H-8,26,19,gray(152),gray(55))
 if back:oval(X-2,H+1,23,18,gray(116),gray(56))
 else:
  d.rectangle((X-24,H-5,X+27,H+13),(0,0,0,0))
  if a<4:oval(X-15,H-2,11,15,gray(132),gray(55))
 def lock(x,y,u,v,w):
  def pt(i,j):return (X+i,H+j)
  poly(gray(55),pt(x-w,y),pt(x,y-6),pt(x+w,y),pt(u,v),pt(x-w,y+5))
  poly(gray(181),pt(x-w+2,y),pt(x,y-4),pt(x+w-2,y),pt(u+(1 if u<x else -1),v-4),pt(x-w+2,y+4))
  line(gray(246),2,pt(x-w+3,y),pt(x,y-2),pt(x+3,y-1))
 if back:
  for i in range(-2,3):lock(i*8,5-abs(i),i*9-3,18-abs(i)*2+lag,8)
 for args in [(-19,-8,-29,3,7),(-15,-15,-30,-10,8),(-9,-19,-22,-24,7),(1,-20,-4,-29,9),(10,-18,20,-26,9),(18,-13,29,-14,7),(19,-10,27,0,7),(-15,-10,-21,6,8),(-8,-13,-13,-1,9),(1,-14,-6,-4+lag,9),(9,-13,5,-2+lag,8),(16,-12,21,-4+lag,7)]:lock(*args)
 if a in (1,2,3):
  layer(3);oval(X-10,H+6,5,6,skin,ink);oval(X-11,H+7,2,3,blush)
  layer(4);d.ellipse((X-15,H,X-5,H+12),(0,0,0,0))
 layer(5)
 x=X-round(dx*13)-6; y=Y-19
 wind=[0,2,5,4,2,1,3,2,0,1,2,1][f]
 end=x-round(dx*(9+wind))-wind
 for c,n in [(ink,12),('#d66b25',9),(gold,6)]:line(c,n,(x,y),(x-3,y+11),(end,y+24-lag))
 for i in [-4,-1,2,5]:line('#cc6922',2,(end+i,y+22-lag),(end+i-1,y+28-lag))
 box(X-19,y-1,39,13,'#c96325',ink,6);box(X-17,y+1,35,7,gold,None,4)
 line(cream,2,(X-12,y+2),(X+5,y+3),(X+13,y+2))
 for i in range(-12,16,7):line('#e98929',1,(X+i,y+5),(X+i-2,y+8))
 if row>4:parts=[p.transpose(Image.Transpose.FLIP_LEFT_RIGHT) for p in parts]
 out=Image.new('RGBA',(96,144))
 for i,p in enumerate(parts):
  sheets[i].paste(p,(96*f,144*row))
  if i==4:p=ImageChops.multiply(p,Image.new('RGBA',p.size,(61,43,79,255)))
  out.alpha_composite(p)
 return out
frames=[]
for f in range(12):
 page=Image.new('RGB',(384,288),'#95b3bb')
 for row in range(8):
  p=draw(row,f); x=row%4*96;y=row//4*144
  ImageDraw.Draw(page).ellipse((x+23,y+126,x+73,y+137),'#7797a5')
  page.paste(p,(x,y),p)
 frames.append(page.resize((768,576),0))


layers=[]
for i,(name,s) in enumerate(zip(ids,sheets)):
 s.save(dest/(name+'.png'))
 layers.append(dict(item=name,path='Town8/'+name,order=10+i*10,dye=i==4,top=min(s.crop((0,y,1152,y+144)).getbbox()[1] for y in range(0,1152,144) if s.crop((0,y,1152,y+144)).getbbox())))
manifest = dest / 'manifest.json'
data = json.loads(manifest.read_text()) if manifest.exists() else dict(cellWidth=96,cellHeight=144,footX=48,footY=132,ppu=144,cycle=.45,idleFps=4)
data['layers'] = layers + [l for l in data.get('layers', []) if l['path'] not in {v['path'] for v in layers}]
manifest.write_text(json.dumps(data, indent=2))

from PIL import Image,ImageDraw,ImageChops
import json,math,os
os.chdir(os.path.dirname(os.path.abspath(__file__)))
from pathlib import Path
from functools import lru_cache
from PIL import ImageOps,ImageColor
import re
src=Path('../../client/Assets/Pixelive')
assets=src/'Resources/Tailor/Layers'
catalog=re.findall(r't\["(.*?)"\] = d;',(src/'PixeliveTailorLayers.cs').read_text('utf8'))
@lru_cache(None)
def chip(name,view,w,h,gray=False):
 suffix='5' if '_bag_' in name and view in (1,3) else '*'
 path=next(assets.glob(f"{name}_{int(name[0]=='f')}_{view}_{suffix}.png"))
 im=Image.open(path).convert('RGBA')
 im=im.resize((w,h),Image.Resampling.LANCZOS)
 im.putalpha(im.getchannel('A').point(lambda n:255 if n>=110 else 0))
 if gray:
  v=ImageOps.grayscale(im).point(lambda n:min(255,round(n*1.55+28)))
  im=Image.merge('RGBA',(v,v,v,im.getchannel('A')))
 return im
def shades(col):
 rgb=ImageColor.getrgb('#'+col)
 return tuple('#'+col for _ in [1])+tuple(tuple(min(255,int(n*v)) for n in rgb) for v in [1.36,.61])
ink='#261b32'; skin='#ffd4af'; blush='#ed937f'; purple='#57406c'; light='#826090'; dark='#392a50'; gold='#ffbd42'; cream='#ffedbd'
@lru_cache(None)
def west_cap(key,w,h):
 # Draw in the wearer's left profile, with light from upper screen left.
 im=Image.new('RGBA',(w,h))
 d=ImageDraw.Draw(im)
 if key=='f_hat_3':
  # The right-side tassel is behind the crown. Only the folded tip
  # and the continuous ochre hatband are visible from the left.
  edge,base,shade,light='#392051','#8547c6','#5d338e','#ab73df'
  d.polygon([(10,26),(15,17),(20,9),(27,4),(36,3),(43,6),(47,12),(41,11),(36,10),(39,17),(46,26)],base,edge,2)
  d.polygon([(31,6),(38,6),(43,9),(34,8),(36,16),(42,24),(34,23)],shade)
  d.line([(17,18),(22,11),(28,7),(32,6)],light,3)
  d.polygon([(12,21),(26,19),(41,20),(44,25),(12,26)],'#eac576',edge)
  d.line([(16,22),(25,21),(31,21)],'#fff0aa',2)
  d.polygon([(1,27),(9,24),(29,23),(48,24),(55,28),(54,31),(43,30),(30,32),(13,31),(3,33)],shade,edge,2)
  d.line([(5,28),(16,26),(32,25),(49,27)],base,3)
  d.line([(7,28),(19,26)],light,1)
  return im
 blue=key=='f_hat_1'
 edge,base,shade,light=(('#283f77','#5884d4','#38599c','#99bcec') if blue else ('#102e29','#2b6951','#1b4636','#438462'))
 mid=w//2
 d.pieslice((4,9,w-4,43),180,360,base,edge,2)
 # Clip by geometry of the rolled cuff, not by sampling an east cell.
 d.polygon([(mid+3,11),(w-11,15),(w-6,22),(w-5,28),(mid+9,25)],shade)
 for x in range(10,w-8,6):
  d.line([(mid+(x-mid)//2,13),(x,21),(x-1,26)],light if x<mid else shade,2)
 if blue:
  for x in range(8,w-7,7):
   d.line([(x,20),(x+3,17),(x+6,20),(x+3,23),(x,20)],'#f6faff',2)
 d.rounded_rectangle((2,24,w-3,h-2),4,shade,edge,2)
 d.line([(6,26),(mid,25),(w-7,26)],base,2)
 for x in range(6,w-5,4):d.line([(x,28),(x,h-5)],light if x<mid else base,1)
 d.ellipse((mid-4,2,mid+10,14),'#f6faff' if blue else light,edge,2)
 d.ellipse((mid-1,4,mid+5,9),'#ffffff' if blue else '#72ae80')
 return im

def draw(row,f,sex,style,boot_masks=None,owners=None):
 girl=sex=='f'
 ids=[sex+'_'+k+'_'+str(0 if k in ('body','face') else style) for k in ['body','shoe','coat','face','hair','hat','pin']]+['u_'+k+'_'+str(style) for k in ['scarf','glass','bag']]
 purple,light,dark=shades((['aa1639','4585c4','ad5429','7542ad','287951','ce3973'] if girl else ['57406c','ae1733','71404a','dac09e','354568','374370'])[style])
 if not girl and not style:purple,light,dark='#57406c','#826090','#392a50'
 boot,toec,sole=shades((['af1d36','317ea9','85432c','904693','287755','d45c88'] if girl else ['944d38','2e6595','74702c','963e87','217859','88443e'])[style])
 lace=['ffbd42','a8ddff','faea69','ffb7ee','8fffd0','ffb89e'][style]
 lace='#'+lace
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
 # Anatomical right is s=-1. Project the same joints in all eight views.
 dx,dy=[(0,-1),(.707,-.707),(1,0),(.707,.707),(0,1),(-.707,.707),(-1,0),(-.707,-.707)][row]
 facing=-1 if dx<0 else 1
 profile=3 if dx<0 else 1
 walk=f<8
 t=f if walk else 8
 bob=[0,1,0,0,0,1,0,0,0,-1,-1,0][f]
 sway=[0,1,1,0,0,-1,-1,0,0,0,0,0][f]
 hip=48-round(sway*dy)
 X=48; Y=85+(0 if walk else bob); H=42+bob
 def phase(i):return (t+4*i)%8 if walk else 8
 def pos(s,z,r):return round(48+dx*z+s*dy*r),round(dy*z*.34-s*dx*2.5)
 legs=[]
 for i,s in enumerate([-1,1]):
  k=phase(i); stride=[16,8,0,-8,-16,-15,-6,8,0][k]
  # On rear diagonals the heel passes behind the near shin just before contact.
  if a==1 and k==7:stride=5
  # Target the lowest sole pixel, compensating for toe roll in profile.
  x,z=pos(s,stride,8)
  tilt=round(abs(dx)*[-3,0,0,0,1,1,0,-1,0][k])
  lift=[0,0,0,0,2,3,5,2,0] if dx else [0,0,0,0,2,5,6,3,0]
  y=131-lift[k]-max(0,tilt)
  knee,q=pos(s,[8,6,2,-2,-6,1,9,11,0][k],8)
  legs.append((z,x,y,k,knee,106+q+bob-[0,1,0,0,0,3,6,4,0][k],hip+round(s*7*dy),tilt,i))
 for z,x,y,k,j,h,u,tilt,i in sorted(legs):
  # A nearer shin occludes the boot already painted behind it.
  limb=Image.new('RGBA',(96,144))
  d=ImageDraw.Draw(limb)
  for c,w in [(ink,15),('#49344a',11),('#775064',6)]:
   line(c,w,(u,Y+6),(j,h),(x,y-10))
   oval(j,h,w//2,w//2,c)
  if owners is not None:owners.paste(0,(0,0,96,144),limb.getchannel("A"))
  parts[0].alpha_composite(limb)
  parts[1].paste((0,0,0,0),(0,0,96,144),limb.getchannel('A'))
  boot_image=Image.new("RGBA",(96,144))
  d=ImageDraw.Draw(boot_image)
  toe=round(dx*6)
  l=x-7*facing; r=x+7*facing+toe
  box(x-7,y-18,15,16,boot,ink,4)
  poly(ink,(l,y-7),(x+5*facing,y-10),(r,y-7+tilt),(r+facing,y-2+tilt),(r-facing,y+tilt),(l+facing,y),(l-facing,y-2))
  poly(toec,(l+facing,y-6),(x+4*facing,y-8),(r-2*facing,y-6+tilt),(r-facing,y-3+tilt),(l+facing,y-3))
  line('#f5a65d',2,(x,y-6),(x+4*facing,y-6))
  box(x-8,y-21,17,7,cream,ink)
  for v in [-13,-10]:line(lace,1,(x-3,v+y),(x+4,v+y+2));line(lace,1,(x+4,v+y),(x-3,v+y+2))
  if girl and not back:
   for sign in (-1,1):
    oval(x+sign*4,y-13,3,3,boot,ink)
    line(lace,1,(x,y-13),(x+sign*4,y-9))
   oval(x,y-13,2,2,gold)
  if back:box(x-5,y-13,11,5,sole)
  if boot_masks is not None:boot_masks[i]=boot_image.getchannel("A")
  if owners is not None:owners.paste(i+1,(0,0,96,144),boot_image.getchannel("A"))
  parts[1].alpha_composite(boot_image)
 layer(0);oval(X,Y-6,12,19,skin,ink);box(X-7,Y-32,15,20,skin,ink)
 layer(2)
 swing=[12,9,1,-7,-11,-8,-1,8,0]
 def arm(s):
  k=phase(int(s<0)); reach=swing[k]
  u=X+round(s*16*dy); v=Y-15
  e=u+round(dx*(reach*.38-3)+s*4*dy); j=v+15+round(dy*reach*.16)
  w=u+round(dx*reach+s*5*dy); h=v+26+round(dy*reach*.45)-abs(reach)//4
  if not walk:e,j=u+round(-4*dx+s*4*dy),v+14
  # Keep the upper sleeve attached to a level shoulder as the elbow turns.
  for color,width in [(ink,16),(dark,12),(purple,9)]:
   if walk:
    oval(u,v+3,width//2,width//2,color)
    line(color,width,(u,v+3),(u,v+6),(e,j),(w,h))
   else:
    line(color,width,(u,v),(e,j),(w,h))
   oval(e,j,width//2,width//2,color)
  oval(w,h+4,6,6,'#85453e',ink);box(w-7,h-5,15,8,cream,ink)
  line(light,2,(u-3,v),(e-3,j-2))
 far=facing if dx else (-1 if dy*swing[t]>0 else 1)
 arm(far)
 w=14 if side else 18
 b=Y+14+int(girl)*5; lag=[0,1,1,0,0,1,1,0,0,0,1,2][f]
 for n,c in [(0,ink),(2,purple)]:
  poly(c,(X-w+n,Y-14),(X-10,Y-23+n),(X+10,Y-23+n),(X+w-n,Y-14),(X+w+3-n,b-n+lag),(X,b+4-n),(X-w-3+n,b-n-lag))
 line(dark,4,(X-w,b-4-lag),(X,b),(X+w,b-4+lag))
 line(light,1,(X-w,b-6-lag),(X,b-2),(X+w,b-6+lag))
 m=X+round(dx*12)
 if a>=3:
  line(ink,3,(m,Y-18),(m,b+1))
  for v in [-10,-2,6]:
   box(m-6,Y+v,13,5,ink);box(m-5,Y+v+1,11,2,gold);box(m-3,Y+v,3,4,cream)
  for angle in range(0,180,45) if row in (3,4) else ():
   i=round(5*math.cos(math.radians(angle)));j=round(5*math.sin(math.radians(angle)))
   line(gold,1,(m-11-i,Y-9-j),(m-11+i,Y-9+j))
 else:
  line(dark,2,(X,Y-13),(X,b-2));box(X-9,Y,19,6,dark,ink);box(X-6,Y+2,3,2,gold)
 if girl:
  flare=20 if side else 24
  for pad,c in [(0,ink),(2,cream),(5,dark),(7,purple)]:
   poly(c,(X-12,Y-4),(X+12,Y-4),(X+flare-pad,b-1+lag),(X+9,b+5-pad),(X-8,b+5-pad),(X-flare+pad,b-1-lag))
  for i in range(-2,3):
   j=X+i*8;v=b-5-abs(i)+round(i*lag/2)
   line(gold,1,(j-2,v),(j+2,v));line(gold,1,(j,v-2),(j,v+2))
   oval(j,v,1,1,cream)
  line(dark,3,(X-13,Y-1),(X+13,Y-1))
  for sign in [-1,1]:
   oval(X+sign*5,Y-1,5,4,light,ink)
  oval(X,Y-1,3,3,gold,ink)
 elif style==4:
  box(X-9,Y-13,19,25,purple)
  for i in [-5,5]:
   for j in [-8,0,8]:oval(X+i,Y+j,2,2,gold,ink)
 elif style==3:
  box(X-11,Y-16,23,27,purple)
  for i in range(-10,12,4):
   line(light,1,(X+i,Y-13),(X+i,Y+11))
 if girl or style:
  for i in range(-12,13,4):oval(X+i,Y-20+3-abs(i)//4,5,5,cream)
  if girl:
   for i in [-1,1]:oval(X+i*4,Y-10,5,4,dark,ink)
   oval(X,Y-10,2,2,gold)
 arm(-far)
 layer(0)
 oval(X,H,19,19,blush,ink);oval(X,H-1,17,17,skin)
 def head(x,y):return X+round(x*.8),H+round(y*.8)
 def eye(i):
  x,y=head(i,5)
  line('#562c37',2,(x-3,y-6),(x+1,y-7),(x+3,y-6))
  oval(x,y+5,4,2,'#ffa18d')
  if f==11:line(ink,2,(x-3,y+1),(x+3,y+1));return
  oval(x,y,4,5,'#fff7e6');oval(x,y,3,5,ink);oval(x,y+2,2,2,'#b5552f' if girl else '#7667b5');box(x-2,y-3,3,3,'white');box(x+1,y+2,1,1,cream)
 layer(3)
 eyes={2:[16],3:[-3,16],4:[-11,11],5:[-16,3],6:[-16]}.get(row,[])
 if a>=2:
  for i in eyes:
   eye(i)
  if girl:oval(X+round(13*dx),H+11,3,2,blush,ink)
  q=X+round(13*dx);line('#a55050',1,(q-2,H+11),(q,H+12),(q+2,H+11))
 hair_lag=0 if walk else lag
 layer(4)
 def gray(n):return (n,n,n,255)
 oval(X,H-6,21,16,gray(152),gray(55))
 if back:oval(X-1,H+1,19,16,gray(116),gray(56))
 else:
  d.rectangle((X-24,H-5,X+27,H+13),(0,0,0,0))
  if a<4:oval(X-12*facing,H-2,9,12,gray(132),gray(55))
 def lock(x,y,u,v,w):
  def pt(i,j):return head(i,j)
  poly(gray(55),pt(x-w,y),pt(x,y-6),pt(x+w,y),pt(u,v),pt(x-w,y+5))
  poly(gray(181),pt(x-w+2,y),pt(x,y-4),pt(x+w-2,y),pt(u+(1 if u<x else -1),v-4),pt(x-w+2,y+4))
  line(gray(246),2,pt(x-w+3,y),pt(x,y-2),pt(x+3,y-1))
 if back:
  for i in range(-2,3):lock(i*8,5-abs(i),i*9-3,18-abs(i)*2+hair_lag,8)
 for args in [(-19,-8,-29,3,7),(-15,-15,-30,-10,8),(-9,-19,-22,-24,7),(1,-20,-4,-29,9),(10,-18,20,-26,9),(18,-13,29,-14,7),(19,-10,27,0,7),(-15,-10,-21,6,8),(-8,-13,-13,-1,9),(1,-14,-6,-4+hair_lag,9),(9,-13,5,-2+hair_lag,8),(16,-12,21,-4+hair_lag,7)]:lock(*args)
 if a in (1,2,3):
  ear=X-8*facing
  layer(3);oval(ear,H+5,4,5,skin,ink);oval(ear-facing,H+6,2,3,blush)
  layer(4);d.ellipse((ear-4,H,ear+4,H+10),(0,0,0,0))
 view=[2,2,1,0,0,0,3,2][row]
 if girl or style or side:
  parts[4]=Image.new('RGBA',(96,144))
  hw=([69,60,56,55,51,52] if girl else [48,48,45,49,48,48])[style]
  hh=([52,42,58,45,55,56] if girl else [36,36,34,36,36,37])[style]
  if side:hw-=5
  tx=X-hw//2+facing*(-4 if side else 2 if a==3 else -2 if a==1 else 0)
  ty=H-23
  if back:
   layer(4);oval(X,H-1,19,19,gray(108),gray(52))
  parts[4].alpha_composite(chip(ids[4],view,hw,hh,True),(tx,ty))
  layer(4)
  if a>=2:
   for i in eyes:
    cx,cy=head(i,5);d.ellipse((cx-5,cy-6,cx+5,cy+6),(0,0,0,0))
  if girl and style in (0,2,3,4,5):
   for sign in ([-facing] if side else [-1,1]):
    cx=X+sign*(hw//2-6)-round(dx*3);cy=ty+hh-9
    line(gray(105),4,(cx,cy-5),(cx+hair_lag,cy+2),(cx+hair_lag-sign*3,cy+5))
    line(gray(207),1,(cx,cy-4),(cx+hair_lag,cy+2))
 layer(7)
 x=X-round(dx*13+dy*6); y=Y-25
 wind=[0,2,5,4,2,1,3,2,0,1,2,1][f]
 end=max(8,min(87,x-round(dx*(15+wind)+dy*wind)))
 for c,n in [(ink,12),('#d66b25',9),(gold,6)]:line(c,n,(x,y),(x-round(dx*6+dy*4),y+15),(end,y+37-lag))
 line(cream,2,(end-4,y+32-lag),(end+4,y+34-lag))
 for i in [-4,-1,2,5]:line('#cc6922',2,(end+i,y+35-lag),(end+i-1,y+42-lag))
 box(X-19,y-1,39,13,'#c96325',ink,6);box(X-17,y+1,35,7,gold,None,4)
 line(cream,2,(X-12,y+2),(X+5,y+3),(X+13,y+2))
 for i in range(-12,16,7):line('#e98929',1,(X+i,y+5),(X+i-2,y+8))
 if style:
  tint,shine,shade=shades(['ffbd42','74b4ff','9ace3b','ff84ce','40dca3','ff855d'][style])
  for old,new in [(gold,tint),('#d66b25',shade),('#cc6922',shade),('#c96325',shade),('#e98929',shine)]:
   rgb=ImageColor.getrgb(old)
   color=ImageColor.getrgb(new) if isinstance(new,str) else new
   mask=ImageChops.difference(parts[7].convert('RGB'),Image.new('RGB',(96,144),rgb))
   r,g,b=mask.split();mask=ImageChops.lighter(r,ImageChops.lighter(g,b)).point(lambda v:255 if v==0 else 0)
   parts[7].paste((*color,255),(0,0,96,144),mask)
 # Caps, barrettes and knapsacks retain the V3 pixel motifs.
 hw,hh=([(50,31),(50,36),(51,39),(58,36),(51,36),(31,21)] if girl else [(49,25),(49,26),(51,40),(48,35),(51,35),(51,26)])[style]
 hy=H-([28,35,30,36,35,34] if girl else [26,27,30,34,34,27])[style]
 cap=west_cap(ids[5],hw,hh) if row==6 and ids[5] in ('f_hat_3','f_hat_1','m_hat_3') else chip(ids[5],view,hw,hh)
 parts[5].alpha_composite(cap,(X-hw//2+round(dx*2),hy))
 if row in [0,1,2,3,4]:
  px=[X+6,X-1,X-12,X-21,X-22][row]
  parts[6].alpha_composite(chip(ids[6],view,16,12),(px,H-12))
 if a>=2:
  layer(8)
  rim=['#fdb83f','#513e49','#c63242','#91c6ec','#c950a2','#a56b37'][style]
  centers=sorted(round(i*.8) for i in eyes)
  if a==2:line(rim,2,(X-8*facing,H+3),(X+9*facing,H+3))
  else:line(rim,2,(X+centers[0]+6,H+3),(X+centers[1]-6,H+3))
  for j in centers:
   u=X+j;v=H+4
   for w,c in [(3,ink),(1,rim)]:
    if style==4:line(c,w,(u,v+7),(u-7,v),(u-6,v-5),(u-3,v-6),(u,v-4),(u+4,v-6),(u+7,v-4),(u+6,v+1),(u,v+7))
    elif style in (1,3):d.rounded_rectangle((u-7,v-6,u+7,v+6),3,None,c,w)
    else:d.ellipse((u-7,v-7,u+7,v+7),None,c,w)
   line(cream,1,(u-5,v-3),(u-3,v-5))
 layer(9)
 by=Y-17+lag
 if a<=2:
  bw=(56 if style==5 else 33) if not side else 21
  parts[9].alpha_composite(chip(ids[9],profile if side else 2,bw,32),(X-bw//2-round(dx*(27 if side else 24)),by))
 else:
  if a==3:parts[9].alpha_composite(chip(ids[9],profile,18,29),(X-35 if dx>0 else X+17,by))
  for sign in ([-1,1] if a==4 else [-facing]):
   u=X+sign*13
   line(ink,5,(u,Y-17),(u+sign*2,Y-8),(u+sign*2,Y))
   line(['#ab6d44','#bc2935','#445c99','#f6b8be','#683899','#f8bd65'][style],3,(u,Y-17),(u+sign*2,Y-8),(u+sign*2,Y))
   box(u+sign*2-2,Y-7,5,4,gold)
 # The scarf knot sits on the right shoulder. Behind the left shoulder
 # the tail passes behind the coat, leaving the collar in front.
 if row in (5,6,7):
  mask=parts[2].getchannel('A')
  ImageDraw.Draw(mask).rectangle((0,0,95,Y-14),0)
  parts[7].paste((0,0,0,0),(0,0,96,144),mask)
 # Partial profile: the rear edge of the satchel stays outside the coat.
 if a==3:
  occlusion=parts[2].getchannel('A')
  ImageDraw.Draw(occlusion).rectangle((X-18,0,X+18,143),0)
  parts[9].paste((0,0,0,0),(0,0,96,144),occlusion)
 return dict(zip(ids,parts))

def generate(dest,choices,needed):
 root=Path(dest);folder=root/'Town8';folder.mkdir(parents=True,exist_ok=True)
 geometry=dict(cellWidth=96,cellHeight=144,footX=48,footY=132,ppu=144,cycle=.45,idleFps=4)
 orders=dict(body=10,shoe=20,coat=30,bag=35,face=40,hair=50,scarf=60,glass=70,hat=80,pin=90)
 layers={}
 for sex,style in choices:
  sheets={}
  for row in range(8):
   for f in range(12):
    for name,p in draw(row,f,sex,style).items():
     if name in layers or name not in needed:continue
     if name not in sheets:sheets[name]=Image.new('RGBA',(1152,1152))
     sheets[name].paste(p,(96*f,144*row))
  for name,s in sheets.items():
   kind=name.split('_')[1]
   top=132
   for r in range(8):
    for f in range(12):
     b=s.crop((96*f,144*r,96*f+96,144*r+144)).getbbox()
     if b:
      assert b[0]>0 and b[1]>0 and b[2]<96 and b[3]<144,(name,r,f,b)
      top=min(top,b[1])
   assert top<132
   s.save(folder/(name+'.png'))
   layers[name]=dict(item=name,path='Town8/'+name,order=orders[kind],dye=kind=='hair',top=top)
   if kind=='bag':layers[name]['orderByDirection']=[65,65,35,35,35,35,65,65]
 assert set(layers)==set(needed)
 geometry['layers']=list(layers.values())
 (folder/'manifest.json').write_text(json.dumps(geometry,indent=2))
 return root
male='m_body_0 m_shoe_0 m_coat_0 m_face_0 m_hair_0 u_scarf_0'.split()
female='f_body_0 f_shoe_0 f_coat_0 f_face_0 f_hair_3 f_hat_0'.split()
def preview(root,groups,label):
 specs=json.loads((root/'Town8/manifest.json').read_text())['layers']
 cache={}
 def paint(names,r,f):
  out=Image.new('RGBA',(96,144),'#93b4be')
  ImageDraw.Draw(out).ellipse((22,126,74,137),'#7393a5')
  for l in sorted(specs,key=lambda l:l.get('orderByDirection',[l['order']]*8)[r]):
   n=l['item']
   if n not in names:continue
   if n not in cache:cache[n]=Image.open(root/(l['path']+'.png')).convert('RGBA')
   p=cache[n].crop((96*f,144*r,96*f+96,144*r+144))
   if l['dye']:p=ImageChops.multiply(p,Image.new('RGBA',p.size,(148,64,58,255) if n[0]=='f' else (61,43,79,255)))
   out.alpha_composite(p)
  return out.convert('RGB')
 frames=[]
 for f in range(12):
  page=Image.new('RGB',(768,144*len(groups)))
  for i,g in enumerate(groups):
   for r in range(8):page.paste(paint(g,r,f),(96*r,144*i))
  frames.append(page)
 frames[8].save(root/(label+'.png'))
 for kind,seq,ms in [('walk',frames[:8],100),('idle',frames[8:],250)]:
  seq[0].save(root/(label+'-'+kind+'.gif'),save_all=True,append_images=seq[1:],duration=ms,loop=0)
if __name__=='__main__':
  root=generate('04-facing',[(s,i) for s in 'mf' for i in range(6)],catalog)
  preview(root,[male,female],'defaults')
  for sex in 'mf':
   groups=[[n for n in catalog if n[0] in (sex,'u') and (n.split('_')[1] in ('body','face') or n.endswith(str(i)))] for i in range(6)]
   preview(root,groups,sex)

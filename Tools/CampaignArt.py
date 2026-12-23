from PIL import Image,ImageDraw,ImageFont,ImageColor,ImageOps
from pathlib import Path
import math,random,io,base64,json
folder=Path(__file__).resolve().parents[1]/"Assets/Resources"
tiles=folder.parents[2]/'Pixel Art Top Down - Basic 64px/Texture'
res=folder
rng=random.Random(816)
pick=rng.choice
rr=rng.randrange
def sprite(n): return Image.open(res/(n+'.png')).convert('RGBA')
def sheet(n):return Image.open(tiles/('TX '+n+'.png')).convert('RGBA')
def pal(s):return [ImageColor.getrgb('#'+c) for c in s.split()]
def recolor(im,fun):
 a=Image.new('RGBA',im.size)
 colors={c:fun(*c[:3])+(255,) if c[-1]>=128 else (0,0,0,0) for _,c in im.getcolors(99999)}
 a.putdata([colors[p] for p in im.getdata()])
 return a
def grad(p,k):return p[max(0,min(len(p)-1,int(k)))]
jade=pal('0e2133 10303b 124044 15514b 1a6250 247853 328c56 54a85b 88c963 cfe887')
field=pal('2c744f 388654 469654 53a659 7abc5d f7d579 fff6cb')
rock=pal('1a172e 2a2540 38334d 4b4661 635a70 877985 a39691 ccc0a8 ece1bd')
wood=pal('271931 4f2b38 844435 b46439 d5984b f5c573')
g=sheet('Tileset Grass')
grass=recolor(g,lambda r,g,b:grad(field,(g-102)//7) if b<66 else grad(rock,(r-88)//8) if g<148 else (255,220,146))
plants=recolor(sheet('Plant'),lambda r,g,b:grad(jade,(g-60)//11) if g>=r-25 else grad(wood,(g-29)//18))
props=recolor(sheet('Props'),lambda r,g,b:grad(rock,(g-54)//13) if b>g-22 else grad(wood,(g-28)//17))
stone=recolor(sheet('Tileset Stone Ground'),lambda r,g,b:grad(rock,(g-89)//13))
tree=[plants.crop(box) for box in [(44,22,280,310),(315,26,521,310),(585,53,751,310)]]
bush=[plants.crop(box) for box in [(73,390,123,438),(191,383,254,445),(311,377,389,446),(428,365,527,456)]]
crate=props.crop((319,35,385,127))
barrel=props.crop((321,304,383,382))
statue=props.crop((885,36,977,188))
pillar=props.crop((702,346,772,506))
broken=props.crop((830,386,900,506))
arrow=props.crop((195,319,253,387))
def start(w,h,c):
 global im,d,W,H
 W,H=w*64,h*64
 im=Image.new('RGBA',(W,H),c);d=ImageDraw.Draw(im)
def put(a,x,y):im.alpha_composite(a,(int(x),int(y)))
def spot(a,x,y,s=True):
 w,h=a.size
 if s:d.ellipse((x-w*.4,y-12,x+w*.4,y+8),fill='#1b2336' if H>700 else '#245549')
 put(a,x-w//2,y-h)
def rect(x,y,w,h,c):d.rectangle((x,y,x+w-1,y+h-1),c)
def tile(a,x,y):return a.crop((x*64,y*64,x*64+64,y*64+64))
def gem(x,y,r,c):
 d.polygon([(x,y-r),(x+r,y),(x,y+r),(x-r,y)],c)
def cross(x,y,c):
 rect(x-10,y-3,21,7,c);rect(x-3,y-10,7,21,c)
def heal(x,y):
 for r,c in [(22,'#11263a'),(19,'#a3ffb6'),(15,'#19865d')]: d.ellipse((x-r,y-r,x+r,y+r),c)
 cross(x,y,'#f8ffe2')
def chevron(x,y,down=False):
 for n in (-10,10):
  for w,c in [(15,'#463043'),(8,'#ffde83')]:
   pts=[(x+n-6,y-12),(x+n+5,y),(x+n-6,y+12)] if not down else [(x-12,y+n-6),(x,y+n+5),(x+12,y+n-6)]
   d.line(pts,c,w,joint='curve')
def light(x,y,fire=False):
 for i,c in enumerate(['#2c1c36','#a1493b','#ff8937','#ffe66c','#fff6d8'] if fire else ['#241939','#602ba6','#9b5de2','#c996ff','#fff8ee']):
  gem(x,y,19-i*4,c)
def wall(x,y,w,h):
 for j in range(0,h,32):
  for k in range(0,w,64):
   a=x+k;b=y+j
   rect(a,b,64,32,rock[0]);rect(a+3,b+2,59,27,pick(rock[2:4]));rect(a+3,b+2,59,5,rock[5]);rect(a+4,b+21,57,7,rock[1])
def lawn():
 start(64,20,field[2])
 for y in range(20):
  for x in range(64):
   row=10+round(1.25*math.sin(x*.31))
   a=tile(grass,rr(8),rr(4))
   if abs(y-row)<=1 or (abs(y-row)<4 and rr(3)==0):
    a=tile(grass,pick([0,1,0,1] if abs(y-row)<=1 else [2,3,4,5]),pick([4,5,6]))
   put(a,x*64,y*64)
 for x in range(-80,W+160,106):
  for y in (rr(95,158),rr(220,288),rr(1270,1315),rr(1380,1460)):
   spot(pick(tree),x+rr(-28,28),y,False)
 for x in range(0,W,49):
  for y in (rr(265,323),rr(1002,1100)):
   spot(pick(bush),x,y)
 for x in range(80,W,360):
  spot(pick([crate,barrel]),x,320)
  spot(pick(bush),x+32,328)
  spot(pick([barrel,broken]),x+75,1010)
  spot(pick(bush),x+106,1020)
 for x in [280,1180,1790,2300,3160,3700]:spot(arrow,x,510)
 for x in (2048,3968):
  wall(x-32,0,64,512);wall(x-32,768,64,H-768)
  for y in [512,919]:
   spot(pillar,x,y,False);light(x,y-123)
  chevron(x-84,640);chevron(x+70,640)
 for x in [672,1040,1472,2528,2960,3456,3700]:
  for y in [433,861]:
   if rr(2)==1:spot(pick(bush),x+100,y)
 im.save(folder/'EastRoad.png')
def sanctum():
 start(32,36,'#28132d')
 lava=pal('301833 562039 862438 b83531 e65128 fc842c ffc142')
 for y in range(0,H,8):
  for x in range(0,W,8):
   n=math.sin(x*.022+math.sin(y*.024))+math.sin(y*.034+x*.017)+math.sin(x*.04-y*.017)
   rect(x,y,8,8,grad(lava,2.8+n*1.32+rr(-1,2)*.3))
 for i in range(1300):
  x,y=rr(W),rr(H);rect(x,y,rr(3,10),3,pick(['#ffb443','#ffecd3','#f14631']))
 for y in range(36):
  for x in range(32):
   u,v=abs(x-15.5),abs(y-21.5)
   if (u<3 and y<13) or (u<14 and v<11 and u+v<21):
    put(tile(stone,1,1),x*64,y*64)
    if rr(5)==1:put(tile(stone,1,0),x*64,y*64)
    for i in range(3):
     rect(x*64+rr(54),y*64+rr(59),rr(3,11),rr(2,6),pick(rock[2:5]))
 for x in (768,1216):wall(x,0,64,704)
 for x in (800,1248):
  for y in (170,410,666):spot(statue,x,y);light(x,y-44,True)
 for y in (260,490,660):chevron(1024,y,True)
 for x in (160,1888):
  for y in (1060,1310,1570,1810):spot(broken,x,y);light(x,y-83,True)
 for x in (498,760,1288,1550):
  for y in (760,2090):spot(broken,x,y);light(x,y-83,True)
 for r,c,l in [(566,rock[1],8),(559,'#c27952',4),(544,rock[2],13),(511,rock[1],6),(504,'#bb7049',3),(330,rock[2],6),(185,rock[1],8),(174,'#c27952',4)]:
  d.regular_polygon((1024,1408,r),16,rotation=11.25,outline=c,width=l)
 for i in range(32):
  t=i*math.pi/16
  x,y=round(1024+530*math.cos(t)),round(1408+530*math.sin(t))
  gem(x,y,13,'#351d34');gem(x,y,8,'#ffa346')
 im.save(folder/'Sanctum.png')

lawn()
sanctum()

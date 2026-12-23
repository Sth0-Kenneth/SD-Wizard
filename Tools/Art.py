"""Assemble animation sheets, sprite cells and a layered arena from the local source packs."""
from pathlib import Path
import math, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from PIL.ImageColor import getrgb

root = Path(__file__).resolve().parents[1]
src = root.parent / 'Wizard' / 'Pixel-Art'
tiles = root.parent / 'Pixel Art Top Down - Basic v1.2.3' / 'Texture'
out = root / 'Assets' / 'Resources'
rng = random.Random(340)
pick = rng.choice
def read(p):
    return Image.open(p).convert('RGBA')
def blank(w,h):
    return Image.new('RGBA',(w,h))
def save(im,name):
    assert set(im.getchannel('A').getdata()) <= {0,255}
    im.save(out/(name+'.png'))
def crop(im,x,y,w,h):
    return im.crop((x,y,x+w,y+h))
def ramp(hexes):
    return [getrgb('#'+c) for c in hexes.split()]
leaf = ramp('122435 12363e 184547 1a5547 23644d 297653 388657 569859 7aaf5d a2c966 cce578')
stone = ramp('192235 26344b 36455b 48566b 596a7e 728593 8e9da3 b1beb7 e5e2c4')
def mapped(im,fun):
    result=blank(*im.size)
    result.putdata([(*fun(r,g,b),255) if a>=128 else (0,0,0,0) for r,g,b,a in im.getdata()])
    return result
def slate(r,g,b):
    return stone[min(8,max(0,(r+g-84)//28))]
def foliage(r,g,b):
    return leaf[min(10,max(0,(r+g-75)//23))] if g>=r-21 else stone[min(4,g//26)]
plants=mapped(read(tiles/'TX Plant.png'),foliage)
props=mapped(read(tiles/'TX Props.png'),slate)
wall=mapped(read(tiles/'TX Tileset Wall.png'),slate)
grass=read(tiles/'TX Tileset Grass.png')
def turf(r,g,b):
    if b<50:
        return ramp_grass[min(4,max(0,(g-101)//7))]
    if b<99 or r>165: return (255,219,127) if r>160 else (39,101,76)
    return (175,210,132)
ramp_grass=ramp('397f52 408b56 489556 55a05c 75b65e')
field=mapped(grass,turf)
ground=blank(768,432)
draw=ImageDraw.Draw(ground)
def put(im,x,y):
    ground.alpha_composite(im,(int(x),int(y)))
def oval(x,y,a,b,c):
    draw.ellipse((x-a,y-b,x+a,y+b),fill=c)
def shade(x,y,a,b):
    oval(x+4,y+3,a,b,'#336e54')
    oval(x,y,a-2,b-1,'#255451')
for y in range(0,432,32):
    for x in range(0,768,32):
        put(crop(field,rng.randrange(8)*32,rng.randrange(4)*32,32,32),x,y)
# Stone courses and broken edges from the 16 px cobbles
def paver(r,g,b):
    if b<50:return (72,149,86)
    return stone[3 if r<110 else 4 if r<122 else 5 if r<129 else 6 if r<140 else 7]
paving=mapped(grass,paver)
for y in range(80,384,16):
    for x in range(48,720,16):
        u,v=abs(x+8-384),abs(y+8-232)
        dist=min(abs(u-128)-16,abs(v-80)-16,math.hypot(u,v)-70, max(v-16,u-208))
        if dist<0 or dist<22 and rng.random()<0.32:
            cell=crop(paving,rng.randrange(4)*16,rng.randrange(8,12)*16,16,16)
            if dist>0: cell=crop(paving,pick([2,3,8,10])*16,pick([10,11,12])*16,16,16)
            put(cell,x,y)
# Central inlaid sun compass
cx,cy=384,232
for r,c in [(67,'#336953'),(65,'#48596b'),(63,'#c1ceb1'),(61,'#7e9491'),(53,'#506578'),(51,'#a6b6aa'),(49,'#667d86'),(44,'#708a8e')]:
    oval(cx,cy,r,r,c)
def radial(i,r):
    a=i*math.pi/16
    return (cx+round(math.cos(a)*r),cy+round(math.sin(a)*r))
for i in range(32):
    draw.line((radial(i,54),radial(i,61)),'#596d77')
    if i%2==0: draw.line((radial(i,45),radial(i,48)),'#cad0aa',2)
for i in range(0,32,4):
    tip=radial(i,44 if i%8==0 else 31)
    draw.polygon([tip,radial(i-2,14),(cx,cy)],'#c9c493')
    draw.polygon([tip,radial(i+2,14),(cx,cy)],'#9c9f85')
for r,c in [(11,'#475967'),(8,'#f8d58d'),(5,'#51938b')]:
    draw.polygon([radial(i,r) for i in range(0,32,8)],c)
# Botanical clusters and wildflowers
bushes=[crop(plants,*p) for p in [(36,195,26,25),(95,192,32,32),(155,186,40,40),(215,183,49,46),(345,185,46,45)]]
trees=[crop(plants,*p) for p in [(22,14,116,140),(160,14,100,140),(294,25,81,129)]]
def shrub(x,y):
    im=pick(bushes)
    shade(x,y-4,im.width//2,7)
    put(im,x-im.width//2,y-im.height)
for _ in range(88):
    x,y=rng.randrange(70,700),rng.randrange(87,377)
    if ground.getpixel((x,y))[:3] not in ramp_grass:continue
    for j in range(rng.randrange(2,6)):
        u,v=x+rng.randint(-7,7),y+rng.randint(-6,6)
        draw.line((u,v,u,v+3),'#236450')
        draw.line((u-1,v,u+1,v),pick(['#fff4ae','#f9bd66','#bfe98c','#a6d768']))
# Boundary wall, corner towers, pennants
for x in range(0,768,64):
    put(crop(wall,32,38,64,56),x,21)
    put(crop(wall,32,38,64,56),x,380)
for x in range(0,768,32):
    for y in [17,376]:
        draw.rectangle((x,y,x+31,y+10),'#34445b')
        draw.rectangle((x+1,y,x+30,y+7),'#8f9f9d')
        draw.line((x+1,y,x+30,y),'#ced3ad')
for x in range(0,770,14):
    if rng.random()<0.7: shrub(x,rng.randint(77,94))
    shrub(x,rng.randint(406,420))
for x in [29,739]:
    for y in range(45,430,23): shrub(x+rng.randint(-14,14),y)
    for y in [80,172,272,378,475]:
        tree=pick(trees)
        put(tree,x-tree.width//2,y-tree.height)
    for y in range(83,430,28): shrub(x+rng.randrange(-15,18),y)
for x in [112,256,512,656]:
    side=x<384
    put(crop(props,350,172,36,81),x-18,5)
    draw.line((x-16,45,x+16,45),'#f4ca71',3)
    for w,y,c in [(12,46,'#192541'),(11,46,'#efc26b'),(9,46,'#2756a2' if side else '#a63245')]:
        draw.polygon([(x-w,y),(x+w,y),(x+w,74),(x,74+w),(x-w,74)],c)
    draw.polygon([(x,50),(x+2,60),(x+7,62),(x+2,64),(x,75),(x-2,64),(x-7,62),(x-2,60)],'#fff2b3')
    shrub(x-35,87)
    shrub(x+35,84)
# Render the campaign floor with its own pair of pillar shadows.
base=ground.copy()
for x in [256,512]:
    for y in [152,312]:
        shade(x,y+9,25,10)
# Light falloff in steps around the outside
for y in range(432):
    for x in range(768):
        d=min(x,767-x,(y-30)*1.15,(411-y)*1.15)
        if d>=110:continue
        k=max(0, min(9,int((110-d)/12)))
        r,g,b,a=ground.getpixel((x,y))
        ground.putpixel((x,y),(r*(20-k)//20,g*(21-k)//21,b*(26-k)//26+k*2,255))
save(ground,'Courtyard')
for x in [256,512]:
    for y in [152,312]:
        region=(x-25,y-3,x+31,y+24)
        ground.paste(base.crop(region),region)
shade(324,183,25,10)
shade(444,299,25,10)
save(ground,'OuterGate')
# Individual cover and spell sprites
pillar=blank(48,64)
pillar.alpha_composite(crop(props,350,215,36,38),(6,26))
pillar.alpha_composite(crop(props,350,172,36,27),(6,0))
pd=ImageDraw.Draw(pillar)
for r,c in [(8,'#283748'),(6,'#ffdb7c'),(4,'#40b997'),(2,'#c8ffdd')]:
    pd.polygon([(24,13-r),(24+r,13),(24,13+r),(24-r,13)],c)
save(pillar,'Pillar')
for name in ['Blue','Red']:
    idle=read(src/'Color-Variants'/name/'Actions'/'idle.png')
    save(crop(idle,0,64*(7 if name=='Blue' else 1),64,64),name)
    for action in ('idle','run','cast','hurt','death'):
        save(read(src/'Color-Variants'/name/'Actions'/(action+'.png')),name+action)
spell=read(src/'Starfall'/'Starfall.png')
save(spell,'Starfall')
for name,row,col in [('Bolt',2,10),('Strike',11,6),('Ward',13,6),('Burst',2,14),('Portal',15,7),('Flame',0,8),('Shard',9,8)]:
    save(crop(spell,col*64,row*64,64,64),name)
# Frost.png is authored independently by Tools/Frost.py.
# Gold title with a stepped contour and a dark extruded edge
mask=Image.new('L',(480,90))
md=ImageDraw.Draw(mask)
font=ImageFont.truetype('C:/Windows/Fonts/georgiab.ttf',62)
md.text((240,38),'SD WIZARD',anchor='mm',font=font,fill=255)
mask=mask.point(lambda a:255 if a>=128 else 0)
title=blank(480,90)
for offset,expand,c in [(6,5,'#101124'),(3,5,'#101124'),(0,5,'#101124'),(2,3,'#ad6037'),(0,3,'#ffd475'),(1,2,'#371c32'),(0,1,'#652c2e')]:
    title.paste(c,(0,offset,480,90+offset),mask.filter(ImageFilter.MaxFilter(1+expand*2)))
for y in range(90):
    color=pick(['#fff8c5']) if y<29 else '#ffe69a' if y<40 else '#ffc056' if y<51 else '#f69846'
    title.paste(color,(0,y,480,y+1),mask.crop((0,y,480,y+1)))
save(title,'Title')
images=['Blue','Red','Bolt','Strike','Ward','Burst','Portal','Pillar','Flame','Frost','Shard']
preview=Image.new('RGBA',(64*len(images),80),'#191932')
for i,name in enumerate(images):
    preview.alpha_composite(read(out/(name+'.png')),(64*i,0))
    ImageDraw.Draw(preview).text((64*i+6,65),name)
preview.resize((128*len(images),160),0).save(root/'Logs'/'Contact.png')
read(out/'Blue.png').save(root/'Tools'/'Wizard.ico',sizes=[(64,64),(32,32),(16,16)])

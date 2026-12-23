"""Temporary Outer Gate sprites. Draw separate 22px layers, export nearest at 2x."""
from pathlib import Path
from PIL import Image,ImageDraw

root=Path(__file__).resolve().parents[1]
colors=dict(zip("oxgGywtrRbBaAsS","17142e 285348 6fba47 bdeb62 ffb941 fff0c0 522437 bd3d39 f67342 50307a 9976db 543246 b0764a 686485 c1d0da".split()))
def make(ranged):
    layers={}
    def paint(name,x,y,rows):
        layer=layers[name]=Image.new("RGBA",(22,22))
        for j,row in enumerate(rows.split()):
            for i,c in enumerate(row):
                if c!=".": layer.putpixel((x+i,y+j),tuple(bytes.fromhex(colors[c]))+(255,))
    paint("boots",5,15,".oooo.ooo .oAao.oAo .ottoooto oaaaootAAo ooooo.oooo")
    paint("armor",4,10,"..oooooooo .oAAAAsAsso oasAAAAAaso oaxoaaAAsso ogxoooyyooo .ooAAoyyAao ...ooooooo")
    paint("ears",1,5,"oo.............oo oggo.........oggo .oxgo.......ogxo. ..oxxo.....oxxo.. ...ooo.....ooo...")
    paint("face",4,3,"...ooooooo ..ogGGGGggo .ogGGGGGGggo oggggggggggo oxgoooggooGo .oxyyoggoyyo .oxgggGggggo ..oxgowootwo ...oxgggxxo ....oooooo")
    if ranged:
        paint("hood",3,1,".....ooooooo ...ooBBBBBBbo ..oBBbbbbbbBbo .oBBboooooooBo .oBbo.......oo obbo obbo obbo .obbo .obbo ..obboooooooo ...obBBBBBbbo ....ooooooo")
        paint("sling",15,7,".o..o .A..A .oAoA ..oAo ...o ..oso .osSso .ossoo ..ooo")
    else:
        paint("band",2,4,".oo.ooooooooooo orRorRRRRRRRRRRo .oroorrroooorro ..oo")
        paint("spear",15,2,"....o ...oSo ..oSSo ..oSso ..oso ..oyo ..oAo ..oAo ..oAo .oAo .oAo .oAo .oAo oAo oAo oAo oAo .o")
    paint("hand",13,12,".oooo ogGggo oxggxo .oooo")
    out=Image.new("RGBA",(22,22))
    for layer in layers.values(): out.alpha_composite(layer)
    return out.resize((44,44),Image.Resampling.NEAREST)

preview=Image.new("RGB",(440,250),"#3b594b")
for i,name in enumerate(["Raider","Slinger"]):
    img=make(i)
    img.save(root/"Assets"/"Resources"/(name+".png"))
    img=img.resize((220,220),Image.Resampling.NEAREST)
    preview.paste(img,(220*i,0),img)
    ImageDraw.Draw(preview).text((85+220*i,221),name,fill="#fff0c0")
preview.save(root/"Logs"/"Goblins.png")

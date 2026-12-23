"""Build the three UI text sizes from the Japanese translations."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont

root=Path(__file__).resolve().parents[1]/'Assets'
source=(root/'Scripts/Japanese.cs').read_text(encoding='utf8')
chars=''.join(map(chr,range(32,127)))+''.join(sorted({c for c in source if ord(c)>127}))
atlas=Image.new('RGBA',(32*22,51*((len(chars)+31)//32)))
for row,size in [(0,13),(13,16),(29,22)]:
    font=ImageFont.truetype('C:/Windows/Fonts/msgothic.ttc',size)
    for i,c in enumerate(chars):
        w=size if ord(c)>127 else size//2
        x=i%32*22
        y=i//32*51+row
        cell=Image.new('RGBA',(w,size))
        ImageDraw.Draw(cell).text((0,-1 if size==13 else 0),c,font=font,fill='white')
        atlas.paste(cell,(x,y))
atlas.save(root/'Resources/Japanese.png')


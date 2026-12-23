"""Author the Frost slot icon with the PixelForge pixel-art skill."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path.home()/".codex/skills/pixel-art"))
from engine import SpriteDocument

root=Path(__file__).resolve().parents[1]
ramp=["#23399d","#245ff0","#209aff","#43d9ff","#a3faff","#f5ffff"]
doc=SpriteDocument(64,64)
doc.ensure_rig_layers(["rim","plume","heart","sparks"])
doc.layer("rim").polygon([(5,32),(21,28),(14,25),(32,26),(27,22),(42,23),(55,17),(53,22),(60,21),(56,27),(61,31),(58,36),(59,43),(51,41),(55,47),(38,41),(23,42),(28,38),(12,38),(19,35)],ramp[0])
doc.layer("plume").polygon([(4,32),(28,28),(20,26),(39,27),(33,24),(45,24),(54,20),(50,25),(58,23),(54,29),(59,31),(55,36),(57,40),(45,37),(51,44),(34,38),(28,40),(32,36),(18,37),(24,34)],ramp[1])
doc.polygon([(5,32),(38,28),(31,26),(44,27),(54,24),(50,30),(57,31),(50,35),(55,38),(42,36),(45,40),(29,35),(20,35)],ramp[2])
doc.layer("heart").polygon([(4,32),(40,28),(50,27),(45,31),(55,32),(45,34),(49,37),(36,34),(26,35)],ramp[3])
doc.polygon([(4,32),(43,29),(38,31),(48,32),(39,33),(43,35)],ramp[4])
doc.polygon([(5,32),(34,31),(40,32),(32,33)],ramp[5])
for x,y,r in [(41,18,3),(29,44,2),(58,46,2),(17,23,1)]:
    doc.layer("sparks").line(x-r,y,x+r,y,ramp[3]).line(x,y-r,x,y+r,ramp[4])
    doc.rect(x,y,x,y,ramp[5])
doc.layer("sparks").line(4,32,17,32,ramp[5])
doc.preview_image(scale=5,grid=False).save(root/"Logs/FrostIcon.png")
doc.composite(1).save(root/"Assets/Resources/Frost.png")

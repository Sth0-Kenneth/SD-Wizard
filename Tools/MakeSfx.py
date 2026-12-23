"""Prepare the two local sound packs. Requires numpy and miniaudio."""
from pathlib import Path
import sys, struct
import numpy as np

root=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(root/"Logs/AudioTools"))
import miniaudio

rate=22050
magic=root.parent/"8_RPG_Battle_Magic_SFX_free_samples"
monsters=root.parent/"Monsters SFX Vol.1"/"Monsters"

def cut(source,seconds,start=0,speed=1):
    path=next(magic.glob(source+"_*.wav")) if source.isdigit() else monsters/("Monster_"+source+".mp3")
    samples=miniaudio.decode_file(str(path),nchannels=1,sample_rate=round(rate/speed))
    a=np.asarray(samples.samples,dtype=float)[round(start*rate/speed):][:round(seconds*rate)]
    a-=a.mean()
    a*=np.minimum(1,np.arange(len(a))/(rate*.003))
    a*=np.minimum(1,np.arange(len(a))[::-1]/(rate*min(.24,seconds*.35)))
    return a/np.max(abs(a))

def layer(a,b,gain):
    a[:len(b)]+=b*gain
    return a

def spray(a):
    # Even out the source decay, then crossfade adjacent pulses at 300-350 ms.
    window=round(rate*.07)
    rms=np.sqrt(np.convolve(a*a,np.ones(window)/window,mode="same"))
    t=np.arange(len(a))/rate
    return a/np.maximum(rms,.045)*np.minimum(1,t/.045)*np.clip((.58-t)/.23,0,1)

# Sequence matches Cue in Sound.cs. Short sustained casts have overlapping tails.
cues=[
    cut("04",1.06,speed=1.12),
    spray(layer(cut("04",.58,.18,1.05),cut("25",.54,.12,1.3),.5)),
    spray(layer(cut("22",.58,.12,1.16),cut("13",.55,.09,1.3),.55)),
    layer(cut("13",.56,speed=1.36),cut("25",.32,speed=1.42),.28),
    cut("18",1.42,speed=.94),
    layer(cut("45",.96,.07,.79),cut("13",.72,.025,.77),.45),
    cut("45",.52,.24,1.35),
    cut("Roar7",1.45,.012,.82),
    cut("Grunt2",.78,.19,.83),
    cut("Hiss1",2.14,.11,.88),
    cut("Growl14",1.18,.15,1.08),
    layer(cut("Rumble2",1.45,.06),cut("Thud",.87,.32,.94),1.25),
    cut("Roar13",1.44,.12,1.07),
    layer(cut("Roar1",2.46,.06,.83),cut("Rumble2",1.94,.06,.83),.45),
]
levels=[.105,.057,.052,.079,.095,.076,.04,.13,.093,.083,.098,.125,.103,.115]
bank=root/"Assets/Resources/BattleSounds.bytes"
with bank.open("wb") as f:
    for cue,level in zip(cues,levels,strict=True):
        active=cue[:min(len(cue),rate)]
        cue*=min(.64/max(abs(cue)),level/np.sqrt(np.mean(active**2)))
        pcm=(cue*32767).astype("<i2").tobytes()
        f.write(struct.pack("<I",len(pcm)))
        f.write(pcm)
print(bank,bank.stat().st_size)

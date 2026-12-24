"""Original Perfect Puzzle soundtrack demos. Standard-library synthesizer."""
from array import array
from functools import lru_cache
from pathlib import Path
import math, wave, struct, random, sys
SR=24000
TAU=math.tau
OUT=Path(sys.argv[1]) if len(sys.argv)>1 else Path("outputs/Perfect-Puzzle-Soundtrack")
OUT.mkdir(parents=True,exist_ok=True)
# Chords are MIDI roots and intervals. Melodies use scale-independent MIDI pitches.
def chord(root, quality):
    return (root, [root+v for v in {"m":[0,3,7,10],"M":[0,4,7,11],"7":[0,4,7,10],"s":[0,5,7,10],"d":[0,3,6,10]}[quality]])
# Each phrase is one bar, with (beat, MIDI pitch, duration).
THEME=[[(0,76,1),(1.5,74,.5),(2,72,1),(3,69,.8)],
       [(0,72,1.5),(2,76,1),(3,79,.8)],
       [(0,74,1),(1,72,1),(2,71,1.5)],
       [(0,69,2),(2.5,72,.7),(3.5,71,.4)]]
# Scene-specific harmony, melodic variations, tempo, lead, accompaniment and pulse.
CUES=[
("01-Title",72,[(45,"m"),(41,"M"),(48,"M"),(43,"7")],"celesta","pad",.65,0),
("02-Prologue",82,[(48,"M"),(43,"M"),(45,"m"),(41,"M")],"piano","pluck",.8,1),
("03-Case-1-The-Goal",92,[(45,"m"),(48,"M"),(41,"M"),(43,"7")],"pluck","pad",1,2),
("04-Case-2-The-Rules",104,[(50,"m"),(46,"M"),(48,"M"),(45,"7")],"marimba","pluck",1,3),
("05-Case-3-The-Clues",76,[(41,"M"),(48,"M"),(45,"m"),(43,"s")],"celesta","pad",.65,4),
("06-Case-4-Red-Herrings",88,[(45,"m"),(46,"M"),(41,"M"),(40,"7")],"piano","pluck",.8,5),
("07-Case-5-The-Curve",100,[(50,"m"),(43,"7"),(48,"M"),(45,"m")],"marimba","pad",1,6),
("08-Case-6-The-Aha",94,[(45,"m"),(41,"M"),(50,"m"),(40,"7")],"celesta","pluck",1,7),
("09-Home-Ending",70,[(48,"M"),(41,"M"),(45,"m"),(43,"M")],"piano","pad",.55,8),
("10-Epilogue",64,[(48,"M"),(45,"m"),(41,"M"),(48,"M")],"celesta","pad",.45,9),
]
# Four-bar room themes. The recurring title contour returns at the bookends.
ROOM_THEMES={
 2:[[(0,69,1.5),(2,72,.7),(3,76,.8)],[(0,74,1),(1.5,72,.5),(2,69,1.5)],[(0,67,1),(1,69,1),(2,72,1.5)],[(0,71,2),(3,69,.8)]],
 3:[[(0,74,.5),(.5,77,.5),(1,81,1),(2.5,77,.5),(3,74,.8)],[(0,70,1),(1.5,74,.5),(2,77,1),(3,79,.8)],[(0,76,.5),(.5,74,.5),(1,72,1),(2,76,1),(3,79,.8)],[(0,76,1.5),(2,73,.7),(3,69,.8)]],
 4:[[(0,72,2),(2.5,76,1)],[(0,79,1.5),(2,76,1),(3.5,74,.4)],[(0,72,1),(1,69,2)],[(0,71,1.5),(2,74,1),(3,72,.8)]],
 5:[[(0,76,1),(1.5,75,.5),(2,72,1),(3,69,.8)],[(0,70,1.5),(2,74,1),(3,77,.8)],[(0,76,1),(1,72,1),(2.5,69,1)],[(0,71,1),(1.5,70,.5),(2,68,1.5)]],
 6:[[(0,74,1),(1,77,.5),(1.5,79,.5),(2,81,1),(3,77,.8)],[(0,79,1),(1,74,1),(2,71,1),(3,74,.8)],[(0,76,.5),(.5,74,.5),(1,72,1),(2,76,1),(3,79,.8)],[(0,76,1.5),(2,72,1),(3,69,.8)]],
 7:[[(0,76,1),(1.5,79,.5),(2,81,1),(3,76,.8)],[(0,77,1.5),(2,76,.5),(2.5,72,1)],[(0,74,1),(1,77,1),(2,81,1.5)],[(0,80,1),(1,76,1),(2,71,1.5)]],
 8:[[(0,76,2),(2.5,79,1)],[(0,76,1),(1,72,1),(2,69,2)],[(0,72,1.5),(2,76,1),(3,74,.8)],[(0,72,3)]],
 9:[[(0,79,2),(3,76,.8)],[(0,74,1.5),(2,72,1)],[(0,69,2),(2.5,72,1)],[(0,72,3)]],
}
@lru_cache(maxsize=1600)
def synth(pitch, dur_ms, instr):
    dur=dur_ms/1000
    release={"piano":.34,"celesta":.55,"pluck":.18,"marimba":.18,"pad":.35,"bass":.17}[instr]
    n=int((dur+release)*SR)
    freq=440*2**((pitch-69)/12)
    out=array('f')
    for i in range(n):
        t=i/SR
        if instr=="pad":
            env=min(1,t/.22)*min(1,max(0,(dur+release-t)/release))
            v=(math.sin(TAU*freq*t)+.28*math.sin(TAU*freq*1.003*t)+.16*math.sin(TAU*freq*2*t))*.52
        else:
            attack=.005 if instr!="bass" else .012
            env=min(1,t/attack)*min(1,max(0,(dur+release-t)/release))
            ph=TAU*freq*t
            if instr=="piano":
                v=(math.sin(ph)+.42*math.exp(-2*t)*math.sin(2*ph)+.18*math.exp(-4*t)*math.sin(3.01*ph)) * math.exp(-1.7*t)*.65
            elif instr=="celesta":
                v=(math.sin(ph)+.44*math.sin(2.01*ph)*math.exp(-3*t)+.2*math.sin(3.97*ph)*math.exp(-6*t))*math.exp(-1.9*t)*.6
            elif instr=="marimba":
                v=(math.sin(ph)+.35*math.sin(4*ph)*math.exp(-5*t))*math.exp(-3.2*t)*.72
            elif instr=="pluck":
                v=(math.sin(ph)+.3*math.sin(2*ph)*math.exp(-4*t)+.12*math.sin(3*ph)*math.exp(-6*t))*math.exp(-4*t)*.68
            else:
                v=(math.sin(ph)+.2*math.sin(2*ph))*math.exp(-1.5*t)*.7
        out.append(v*env)
    return out
def render(cue):
    name,bpm,harmony,lead,bed,pulse,variant=cue
    beat=60/bpm
    bars=12
    length=round(bars*4*beat*SR)
    left=array('f',[0])*length
    right=array('f',[0])*length
    def add(pitch, start, duration, instr, gain, pan):
        snd=synth(pitch,round(duration*beat*1000),instr)
        pos=round(start*beat*SR)
        gl=gain*math.sqrt((1-pan)/2); gr=gain*math.sqrt((1+pan)/2)
        # Wrap release tails around the loop boundary.
        for i,v in enumerate(snd):
            k=(pos+i)%length
            left[k]+=v*gl
            right[k]+=v*gr
    for b in range(bars):
        root, notes=chord(*harmony[b%4])
        t=b*4
        add(root-12,t,2.8,"bass",.23,0)
        if pulse>.7: add(root-12,t+2,1.25,"bass",.13,0)
        if bed=="pad":
            for j,p in enumerate(notes[1:3]):
                add(p,t+.12*j,3.5,"pad",.085,[-.55,.55][j])
        # Alternating arpeggios, quiet behind the melody.
        order=[1,2,3,2,1,3,2,1] if b%2==0 else [1,3,2,3,1,2,3,2]
        for j,idx in enumerate(order):
            if pulse<.6 and j%2: continue
            add(notes[idx]+12,t+j*.5,.35,"pluck",.052*pulse,(-.65 if j%2==0 else .65))
        phrase=ROOM_THEMES.get(variant,THEME)[b%4]
        # Keep the recognizable contour and adapt individual scene phrases.
        shift=[0,0,0,2,0,-1,2,0,0,0][variant]
        if b//4==1: shift+= -3 if variant in (2,4,5,7) else 0
        if b//4==2: shift+= 0
        for j,(at,p,d) in enumerate(phrase):
            if b//4==1 and j==1 and variant in (3,6): at+=.25
            # Map melody to nearest chord-compatible pitch class within the scene key.
            target=p+shift
            allowed={n%12 for _,q in [chord(*h) for h in harmony] for n in q}
            target=min((target+x for x in range(-2,3) if (target+x)%12 in allowed),key=lambda n:abs(n-target))
            if b//4==2 and b%4==3 and j==len(phrase)-1: continue
            add(target,t+at,d,lead,.21 if lead!="celesta" else .18,-.10)
    # Gentle stereo reflections, wrapped to keep the loop continuous.
    dryL=left[:]; dryR=right[:]
    for delay,amount,swap in [(0.071,.10,True),(.137,.075,False),(.233,.045,True)]:
        d=round(delay*SR)
        for i in range(length):
            k=(i+d)%length
            left[k]+=(dryR[i] if swap else dryL[i])*amount
            right[k]+=(dryL[i] if swap else dryR[i])*amount
    peak=max(max(abs(x) for x in left),max(abs(x) for x in right))
    scale=.72/max(peak,1e-6)
    pcm=array('h')
    for l,r in zip(left,right):
        pcm.append(int(max(-1,min(1,l*scale))*32767))
        pcm.append(int(max(-1,min(1,r*scale))*32767))
    if sys.byteorder!="little": pcm.byteswap()
    with wave.open(str(OUT/(name+".wav")),"wb") as f:
        f.setnchannels(2);f.setsampwidth(2);f.setframerate(SR);f.writeframes(pcm.tobytes())
    print(name,round(length/SR,1),flush=True)
for cue in CUES: render(cue)

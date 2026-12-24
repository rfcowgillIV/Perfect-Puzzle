#!/usr/bin/env python3
"""
Generates the game's music and sound effects.

Written as code for the same reason the characters are: it is reproducible, it
is reviewable in a diff, and it is original to the project with no licence to
track. Chiptune-adjacent but deliberately soft - triangle and sine rather than
raw square, slight detune, generous release - because the game is cosy rather
than arcade, and a harsh blip every time a clue is picked up would wear through
in about a minute.

Everything is 44.1kHz mono 16-bit WAV, which Unity imports natively.

    python3 Tools/gen_audio.py
"""
import math
import wave
import struct
import numpy as np

SR = 44100
OUT = "../Assets/_Project/Audio"

# A minor pentatonic-ish palette: enough colour for a mystery, no sour notes.
NOTE = {
    "A2": 110.00, "C3": 130.81, "D3": 146.83, "E3": 164.81, "G3": 196.00,
    "A3": 220.00, "C4": 261.63, "D4": 293.66, "E4": 329.63, "F4": 349.23,
    "G4": 392.00, "A4": 440.00, "C5": 523.25, "D5": 587.33, "E5": 659.25,
}


def env(n, attack, decay, sustain, release):
    """
    A plain ADSR in seconds. The stages are squeezed proportionally when they
    do not fit the sound - a 30ms noise burst with a 50ms release is a perfectly
    reasonable thing to ask for, and it should shorten rather than throw.
    """
    if n <= 0:
        return np.zeros(0)

    a, d, r = int(attack * SR), int(decay * SR), int(release * SR)
    total = a + d + r
    if total > n:
        scale = n / total
        a, d = int(a * scale), int(d * scale)
        r = n - a - d

    s = max(0, n - a - d - r)
    r = max(0, n - a - d - s)

    out = np.concatenate([
        np.linspace(0, 1, a, endpoint=False),
        np.linspace(1, sustain, d, endpoint=False),
        np.full(s, sustain),
        np.linspace(sustain, 0, r),
    ])

    if len(out) < n:
        out = np.concatenate([out, np.zeros(n - len(out))])
    return out[:n]


def tone(freq, seconds, wave_kind="tri", detune=0.0, amp=0.5,
         adsr=(0.01, 0.06, 0.7, 0.12)):
    n = int(seconds * SR)
    t = np.arange(n) / SR
    out = np.zeros(n)

    for cents in ((0.0,) if detune == 0 else (-detune, detune)):
        f = freq * (2 ** (cents / 1200.0))
        phase = 2 * math.pi * f * t
        if wave_kind == "sine":
            w = np.sin(phase)
        elif wave_kind == "square":
            w = np.sign(np.sin(phase)) * 0.6
        else:  # triangle: softer than square, still reads as chip
            w = 2 / math.pi * np.arcsin(np.sin(phase))
        out += w

    out /= max(1, (1 if detune == 0 else 2))
    return out * env(n, *adsr) * amp


def noise(seconds, amp=0.4, adsr=(0.001, 0.03, 0.0, 0.05)):
    n = int(seconds * SR)
    rng = np.random.default_rng(7)
    return rng.uniform(-1, 1, n) * env(n, *adsr) * amp


def place(track, start_s, signal):
    i = int(start_s * SR)
    end = min(len(track), i + len(signal))
    if end > i:
        track[i:end] += signal[:end - i]


def write(name, samples, fade_loop=False, peak=0.85):
    """
    `peak` is the point of this function. Normalising everything to the same
    level makes a footstep as loud as the victory fanfare, which is wrong in a
    quiet game where the footstep happens a thousand times and the fanfare
    three. The mix is set here rather than by fiddling with AudioSource volumes
    later, so the files themselves are already balanced.
    """
    data = np.asarray(samples, dtype=np.float64)

    if fade_loop:
        # Tiny crossfade at the seams so a looping track does not click.
        f = int(0.02 * SR)
        data[:f] *= np.linspace(0, 1, f)
        data[-f:] *= np.linspace(1, 0, f)

    loudest = np.max(np.abs(data)) or 1.0
    data = np.clip(data / loudest * peak, -1, 1)
    pcm = (data * 32767).astype(np.int16)

    path = f"{OUT}/{name}.wav"
    with wave.open(path, "w") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    print(f"wrote {path}  {len(pcm) / SR:.1f}s")


# ---------------------------------------------------------------- music

def music_title(bars=8, bpm=72):
    """Slow, warm, a little unresolved. The sound of a question being asked."""
    beat = 60.0 / bpm
    length = bars * 4 * beat
    track = np.zeros(int(length * SR))

    progression = [("A2", ["A3", "C4", "E4"]), ("F4", ["C4", "F4", "A4"]),
                   ("C3", ["C4", "E4", "G4"]), ("G3", ["D4", "G4", "D5"])]

    for bar in range(bars):
        root, chord = progression[bar % len(progression)]
        t0 = bar * 4 * beat

        place(track, t0, tone(NOTE[root], beat * 3.4, "tri", amp=0.34,
                              adsr=(0.02, 0.4, 0.55, 0.9)))
        for i, note in enumerate(chord):
            place(track, t0 + i * 0.09,
                  tone(NOTE[note], beat * 3.2, "sine", detune=7, amp=0.17,
                       adsr=(0.25, 0.5, 0.6, 1.1)))

    # A melody that enters late, so the loop does not feel front-loaded.
    melody = [("E5", 2.0, 1.0), ("D5", 3.0, 0.5), ("C5", 3.5, 1.5),
              ("A4", 6.0, 1.0), ("C5", 7.0, 2.0),
              ("E5", 10.0, 1.0), ("G4", 11.0, 1.0), ("A4", 12.0, 2.5)]
    for note, start, dur in melody:
        place(track, start * beat,
              tone(NOTE[note], dur * beat, "tri", detune=4, amp=0.2,
                   adsr=(0.04, 0.25, 0.55, 0.5)))
    return track


def music_case(bars=8, bpm=96):
    """Light and walking: something to potter around a room to."""
    beat = 60.0 / bpm
    length = bars * 4 * beat
    track = np.zeros(int(length * SR))

    bass = ["A2", "A2", "C3", "C3", "D3", "D3", "E3", "C3"]
    for bar in range(bars):
        t0 = bar * 4 * beat
        root = NOTE[bass[bar % len(bass)]]
        for step in range(4):
            place(track, t0 + step * beat,
                  tone(root, beat * 0.5, "tri", amp=0.3,
                       adsr=(0.005, 0.08, 0.3, 0.14)))

        # An offbeat arpeggio, quiet enough to ignore while reading a clue.
        arp = ["A3", "C4", "E4", "C4", "D4", "G4", "E4", "G4"]
        for step in range(8):
            place(track, t0 + step * beat * 0.5 + beat * 0.25,
                  tone(NOTE[arp[(bar * 3 + step) % len(arp)]], beat * 0.3,
                       "sine", detune=5, amp=0.11,
                       adsr=(0.01, 0.06, 0.3, 0.1)))
    return track


# ---------------------------------------------------------------- effects

def sfx_clue():
    """Found something. Two notes up, bright but short."""
    out = np.zeros(int(0.42 * SR))
    place(out, 0.00, tone(NOTE["E4"], 0.14, "tri", amp=0.5, adsr=(0.005, 0.05, 0.5, 0.08)))
    place(out, 0.10, tone(NOTE["A4"], 0.28, "tri", detune=6, amp=0.5,
                          adsr=(0.005, 0.08, 0.5, 0.18)))
    return out


def sfx_talk():
    """A soft blip under a line of dialogue. Deliberately plain."""
    return tone(NOTE["D4"], 0.1, "sine", amp=0.32, adsr=(0.005, 0.04, 0.3, 0.05))


def sfx_wrong():
    """Not a buzzer. Two notes down - a shake of the head, not a punishment."""
    out = np.zeros(int(0.5 * SR))
    place(out, 0.00, tone(NOTE["D4"], 0.18, "tri", amp=0.42, adsr=(0.01, 0.07, 0.4, 0.1)))
    place(out, 0.13, tone(NOTE["A3"], 0.34, "tri", detune=8, amp=0.42,
                          adsr=(0.01, 0.1, 0.4, 0.22)))
    return out


def sfx_solved():
    """A small fanfare. Four notes, rising, over a held root."""
    out = np.zeros(int(1.3 * SR))
    for i, note in enumerate(["A3", "C4", "E4", "A4"]):
        place(out, i * 0.1, tone(NOTE[note], 0.7, "tri", detune=6, amp=0.4,
                                 adsr=(0.01, 0.15, 0.5, 0.45)))
    place(out, 0.42, tone(NOTE["C5"], 0.85, "sine", detune=4, amp=0.32,
                          adsr=(0.02, 0.2, 0.5, 0.6)))
    return out


def sfx_click():
    """A UI tick: a hint of noise plus a short pitched blip."""
    out = np.zeros(int(0.09 * SR))
    place(out, 0.0, noise(0.03, amp=0.16))
    place(out, 0.0, tone(NOTE["G4"], 0.07, "sine", amp=0.3,
                         adsr=(0.002, 0.02, 0.2, 0.04)))
    return out


def sfx_swap():
    """Two tiles trading places: a quick down-up."""
    out = np.zeros(int(0.2 * SR))
    place(out, 0.00, tone(NOTE["C4"], 0.08, "sine", amp=0.3, adsr=(0.003, 0.02, 0.3, 0.04)))
    place(out, 0.06, tone(NOTE["G4"], 0.11, "sine", amp=0.3, adsr=(0.003, 0.03, 0.3, 0.06)))
    return out


def sfx_step():
    """A footstep: filtered noise, quiet enough to hear a hundred times."""
    return noise(0.07, amp=0.1, adsr=(0.002, 0.02, 0.0, 0.045))


# Levels, loudest to quietest: the fanfare you hear three times can be the
# loudest thing in the game; the footstep you hear constantly must sit under
# everything else.
write("music_title",  music_title(), fade_loop=True, peak=0.72)
write("music_case",   music_case(),  fade_loop=True, peak=0.62)
write("sfx_solved",   sfx_solved(),  peak=0.85)
write("sfx_clue",     sfx_clue(),    peak=0.70)
write("sfx_wrong",    sfx_wrong(),   peak=0.62)
write("sfx_talk",     sfx_talk(),    peak=0.42)
write("sfx_swap",     sfx_swap(),    peak=0.40)
write("sfx_click",    sfx_click(),   peak=0.34)
write("sfx_step",     sfx_step(),    peak=0.20)

# ---------------------------------------------------------------- voices

def voice_blip(freq, kind="tri", seconds=0.06, bite=0.0):
    """
    One character's speaking blip, played once every few letters as a line
    types out. Not speech - the brain fills that in - so the only job here is
    to be instantly identifiable and completely inoffensive at a thousand
    repetitions. Hence: very short, no sustain, and a soft attack. `bite` adds
    a touch of the octave above to make a voice sound sharper without making
    it louder.
    """
    out = tone(freq, seconds, kind, amp=0.5, adsr=(0.004, 0.02, 0.25, 0.03))
    if bite > 0:
        out = out + tone(freq * 2, seconds, "sine", amp=0.5 * bite,
                         adsr=(0.004, 0.02, 0.2, 0.03))
    return out


# Each voice is a timbre plus a register, so the cast is distinguishable with
# your eyes shut: Gola bright and quick, the Captain low and clipped, the twins
# a near-matched pair a little apart, the narrator plain and out of the way.
write("voice_gola",      voice_blip(523, "tri", 0.055, bite=0.35), peak=0.30)
write("voice_captain",   voice_blip(185, "square", 0.075),          peak=0.28)
write("voice_clue",      voice_blip(392, "tri", 0.060, bite=0.15), peak=0.26)
write("voice_clue_ette", voice_blip(466, "tri", 0.060, bite=0.20), peak=0.26)
write("voice_narrator",  voice_blip(330, "sine", 0.060),            peak=0.22)
# Madame Misdirection: low and smooth where the Captain is low and clipped, with
# a little shimmer on top. She should sound like she is enjoying herself.
write("voice_misdirection", voice_blip(294, "sine", 0.070, bite=0.45), peak=0.27)
# Dial: a tick rather than a tone. He is a gauge, so his voice is the shortest
# and driest in the cast - a square wave cut off almost immediately, with no
# bite and no shimmer. Pitched between the Captain's growl and the narrator's
# middle so he is distinguishable from both with your eyes shut. In the game he
# is also played at 0.92 pitch, which drops him a little further still.
write("voice_dial", voice_blip(247, "square", 0.042), peak=0.24)

# Aha: bright and quick, the highest voice in the cast. A triangle wave rather
# than the Captain's square or Dial's tick - softer edged, so he sounds eager
# rather than hard. Short, because he interrupts.
write("voice_aha", voice_blip(392, "triangle", 0.048), peak=0.22)


# ---------------------------------------------------------------- the house
def sfx_door():
    """A latch, a little air, and the latch again."""
    t = np.zeros(int(0.62*SR)); q = np.random.default_rng(5)
    def click(at, f, amp): n = int(0.05*SR); k = np.arange(n)/SR; i = int(at*SR); t[i:i+n] += amp*np.sin(2*math.pi*f*k)*np.exp(-k*90)+amp*.5*q.normal(size=n)*np.exp(-k*160)
    click(0.0, 210, .6); click(0.045, 160, .5)
    n = int(0.42*SR); air = np.convolve(q.normal(size=n), np.ones(60)/60, "same"); t[int(.08*SR):int(.08*SR)+n] += air*1.5*np.sin(np.linspace(0, math.pi, n))**2
    k = np.arange(n)/SR; f = 190+60*np.sin(np.linspace(0, 2.4, n)); t[int(.08*SR):int(.08*SR)+n] += .045*np.sign(np.sin(2*math.pi*np.cumsum(f)/SR))*np.sin(np.linspace(0, math.pi, n))*(np.sin(2*math.pi*17*k) > .2)
    click(0.52, 130, .7); return t


def sfx_shelf():
    """A bookcase on small wheels, going sideways for the first time since October."""
    n = int(2.5*SR); q = np.random.default_rng(6); k = np.arange(n)/SR; e = np.minimum(1, k/.25)*np.minimum(1, (2.5-k)/.35)
    low = np.convolve(q.normal(size=n), np.ones(220)/220, "same"); low /= np.abs(low).max(); rumble = low*.8*e+.16*np.sin(2*math.pi*52*k+2*np.sin(2*math.pi*3*k))*e
    t = rumble
    for at in np.cumsum(q.uniform(.09, .19, 15)):                              # the floorboards, going by underneath
        if at > 2.2: break
        m = int(.06*SR); j = np.arange(m)/SR; i = int(at*SR); t[i:i+m] += .35*np.sin(2*math.pi*q.uniform(85, 120)*j)*np.exp(-j*60)
    m = int(.25*SR); j = np.arange(m)/SR; i = int(2.2*SR); t[i:i+m] += .8*np.sin(2*math.pi*70*j)*np.exp(-j*22); return t


write("sfx_door",  sfx_door(),  peak=0.42)
write("sfx_shelf", sfx_shelf(), peak=0.62)


# ---------------------------------------------------------------- the woods, on New Year's Eve
def sfx_owl():
    """Two notes, the second one longer, from somebody who has seen all this before."""
    t = np.zeros(int(1.5*SR))
    def hoot(at, long, f0):
        n = int(long*SR); k = np.arange(n)/SR; f = f0*(1+.045*np.sin(np.linspace(0, math.pi, n))); e = np.sin(np.linspace(0, math.pi, n))**.7*(1+.10*np.sin(2*math.pi*23*k)); p = 2*math.pi*np.cumsum(f)/SR
        i = int(at*SR); t[i:i+n] += (np.sin(p)+.16*np.sin(2*p)+.05*np.sin(3*p))*e
    hoot(.02, .22, 372); hoot(.36, .14, 366); hoot(.62, .62, 352); q = np.random.default_rng(8); d = int(.11*SR); echo = np.zeros(len(t)); echo[d:] = np.convolve(t, np.ones(9)/9, "same")[:-d]*.28; return t+echo

def sfx_hour(f=392.0):
    """A stone agreeing with you. Struck glass, a long way down."""
    n = int(2.4*SR); k = np.arange(n)/SR; return sum(a*np.sin(2*math.pi*f*m*k)*np.exp(-k*d) for m, a, d in ((1, 1, 1.9), (2.01, .45, 2.8), (3.02, .22, 4.4), (.5, .5, 1.5), (4.24, .10, 7)))*np.minimum(1, k/.006)

def sfx_stone():
    """Something very heavy, changing its mind."""
    n = int(2.2*SR); q = np.random.default_rng(9); k = np.arange(n)/SR; e = np.minimum(1, k/.12)*np.minimum(1, (2.2-k)/.5); low = np.convolve(q.normal(size=n), np.ones(160)/160, "same"); low /= np.abs(low).max(); grit = np.convolve(q.normal(size=n), np.ones(9)/9, "same")*(.5+.5*np.sign(np.sin(2*math.pi*13*k+3*np.sin(2*math.pi*1.7*k))))
    t = low*.9*e+grit*.10*e; m = int(.4*SR); j = np.arange(m)/SR; i = int(1.78*SR); t[i:i+m] += (.9*np.sin(2*math.pi*58*j)+.4*np.sin(2*math.pi*91*j))*np.exp(-j*13); return t

def sfx_ratchet():
    """One turn of a key as long as your hand."""
    t = np.zeros(int(1.15*SR)); q = np.random.default_rng(10)
    for i, at in enumerate(np.cumsum(np.linspace(.105, .062, 12))):
        n = int(.07*SR); k = np.arange(n)/SR; s = int(at*SR); t[s:s+n] += (.55*np.sin(2*math.pi*(1250+40*i)*k)*np.exp(-k*120)+.5*np.sin(2*math.pi*310*k)*np.exp(-k*70)+.35*q.normal(size=n)*np.exp(-k*210))*(.65+.03*i)
    return t

def sfx_tick(f=1750.0):
    n = int(.09*SR); k = np.arange(n)/SR; q = np.random.default_rng(11); return .6*np.sin(2*math.pi*f*k)*np.exp(-k*170)+.5*np.sin(2*math.pi*f*.27*k)*np.exp(-k*80)+.2*q.normal(size=n)*np.exp(-k*320)

def sfx_bell():
    """A big one, heard from underneath."""
    n = int(5.0*SR); k = np.arange(n)/SR; f = 130.8; parts = ((.5, .55, .55), (1, 1, .75), (1.19, .55, 1.1), (1.5, .42, 1.3), (2.0, .62, 1.5), (2.52, .24, 2.3), (3.01, .20, 3.0), (4.1, .13, 4.2), (5.4, .07, 6.5))
    t = sum(a*np.sin(2*math.pi*f*m*k+.7*i)*(1+.06*np.sin(2*math.pi*(1.1+.3*i)*k))*np.exp(-k*d) for i, (m, a, d) in enumerate(parts))*np.minimum(1, k/.004); q = np.random.default_rng(12); m = int(.05*SR); t[:m] += .8*q.normal(size=m)*np.exp(-np.arange(m)/SR*110); return t*np.minimum(1, (5.0-k)/.8)

def sfx_firework(seed=13, crackle=True):
    """From indoors, and some way off."""
    n = int(2.3*SR); q = np.random.default_rng(seed); k = np.arange(n)/SR; t = np.zeros(n); b = int(.02*SR); j = k[:n-b]; boom = np.convolve(q.normal(size=n-b), np.ones(70)/70, "same"); boom /= np.abs(boom).max(); t[b:] += boom*np.exp(-j*5.5)+.7*np.sin(2*math.pi*(62*j-16*j*j))*np.exp(-j*7)
    if crackle:
        for at in q.uniform(.25, 1.7, 46): m = int(.018*SR); i = int(at*SR); g = np.arange(m)/SR; t[i:i+m] += .16*q.normal(size=m)*np.exp(-g*260)*(1-at/2)
    return np.convolve(t, np.ones(4)/4, "same")

write("sfx_owl",       sfx_owl(),       peak=0.30)
write("sfx_hour",      sfx_hour(),      peak=0.40)
write("sfx_stone",     sfx_stone(),     peak=0.60)
write("sfx_ratchet",   sfx_ratchet(),   peak=0.40)
write("sfx_tick",      sfx_tick(),      peak=0.11)
write("sfx_bell",      sfx_bell(),      peak=0.62)
write("sfx_firework_1", sfx_firework(13, True),  peak=0.46)
write("sfx_firework_2", sfx_firework(17, False), peak=0.42)

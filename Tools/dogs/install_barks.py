#!/usr/bin/env python3
"""
Cuts Ollie's and Rufus's barks out of three field recordings, all Creative
Commons 0 on Freesound, so nothing has to be credited - but here is who they
came from all the same:

    Ollie    "Chihuahua Barks", Mewsel, freesound.org/s/208030 - a chihuahua
    Rufus    "Dog barking and growling.wav", GH0STY_XD, freesound.org/s/594343
             - a male Jack Russell
    panting  "R24-17-Fast Dog Panting.wav", craigsmith, freesound.org/s/479640

The files used are Freesound's own public previews. Ollie's barks centre near
1,350 Hz and Rufus's near 800, so nobody could mistake one for the other.

    python3 Tools/dogs/install_barks.py <folder with the three previews>
"""
import subprocess, sys
from pathlib import Path
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfiltfilt, stft, istft
SR = 44100; OUT = Path(__file__).resolve().parents[2]/"Assets/_Project/Audio"; SRC = Path(sys.argv[1])
def load(name): return np.frombuffer(subprocess.run(["ffmpeg", "-v", "error", "-i", str(SRC/name), "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True).stdout, np.float32).astype(float)
def band(x, lo, hi): return sosfiltfilt(butter(4, [lo, hi], "bandpass", fs=SR, output="sos"), x)
def loud(x):
    """RMS of the loudest tenth of a second, in dB. What the ear takes a bark's level from."""
    w = min(len(x), SR//10); return 10*np.log10(np.convolve(x**2, np.ones(w)/w, "valid").max()+1e-12)
def save(name, x, level, fade_in=.004, fade_out=.05):
    x = x-x.mean(); a, b = int(fade_in*SR), int(fade_out*SR); x[:a] *= np.linspace(0, 1, a); x[-b:] *= np.linspace(1, 0, b)**1.5
    x *= 10**((level-loud(x))/20); pk = abs(x).max()
    if pk > .7: x = np.tanh(x/pk*1.1)/np.tanh(1.1)*.7                                    # round the very top off, never clip it
    wavfile.write(OUT/f"{name}.wav", SR, (np.pad(x, (0, 400))*32767).astype(np.int16)); print(f"{name:16s} {len(x)/SR:.2f}s  level {loud(x):.1f}  peak {20*np.log10(abs(x).max()):.1f}")
def denoise(x, quiet, by=1.6):
    f, t, Z = stft(x, SR, nperseg=1024); _, _, N = stft(quiet, SR, nperseg=1024); n = np.median(abs(N), 1, keepdims=True); g = np.clip(1-by*n/(abs(Z)+1e-9), .04, 1); return istft(Z*g, SR, nperseg=1024)[1][:len(x)]

o = band(load("208030_2027013-hq.mp3"), 250, 12000)
for k, (a, b) in enumerate(((.265, .53), (.585, .90), (3.355, 3.68), (11.15, 11.55))): save(f"dog_ollie_{k+1}", o[int(a*SR):int(b*SR)].copy(), -17)
r = band(load("594343_12596088-hq.ogg"), 140, 11000); hush = r[int(3.6*SR):int(4.1*SR)]
for k, (a, b) in enumerate(((.955, 1.20), (1.435, 1.70), (7.15, 7.38))): save(f"dog_rufus_{k+1}", denoise(r[int(a*SR):int(b*SR)].copy(), hush), -15.5 if k < 2 else -19)
p = band(load("pant.mp3"), 350, 6000); s = p[int(9.0*SR):int(12.6*SR)].copy(); save("dog_pant", denoise(s, np.sort(abs(s))[:1] if 0 else p[int(3.0*SR):int(3.6*SR)], 1.1), -24, .25, .5)

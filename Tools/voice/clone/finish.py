"""Puts the made lines through the same chain the recorded ones went through, so they sit in the same room.

    python3 finish.py <made wavs> <out folder of .ogg>
"""
import subprocess, sys
from pathlib import Path
src, out = Path(sys.argv[1]), Path(sys.argv[2])
for w in sorted(src.glob('*.wav')):
    t = Path('/tmp')/(w.stem+'.t.wav')
    # As in cut.py: levelled to a wav first, or the ogg says it is longer than it is.
    subprocess.run(['ffmpeg', '-nostdin', '-v', 'error', '-y', '-i', w, '-af', 'highpass=f=70,loudnorm=I=-18:TP=-2:LRA=11,adelay=40:all=1,apad=pad_dur=0.12', '-ar', '44100', '-ac', '1', t], check=True)
    subprocess.run(['ffmpeg', '-nostdin', '-v', 'error', '-y', '-i', t, '-c:a', 'libvorbis', '-q:a', '3', out/(w.stem+'.ogg')], check=True); t.unlink()
print(len(list(src.glob('*.wav'))), 'finished')

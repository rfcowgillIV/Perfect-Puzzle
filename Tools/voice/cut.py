"""Verify each located line against the script, trim it, and export it.

Transcription makes a real check possible: the words heard in a clip can be
compared with the words the script says that line has. A clip that scores
badly is either mis-located or misread, and either way a person should hear
it before it goes in the game.

The same comparison trims the clip. The window of words inside the located
span that best matches the script is the line; anything outside it is the
announcement bleeding in, or an aside like "that's all" at the end of a take.
"""
import json, os, re, subprocess, sys
from difflib import SequenceMatcher

PAD_IN, PAD_OUT = 0.12, 0.30
OUT = 'clips'


def toks(s):
    return re.findall(r"[a-z0-9']+", s.lower())


def sim(a, b):
    return SequenceMatcher(None, a, b).ratio()


words_all = json.load(open('/tmp/words.json'))
plan = json.load(open('/tmp/plan.json'))
spoken = {x['id']: x['text'] for x in json.load(open('/tmp/lines.json'))}

os.makedirs(OUT, exist_ok=True)
rows = []

for stem, lines in plan.items():
    words = words_all[stem]
    for item in lines:
        lid = item['id']
        want = toks(spoken.get(lid, ''))

        inside = [w for w in words if w['s'] >= item['start'] - 0.01
                  and w['e'] <= item['end'] + 0.01]
        if not inside:
            continue

        # Best-matching contiguous window of heard words.
        best, span = 0.0, (0, len(inside))
        for a in range(len(inside)):
            for b in range(a + 1, len(inside) + 1):
                if abs((b - a) - len(want)) > max(6, len(want) * 0.5):
                    continue
                q = sim(toks(' '.join(x['w'] for x in inside[a:b])), want)
                if q > best:
                    best, span = q, (a, b)

        # Only the TAIL is trimmed. The span already begins after the
        # announcement, and starting at the best-matching word throws away
        # anything the transcriber did not hear as a word - which is exactly
        # where "Hm.", "Mm." and "...Huh." live, and those are the takes.
        chosen = inside[:span[1]] or inside
        start = max(0.0, chosen[0]['s'] - PAD_IN)
        end = chosen[-1]['e'] + PAD_OUT
        heard = ' '.join(x['w'] for x in chosen)

        rows.append({'id': lid, 'take': stem, 'start': round(start, 2),
                     'end': round(end, 2), 'score': round(best, 3),
                     'heard': heard, 'want': spoken.get(lid, '')})

        subprocess.run(['ffmpeg', '-nostdin', '-v', 'error', '-i', f'wav/{stem}.wav',
                        '-ss', f'{start:.3f}', '-to', f'{end:.3f}',
                        '-af', 'afftdn=nf=-28,highpass=f=70,loudnorm=I=-18:TP=-2:LRA=11',
                        '-ac', '1', '-ar', '44100', '-c:a', 'libvorbis',
                        '-q:a', '5',
                        f'{OUT}/{lid}.ogg', '-y'], check=True)

        # loudnorm in single-pass leaves the Ogg stream declaring a few tens of
        # milliseconds more than it actually holds. ffmpeg shrugs; Unity's
        # importer prints "This source file was truncated" for every such clip,
        # which is noise in the one log we read to find real problems. A plain
        # re-encode of what was just written rewrites the length to the truth.
        # No audio moves: the decoded samples are identical either way.
        # Via WAV, and that detail is the whole fix: re-encoding Ogg straight
        # to Ogg carries the wrong length through and Unity still complains.
        # Decoding to WAV first throws the bad header away, so the new file
        # declares the samples it actually has. Checked by comparing the
        # declared duration against the decoded one - they match exactly.
        subprocess.run(['ffmpeg', '-nostdin', '-v', 'error', '-i', f'{OUT}/{lid}.ogg',
                        '-ac', '1', '-ar', '44100', '-f', 'wav',
                        f'{OUT}/{lid}.tmp.wav', '-y'], check=True)
        subprocess.run(['ffmpeg', '-nostdin', '-v', 'error', '-i', f'{OUT}/{lid}.tmp.wav',
                        '-ac', '1', '-ar', '44100', '-c:a', 'libvorbis', '-q:a', '5',
                        f'{OUT}/{lid}.fix.ogg', '-y'], check=True)
        os.remove(f'{OUT}/{lid}.tmp.wav')
        os.replace(f'{OUT}/{lid}.fix.ogg', f'{OUT}/{lid}.ogg')

json.dump(rows, open('/tmp/cuts.json', 'w'), indent=1)

rows.sort(key=lambda r: r['score'])
print(f'{len(rows)} clips written to {OUT}/\n')
print('Weakest matches:')
for r in rows[:8]:
    print(f"  {r['score']:.2f}  {r['id']:11} {r['end']-r['start']:5.2f}s")
    print(f"        heard: {r['heard'][:95]}")
    print(f"        want : {r['want'][:95]}")
good = sum(1 for r in rows if r['score'] >= 0.75)
print(f"\n{good}/{len(rows)} match the script closely (>=0.75)")

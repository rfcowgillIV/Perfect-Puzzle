"""Says the lines nobody recorded, each in the voice of the person who recorded the rest of that character.

Every voice in this game is Freddie's. He read about half of the lines and asked
for the others to be made from those, so each one is copied from his own takes of
the same character. It runs on this machine and nothing is sent anywhere.
Chatterbox (MIT) does the talking; it also marks what it makes, inaudibly, as made.

    python3 speak.py <lines.tsv> <references> <out> [ids...]

A take is only kept if somebody listening could write down what it said: another
model does exactly that, and the words are compared. The voice is measured
against the reference as well. Up to five goes, and the best is kept.
"""
import json, random, re, sys, time
from pathlib import Path
import librosa, numpy as np, soundfile as sf, torch
from chatterbox.tts import ChatterboxTTS
from faster_whisper import WhisperModel

# How far it may go, and how closely it keeps to the pace of the reference. Aha was .5 to begin with and came out
# sensible, which he is not: Freddie asked for more of an eccentric scientist, so he swoops now.
HOW = {'gola': .75, 'captain': .6, 'clue': .5, 'cluette': .55, 'madame': .65, 'dial': .4, 'aha': 1.0, 'freddie': .55, 'brandon': .45}; SOFT = {f'freddie_w_{k}' for k in 'mewellthats itwaschristmas youdjustfinished andithought soicame anditworked newyearbreakfast soiput itsreallystiff happynewyear haveigot'.split()}      # he is owning up to something
PACE = {'aha': .35, 'freddie': .45}
lines, refs, out = Path(sys.argv[1]), Path(sys.argv[2]), Path(sys.argv[3]); only = set(sys.argv[4:]); out.mkdir(exist_ok=True)
torch.set_num_threads(2); voice = ChatterboxTTS.from_pretrained(device='cpu'); ears = WhisperModel('small.en', device='cpu', compute_type='int8', cpu_threads=2)
inner, room = voice.t3.inference, [1000]      # it sometimes forgets to stop: twenty-five a second, and half as long again as the line can need
voice.t3.inference = lambda *a, **k: inner(*a, **{**k, 'max_new_tokens': room[0]})
words = lambda s: re.sub(r"[^a-z0-9' ]", ' ', s.lower().replace('-', ' ')).split()

def wrong(a, b):
    """Words changed, dropped or added, as a share of what should have been said."""
    d = list(range(len(b)+1))
    for i, x in enumerate(a, 1):
        p, d[0] = d[0], i
        for j, y in enumerate(b, 1): p, d[j] = d[j], min(d[j]+1, d[j-1]+1, p+(x != y))
    return d[-1]/max(1, len(a))

def who(w, sr): e = voice.ve.embeds_from_wavs([librosa.resample(w, orig_sr=sr, target_sr=16000) if sr != 16000 else w], sample_rate=16000).mean(0); return e/np.linalg.norm(e)

done = json.loads((out/'takes.json').read_text()) if (out/'takes.json').exists() else {}; like = {}
for row in lines.read_text().splitlines():
    i, person, shown, say = row.split('\t')
    if (only and i not in only) or (not only and i in done): continue
    ref = refs/f'{person}.wav'
    if not ref.exists(): print(i, 'has no reference yet'); continue
    if person not in like: like[person] = who(*librosa.load(ref, sr=16000))
    best = None; t0 = time.time(); room[0] = int(40+len(say)/8.5*25*1.5)
    for go in range(5):
        torch.manual_seed(100*go+11); random.seed(go); np.random.seed(go)
        w = voice.generate(say, audio_prompt_path=str(ref), exaggeration=(.38 if i in SOFT else HOW[person])+(-.1 if go == 2 else .05 if go == 3 else 0), cfg_weight=PACE.get(person, .5) if go != 4 else .35, temperature=(.85 if person == 'aha' else .8) if go < 3 else .7).squeeze(0).numpy()
        w, _ = librosa.effects.trim(w, top_db=42, frame_length=1024, hop_length=256); heard = ' '.join(s.text for s in ears.transcribe(librosa.resample(w, orig_sr=voice.sr, target_sr=16000), beam_size=3)[0]).strip()
        e = wrong(words(say), words(heard)); near = float(who(w, voice.sr) @ like[person]); pace = len(say)/(len(w)/voice.sr); short = len(words(say)) <= 3
        score = (0 if short else e*2)+max(0, .87-near)*2.5+max(0, 7-pace)*.08*(not short)+max(0, pace-21)*.05
        print('   ', i, go, round(score, 2), round(len(w)/voice.sr, 1), 's', heard[:90], flush=True)
        if best is None or score < best[0]: best = (score, w, dict(heard=heard, wrong=round(e, 2), near=round(near, 2), pace=round(pace, 1), seconds=round(len(w)/voice.sr, 1), go=go))
        if score < .2: break
    sf.write(out/f'{i}.wav', best[1], voice.sr); done[i] = best[2]; (out/'takes.json').write_text(json.dumps(done, indent=1)); print(i, best[2], round(time.time()-t0), 's', flush=True)

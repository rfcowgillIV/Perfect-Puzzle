"""Transcribe each take, with a time for every word."""
import json, sys, wave
import numpy as np
from faster_whisper import WhisperModel


def load(path):
    """Read 16 kHz mono as float32. Passing a path makes faster-whisper use
    PyAV, whose version here rejects the argument it is given."""
    with wave.open(path) as w:
        raw = w.readframes(w.getnframes())
    return np.frombuffer(raw, dtype=np.int16).astype(np.float32) / 32768.0

STEMS = ['Gola_01', 'Captain_01', 'Clue_01', 'Cluette_01', 'Madam_01',
         'Dial_01', 'Aha_01', 'Aha_v1', 'aha_09', 'Brandon_01']

model = WhisperModel('base.en', device='cpu', compute_type='int8', cpu_threads=2)
out = {}
for stem in STEMS:
    segs, _ = model.transcribe(load(f'wav16/{stem}.wav'), word_timestamps=True,
                               vad_filter=True, beam_size=1)
    words = []
    for s in segs:
        for w in (s.words or []):
            words.append({'w': w.word.strip(), 's': round(w.start, 2), 'e': round(w.end, 2)})
    out[stem] = words
    print(f'{stem:12} {len(words):4} words', flush=True)

json.dump(out, open('/tmp/words.json', 'w'))

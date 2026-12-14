"""Find the spoken segments in a long take.

I cannot hear these files, so the split has to be checked by measurement.
The take is expected to run: spoken id, pause, the line, longer pause, next.
That gives alternating short/long segments, and if the mapping is right the
long ones track the length of the line text they are assigned to.
"""
import sys, wave, numpy as np

FRAME = 0.02   # seconds per analysis frame


def envelope(path):
    with wave.open(path) as w:
        sr = w.getframerate()
        a = np.frombuffer(w.readframes(w.getnframes()), dtype=np.int16).astype(np.float32)
    n = int(sr * FRAME)
    a = a[:len(a) // n * n].reshape(-1, n)
    return np.sqrt((a ** 2).mean(axis=1)), sr


def segments(rms, gap_frames, floor):
    loud = rms > floor
    out, run, quiet = [], None, 0
    for i, v in enumerate(loud):
        if v:
            if run is None:
                run = i
            quiet = 0
        elif run is not None:
            quiet += 1
            if quiet >= gap_frames:
                out.append((run * FRAME, (i - quiet) * FRAME))
                run = None
    if run is not None:
        out.append((run * FRAME, len(loud) * FRAME))
    return [(a, b) for a, b in out if b - a > 0.12]


def analyse(path, want):
    rms, sr = envelope(path)
    quiet = np.percentile(rms, 20)
    floor = max(quiet * 4, rms.max() * 0.02)

    # Find the pause length that yields the number of segments expected.
    best = None
    for gap in [round(g, 2) for g in np.arange(0.20, 1.60, 0.02)]:
        segs = segments(rms, int(gap / FRAME), floor)
        if best is None or abs(len(segs) - want) < abs(len(best[1]) - want):
            best = (gap, segs)
        if len(segs) == want:
            break
    return best[0], best[1]


if __name__ == '__main__':
    path, want = sys.argv[1], int(sys.argv[2])
    gap, segs = analyse(path, want)
    print(f'{path}  gap={gap}s  segments={len(segs)} (wanted {want})')
    for i, (a, b) in enumerate(segs):
        print(f'  {i:3} {a:7.2f} -> {b:7.2f}   {b - a:5.2f}s')

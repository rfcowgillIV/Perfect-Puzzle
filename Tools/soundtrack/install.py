#!/usr/bin/env python3
"""
Takes the soundtrack ChatGPT composed and puts it in the game.

It arrives four or five decibels louder than the case music the rest of the mix
was balanced around, so each cue is turned down, never squashed: the four that
share a scene with music_title sit at its level, the cases at music_case's.
Ogg rather than wav because it keeps its exact length, which a loop needs, at a
seventh of the size.

    python3 Tools/soundtrack/install.py <folder with the ten wavs>
"""
import re, subprocess, sys
from pathlib import Path
OUT = Path(__file__).resolve().parents[2]/"Assets/_Project/Audio/Music"
CUES = {"01-Title": ("music_01_title", -18), "02-Prologue": ("music_02_prologue", -18), "03-Case-1-The-Goal": ("music_03_the_goal", -20), "04-Case-2-The-Rules": ("music_04_the_rules", -20),
        "05-Case-3-The-Clues": ("music_05_the_clues", -20), "06-Case-4-Red-Herrings": ("music_06_red_herrings", -20), "07-Case-5-The-Curve": ("music_07_the_curve", -20),
        "08-Case-6-The-Aha": ("music_08_the_aha", -20), "09-Home-Ending": ("music_09_home", -18), "10-Epilogue": ("music_10_epilogue", -18)}
def loudness(p): return float(re.findall(r"I:\s+(-?[\d.]+) LUFS", subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", p, "-af", "ebur128", "-f", "null", "-"], capture_output=True, text=True).stderr)[-1])
def seconds(p): return float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", p], capture_output=True, text=True).stdout)
OUT.mkdir(parents=True, exist_ok=True)
for src, (name, level) in CUES.items():
    a = Path(sys.argv[1])/f"{src}.wav"; b = OUT/f"{name}.ogg"; gain = level-loudness(a)
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", a, "-map_metadata", "-1", "-af", f"volume={gain:.2f}dB", "-c:a", "libvorbis", "-q:a", "6", b], check=True)
    print(f"{name:24s} {gain:+.1f} dB -> {loudness(b):.1f} LUFS, {seconds(b):.3f}s (was {seconds(a):.3f}s), {b.stat().st_size//1024} KB")

# Recorded voice lines

Drop takes in here as `<line id>.wav`, where the id is the one in the recording
script: `gola_01.wav`, `n_c1_card.wav`, `brandon_09.wav`.

Then run **Perfect Puzzle > Build Voice Bank**. It reads
`Assets/_Project/Data/Voice/voice_lines.tsv`, pairs each id with the line it
belongs to, and writes `Assets/_Project/Resources/VoiceBank.asset`. Lines with
no recording keep the synthesised blip, so a part-recorded game is playable all
the way through.

A clip whose filename matches no id is reported as a warning rather than
ignored, because a typo here is otherwise completely silent.

If a line is reworded after it was recorded, `Tools/voice/verify.py` fails CI
and names the id.

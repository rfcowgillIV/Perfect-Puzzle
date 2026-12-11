# Voice line tooling

The recording script doc is the authority for line ids, because that is what
Freddie reads from. These tools turn it into the table the game looks lines up
in, and then keep that table honest.

## Regenerating the table

Only needed when the script gains or loses lines.

1. Export the recording script doc as Markdown to `/tmp/script.md`.
2. `python3 Tools/voice/parse_script.py /tmp/script.md > /tmp/lines.json`
   Pulls id, speaker and spoken text out of the script.
3. `python3 Tools/voice/pair.py /tmp/lines.json`
   Pairs each id with the line the game actually displays. The script's text is
   the *performable* version - narration stripped, split quotes merged - so it
   is often not a substring of what is on screen. Most pair by containment;
   the rest by similarity, with the score printed for review.
   Writes `/tmp/paired.json` and `/tmp/pool.json`.
4. Check anything scoring below about 0.70 by hand and add it to
   `overrides.tsv` as `id <tab> a distinctive substring of the right line`.
5. `python3 Tools/voice/emit_tsv.py /tmp/paired.json > Assets/_Project/Data/Voice/voice_lines.tsv`

Rows carry a status: `ok`, `similar <score>` (reviewed), or `MISSING` for a
scripted line the game does not have yet.

## Keeping it honest

`python3 Tools/voice/verify.py` fails when a line in the table no longer exists
in the game, which is what happens when dialogue is reworded after it was
recorded. It runs in CI before Unity starts.

## One normalisation

`textkey.py` holds it, and `VoiceBank.Normalise` in C# must match `norm()`
character for character. There were three copies of this function once and one
of them collapsed newlines, which broke every story beat and looked exactly
like reworded dialogue. One module, imported.

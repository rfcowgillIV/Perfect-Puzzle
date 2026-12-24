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

## Cutting a long take into clips

Freddie records one take per character, announcing each line's id before
reading it. That announcement is the cut point.

1. `python3 Tools/voice/transcribe.py` — Whisper, with a time for every word.
2. `python3 Tools/voice/align.py` — finds the announcements and the number in
   each, which is a checkable claim about which line follows. An id announced
   twice is a retake; the later one wins.
3. `python3 Tools/voice/cut.py` — compares each clip with the line the script
   says it should be, trims the tail, normalises and writes the `.ogg`.

Only the tail is trimmed. Starting a clip at the first word that matches the
script throws away anything the transcriber did not hear as a word, and "Hm.",
"Mm." and "...Huh." are exactly that - they are the takes.

`segment.py`, `split.py` and `models.py` are the earlier, pause-based attempt,
kept because they are a useful warning: a gap threshold chosen to produce the
right NUMBER of segments will happily split a line in half at a pause inside
it and still look correct. Only two of ten takes came out right that way, and
there was no way to tell which two without listening. Transcription made the
boundaries knowable instead of guessable.

## Lines nobody recorded

`clone/` makes them from his own takes of the same character, on this machine.

1. `python3 Tools/voice/clone/gather.py > Tools/voice/clone/lines.tsv` lists
   every unrecorded line with an id and only the words that are said aloud.
   `SAY` in there is for the ones that need spelling out to come out right.
2. `clone/speak.py lines.tsv <references> <out> [ids]` says them. Another model
   writes down what it hears, and a take that cannot be written down is redone.
3. `clone/finish.py <out> Assets/_Project/Audio/Voice` puts them in the same
   room as the recorded ones. `clone/table.py` adds the rows, marked `made`.

The references are not in the repository: they are ten to twenty seconds of him
per character. The detective is him announcing the line ids, which is the only
place in the takes where he is not doing a voice. Aha's has to be one where he
swoops. The first came from a calm take, and what came out was a sensible man.

# Recorded voice lines

One file per line, named for its id in the recording script: `gola_01.ogg`,
`brandon_09.ogg`. Ogg Vorbis, because the source takes are already lossy AAC
out of Voice Memos, so storing WAV here would be five times the size for no
extra quality.

These are cut from Freddie's long per-character takes by `Tools/voice/`, which
transcribes each take, finds the spoken announcements ("Gola O-one") and cuts
on them, then checks each clip against the line the script says it should be.
Re-cutting is reproducible; see `Tools/voice/README.md`.

To rebuild the lookup after adding or replacing clips, run **Perfect Puzzle >
Build Voice Bank**. CI does this on every push as well, so a pushed clip is in
the next web build without anyone opening Unity.

Lines with no clip keep the synthesised blip, so a part-recorded game is
playable the whole way through.

## The ones he did not read

Files with `_x`, `_g` or `think_` in the name were made from his recordings of
the same character by `Tools/voice/clone/`, because he asked for the rest of
the cast to talk. The table marks every one of them `made`.

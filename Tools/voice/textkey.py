"""The one normalisation, in one place.

Recorded clips are looked up by the words on screen, so the key has to be
produced identically by the tool that writes the table, the tool that checks
it, and VoiceBank.Normalise in C#. There were three copies of this function
and one of them collapsed newlines to spaces; every story beat then failed to
match and looked like reworded dialogue. Hence one module, imported.

Two functions, and the difference matters:

  norm  - the key. Squeezes spaces and tabs, leaves newlines alone, because
          a story beat is several paragraphs and the breaks are part of it.
  flat  - for comparing only. Also flattens newlines, so a line written as
          one sentence in the script still matches the same line split over
          two paragraphs in the game. Never stored.
"""
import re
import unicodedata

_SWAPS = {
    '—': '-',   # em dash
    '–': '-',   # en dash
    '‘': "'",
    '’': "'",
    '“': '"',
    '”': '"',
}


def norm(s):
    """The lookup key. Must match VoiceBank.Normalise in C# exactly."""
    s = unicodedata.normalize('NFKC', s or '')
    for bad, good in _SWAPS.items():
        s = s.replace(bad, good)
    return re.sub(r'[ \t]+', ' ', s).strip()


def flat(s):
    """Comparison form: as norm, but newlines become spaces too."""
    return re.sub(r'\s+', ' ', norm(s)).strip()

"""Adds the made lines to the voice table, once each one has a clip.

    python3 Tools/voice/clone/table.py

They go in a block of their own at the end, marked "made", so that it is always
possible to say which lines he read and which were made from the ones he read.
Run it again after making more; it replaces its own block and nothing else.
"""
from pathlib import Path
TABLE, CLIPS, LINES = Path('Assets/_Project/Data/Voice/voice_lines.tsv'), Path('Assets/_Project/Audio/Voice'), Path('Tools/voice/clone/lines.tsv')
HEAD = '# Made by Tools/voice/clone from his own recordings of the same character, because he asked for the rest.'
# Heard as part of a longer beat, in the order they are said.
ALONG = {'brandon_x02': 'brandon_x02,brandon_06,n_end_5'}
# Put together while the game runs, so nobody will find them written down in it.
BUILT = {'brandon_x02', 'freddie_x14', 'freddie_x15', 'freddie_x16', 'freddie_x17', 'freddie_x18'}

old = TABLE.read_text().split(HEAD)[0].rstrip('\n'); rows, waiting = [], []
taken = {r.split('\t')[2] for r in old.split('\n') if r and r[0] != '#'}
for line in LINES.read_text().splitlines():
    i, who, shown, say = line.split('\t')
    if not (CLIPS/f'{i}.ogg').exists(): waiting.append(i); continue
    if shown in taken: print(f'  {i}: he has already read that one'); continue
    taken.add(shown); rows.append(f"{ALONG.get(i, i)}\t{'made, built as it runs' if i in BUILT or i.startswith('wait_') else 'made'}\t{shown}")
# He recorded this one, and nothing was ever listening for it: the verdict is shown whole.
whole = '"...Huh."\\n\\nAha sits back. He reads it again, more slowly, the way you check a step you expected to fail.\\n\\n"Yes. That\'s a puzzle."'
if whole not in taken: rows.insert(0, f'aha_09\tok\t{whole}')
TABLE.write_text(old+'\n'+HEAD+'\n'+'\n'.join(rows)+'\n'); print(len(rows), 'rows in the block;', len(waiting), 'lines still to be made:', ' '.join(waiting))

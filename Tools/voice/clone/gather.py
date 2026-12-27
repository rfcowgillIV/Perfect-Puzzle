"""Every line a character says that nobody has recorded, with only the words he says out loud.

    python3 Tools/voice/clone/gather.py > Tools/voice/clone/lines.tsv

id, who, the line as it is shown (the key the game looks it up by), and the
words between the quotation marks. The last column can be edited by hand
afterwards, to help it over a word it says badly; see SAY.
"""
import re, sys
sys.path.insert(0, 'Tools/voice')
SAY = {   # how to say it, where the words between the quotes are not enough by themselves
'captain_x01':"Rules! He has left you rules! On the lectern! Read them!",
'captain_x02':"Obey all four, and there is only one place in this hall it can possibly be. That is what rules are for.",
'captain_x03':"Ah. Rule five. I should have mentioned. It is taller than you are.",
'captain_x04':"At ease!",
'clue_x01':"I told you. I told you so.",
'clue_x03':"I was looking at a beetle! I can do two things. Something that holds water.",
'clue_x04':"We've known since October.",
'cluette_x01':"He carried it over there in one hand. So whatever he put it in has a handle. That's an inference. You're welcome.",
'cluette_x02':"One handle. That's my half. My brother has the other half, if you can get him off that beetle.",
'cluette_x03':"It's in the notebook. October the ninth. He is building a room!",
'gola_x01':"It's a goal! What a goal!",
'gola_x02':"A face! Find the face! That's it! That's the whole goal! Oh, it's perfect!",
'gola_x03':"There's one at yours, and there's one in here. Same fella!",
'gola_x04':"He's, er... He's green. I've said too much.",
'gola_x05':"We did it! We did it!",
'madame_x01':"A herring. A red one! I have never been so proud of anybody in my life.",
'madame_x02':"Darling. It's right there. In the case, with a light on it. I can't imagine why you're still looking.",
'madame_x03':"One of the things in this room has been telling you exactly what it is, since the moment you came in. And you said to yourself, oh, that's just a... No. No, you do it.",
'madame_x04':"It's a fish, darling!",
'madame_x05':"A whole month, darling, and I didn't breathe a word. It's the most honest lying I've ever done.",
'dial_x01':"That was about right.",
'dial_x02':"Three steps. Every one of them's easy. It's only hard if you start in the middle.",
'dial_x03':"Cold, then hot, then loud. The trough, the forge, the anvil. I've made that easier than he wanted. Don't tell him.",
'aha_x01':"Huh.", 'aha_x02':"Hmm.",
'aha_x03':"You're searching the room. Everybody does. What did you bring into the room?",
'aha_x04':"Aha! Yes! I would... pet the DOG! Hmm. Yes, yes. The brown one!",
'aha_x05':"The trick with a last piece, is that it was never really about the piece.",
'freddie_x02':"Well, go on, then.", 'freddie_x03':"Six. That's all the ones that are hidden.",
'freddie_x05':"One in every room. I've left you a note wherever I was being clever. And everyone's here, if you get stuck. I said there'd be breakfast.",
'freddie_x07':"I'm not helping. I'm supervising.", 'freddie_x08':"Warmer.",
'freddie_x09':"There are doors now. There were always doors. You've just got to walk at them.",
'freddie_x10':"Merry Christmas.", 'freddie_x11':"They've been good all morning. The garden door's open. It's through the greenhouse.",
'freddie_x12':"It took ages. The shelves alone!", 'freddie_x13':"That's the last one. I promise.",
'freddie_g1':"I did say that was the last one. This isn't one. This is just the garden.", 'freddie_g2':"Rufus brings it back. Ollie takes it somewhere better, and you have to go and admire it.",
'think_study_puzzletable':"That's a puzzle. Not the puzzle. A puzzle. I'm not touching it. I've touched it. I've stopped.",
'think_greenhouse_bed_front':"Leaves. Loads of leaves. I'm going to say, plant.",
'think_backstage_herring':"That's a fish. A red one. It's a red... Oh! Oh, that's very good.",
'freddie_g3':"Stay out here a bit. It's not that cold.",
}
# lines that are not in the characters' own section of HouseText, and a few from Case 6 and the ending
MORE = [
('dial_x05','dial','You ring the anvil. It rings.\\n\\n"Too soon," says Dial, without turning round. "Start with the easy one."',"Too soon. Start with the easy one."),
('freddie_g0','freddie','"You asked if I had another one," says Freddie.\\n\\nHe is standing by the fire looking at the ceiling, the way people do when they have hidden something.',"You asked if I had another one."),
('aha_x06','aha','"Not the Porter," says Aha. "Look at what you planted."',"Not the Porter. Look at what you planted."),
('aha_x07','aha','"The Bursar is already out, by your own evidence."',"The Bursar is already out, by your own evidence."),
('aha_x08','aha','"Your own clues clear the Fellow. Read them again."',"Your own clues clear the Fellow. Read them again."),
('aha_x09','aha','"The Cook? You ruled her out yourself, twice over."',"The Cook? You ruled her out yourself, twice over."),
('aha_x10','aha','"The Verger. Yes. Nothing in your puzzle touches him at all - which is exactly the trouble with him."',"The Verger. Yes. Nothing in your puzzle touches him at all. Which is exactly the trouble with him."),
('aha_x11','aha','"The Student is in the same position as the Verger: entirely unaccounted for."',"The Student is in the same position as the Verger. Entirely unaccounted for."),
('aha_x12','aha','"Three. Good. Show me when you are ready."',"Three. Good. Show me when you are ready."),
('aha_x13','aha','"Plant three of them."',"Plant three of them!"),
('aha_x14','aha','"This room is different. In all the others, somebody made a puzzle and you solved it." He holds out the chalk. "In here, you make the puzzle, and I am the one who has to solve it."',"This room is different! In all the others, somebody made a puzzle, and you solved it. In here, you make the puzzle. And I am the one who has to solve it!"),
('aha_x15','aha','"You tell me it was one person." He turns the page round. "Your clues clear that person, and point at somebody else. The clues do not take orders from you."',"You tell me it was one person. Your clues clear that person, and point at somebody else! The clues do not take orders from you."),
('aha_x16','aha','"I believed every word of your lie," says Aha, "and I still got the right answer. A lie has to lead me away from the truth. This one just stands there."',"I believed every word of your lie, and I still got the right answer! A lie has to lead me away from the truth. This one just stands there."),
('brandon_x02','brandon','"The Bursar," he says.\\n\\nThen, almost immediately, in a different voice: "...no. No, hang on."\\n\\nHe goes back to the top. You watch him find the thing you left there for him to find.',"It's the Bursar."),
('brandon_x01','brandon','"No," he says - not to you, to the paper. "No. You\'ve ruled him out twice over."\\n\\nHe goes still for a second, the way you do when you realise a thing was left for you.\\n\\nThen he taps it. He has it.',"No... No. You've ruled him out twice over."),
]

SRC = open('Assets/_Project/Scripts/Runtime/HouseText.cs').read()
WHO = {'Freddie': 'freddie', 'Captain Constraint': 'captain', 'Clue': 'clue', 'Clue-ette': 'cluette', 'Gola Goalsworth': 'gola',
       'Madame Misdirection': 'madame', 'Dial': 'dial', 'Professor Aha': 'aha'}
LIT = re.compile(r'(\$?)"((?:[^"\\]|\\.)*)"')

def unescape(s): return s.replace('\\"', '"').replace('\\n', '\n')

def spoken(s):
    """The quoted parts. A quote left open runs to the end of its paragraph."""
    return ' '.join(p.strip() for p in re.findall(r'"([^"]*)"', s)).strip()

def section(a, b): i = SRC.index(a); return SRC[i:SRC.index(b, i)]

rows, n = [], {}
def add(who, shown):
    say = spoken(shown)
    if not say: return
    n[who] = n.get(who, 0)+1; rows.append((f'{who}_x{n[who]:02d}', who, shown.replace('\n', '\\n'), say))

for part, only in ((section('public static string[] LinesFor', 'private static string[] Freddie('), None), (section('private static string[] Freddie(', 'private static string[] Party('), 'freddie'),
                   (section('private static string[] Party(', 'private static string[] Outside('), None)):
    who = only
    for line in part.split('\n'):
        for m in re.finditer(r'case ("?)([^":]+)\1:', line):
            if m[2] in WHO: who = WHO[m[2]]
        body = re.sub(r'case "[^"]+":', '', line)
        for d, text in LIT.findall(body):
            if d or ' ' not in text: continue
            add(who, unescape(text))
for number in ('One', 'Two', 'Three', 'Four', 'Five'):
    add('freddie', f'"{number} already?" says Freddie, and looks at the clock, and tries not to look pleased.')
outside = section('private static string[] Outside(', '// ------------------------------------------------------------ the bits in between')
for k, (d, text) in enumerate(LIT.findall(outside), 1): t = unescape(text); rows.append((f'freddie_g{k}', 'freddie', t.replace('\n', '\\n'), spoken(t)))
rows += MORE

# Asked too soon. The number goes in while the game runs, so there is one of each.
soon = open('Assets/_Project/Scripts/Runtime/TooSoon.cs').read()
MOST = {'Gola Goalsworth': 3, 'Captain Constraint': 4, 'Clue-ette': 4, 'Madame Misdirection (in the mirror)': 5, 'Dial': 6}
for name, last, more in re.findall(r'"([^"]+)" => \("([^"]*)",\s*"([^"]*)"\)', soon):
    for k in range(1, MOST[name]+1):
        t = last if k == 1 else more.format(('One', 'Two', 'Three', 'Four', 'Five', 'Six')[k-1])
        rows.append((f"wait_{WHO[name.split(' (')[0]] if name.split(' (')[0] in WHO else WHO[name]}_{k}", WHO[name.split(' (')[0]], t, t))

# What the detective thinks about the furniture: every word of it is said.
rooms = open('Assets/_Project/Scripts/Runtime/Thoughts.cs').read()
for room, body in re.findall(r'\["(\w+)"\] = new\[\]\s*\{(.*?)\n            \},', rooms, re.S):
    for call in re.findall(r'^\s*T\((.*)\),$', body, re.M):
        pieces, *said = [unescape(t) for _, t in LIT.findall(call)]
        for k, t in enumerate(said, 1): rows.append((f"think_{room}_{pieces.split()[0].lower().replace('.', '')}{k if k > 1 else ''}", 'freddie', t, t))
for name in ('Again', 'Got', 'Nothing', 'Floor'):
    body = rooms[rooms.index(f'string[] {name} ='):]
    for k, (_, t) in enumerate(LIT.findall(body[:body.index('};')]), 1): rows.append((f'think_{name.lower()}{k}', 'freddie', unescape(t), unescape(t)))

# New Year's Eve. Everybody out there is Freddie, except Dial, who has a function to himself.
late = open('Assets/_Project/Scripts/Runtime/WoodsText.cs').read(); his = late.index('private static string[] Dial('); done = late.index("what you've got so far")
SAY.update({
 'freddie_w_couldbe': "Could be anybody's.", 'freddie_w_ahawellthat': "Aha! Well. That settles it. Dial.", 'freddie_w_dialdialcried': "Dial? Dial cried at a sundial once! Because it was cloudy.",
 'freddie_w_anditworked': "And it worked, is the awful thing. It was lovely. Only then, I started thinking about everything else that can't get in, if it's always nine o'clock.",
 'freddie_w_newyearbreakfast': "New Year. Breakfast... The next one.", 'freddie_w_lookatit': "Look at it go!", 'freddie_w_everybodylooksat': "Everybody looks at me. It's the coat. You want to be looking at what's behind the needle.",
 'freddie_w_mewellthats': "Me. Well... That's a big thing to say to a detective. You'd want to be able to prove it.", 'freddie_w_haveigot': "Have I got another one? I've got all of them.",
 'freddie_w_onlydontyou': "Only... don't you want to say who did it first? It's sort of the whole thing.",
 'dial_w_andheresa': "And here's a funny thing. The dogs never made a sound. They go off like an alarm, every single time I come up that path. And I've known them years."})
used = set()
for m in LIT.finditer(late):
    t = unescape(m[2])
    if m[1] or '"' not in t or m.start() > done: continue
    say = re.sub(r',$', '.', re.sub(r',(?= [A-Z])(?! I\b| Freddie| Dial| Brandon)', '.', spoken(t))); who = 'dial' if his < m.start() else 'freddie'
    if m.start() > his and 'says Freddie' in t: who = 'freddie'
    say = re.sub(r'\s+', ' ', say); key = f"{who}_w_{''.join(re.sub('[^a-z ]', '', say.lower()).split()[:3])}"[:28]
    while key in used: key += 'b'
    used.add(key); rows.append((key, who, t.replace('\n', '\\n'), say))

# The case on the desk: what they say when it was them, and what Freddie says about it.
desk = open('Assets/_Project/Scripts/Runtime/DailyText.cs').read(); KEY = {'clue_ette': 'cluette', 'misdirection': 'madame'}
SAY.update({'freddie_d_card': "You asked if I had another one. One a day. All year.", 'aha_d_1': "Aha! ... Oh. It was me.", 'captain_d_2': "I was within regulations!",
 'madame_d_1': "Look over there!", 'cluette_d_3': "It's a fair cop.", 'captain_d_8': "Rule nine! Rule... nine.", 'clue_d_8': "Cluette put me up to it.", 'freddie_d_tomorrow': "Don't worry. There'll be another one tomorrow.", 'cluette_d_8': "Took you long enough. No, it was good. It was good."})
def tidy(t):
    """What is between the quotes. A comma before "says Gola." was only ever a full stop."""
    out = ''
    for m in re.finditer(r'"([^"]*)"([^"]*)', t):
        q = m[1].strip(); out += ' '+(q[:-1]+'.' if q.endswith(',') and re.search(r'[.!?]', m[2]) else q)
    return re.sub(r',$', '.', re.sub(r'\s+', ' ', out).strip())
for key, body in re.findall(r'^            P\("(\w+)", "[^"]+",\n(.*?)\),$', desk, re.S | re.M):
    for k, (_, t) in enumerate(LIT.findall(body), 1):
        t = unescape(t); who = KEY.get(key, key)
        if '"' in t: rows.append((f'{who}_d_{k}', who, t, tidy(t)))
for name, one in (('FirstExcuse', 'freddie_d_first'), ('Tomorrow', 'freddie_d_tomorrow')):
    t = unescape(LIT.search(desk[desk.index(f'string {name} ='):])[2]); rows.append((one, 'freddie', t, tidy(t)))
card = unescape(LIT.search(desk[desk.index('string WelcomeCard ='):])[2]); rows.append(('freddie_d_card', 'freddie', card.replace('\n', '\\n'), card.replace('\n', ' ')))
go = desk[desk.index('string[] FirstGo ='):]
for k, (_, t) in enumerate(LIT.findall(go[:go.index('};')]), 1): t = unescape(t); rows.append((f'freddie_d_go{k}', 'freddie', t, tidy(t)))

# What hangs in the gallery, and what he says when you stand next to him in it.
hung = open('Assets/_Project/Scripts/Runtime/GalleryText.cs').read()
for key, body in re.findall(r'^            P\("(\w+)", (.*?)\),$', hung, re.S | re.M):
    t = unescape(LIT.findall(body)[-1][1]); rows.append((f'freddie_h_{key}', 'freddie', t, t))
said = [unescape(t) for _, t in LIT.findall(hung[hung.index('] ComeIn ='):hung.index('public static string Idle(')]) if 'says Freddie' in unescape(t)]
for k, t in enumerate(said): rows.append((f'freddie_h_{k or "in"}', 'freddie', t, tidy(t)))

for i, who, shown, say in rows: print('\t'.join((i, who, shown, SAY.get(i, say))))

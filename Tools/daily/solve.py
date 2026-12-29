"""Solves the case on the desk the way a person would: from the words on the page and nothing else.

DailyCase.cs checks its own work, but it checks the rules it meant to write.
This reads the English, so a clue that says one thing and means another is
caught here. solve.py <json from Tools/daily>"""
import json,re,sys,itertools,collections
NTH={w:i for i,w in enumerate(('first','second','third','fourth','fifth','sixth'))}; HALF={f'half past {w}':h+.5 for h,w in enumerate(('four','five','six','seven','eight','nine','ten'),4)}
def fact(t,S,c):
    """Is this sentence true if it was suspect c?"""
    me=S[c]; room,thing,hour=me['facts'][0],me['facts'][1],int(me['facts'][2].split()[0]); others=[s for i,s in enumerate(S) if i!=c]; H=lambda s:int(s['facts'][2].split()[0])
    rm=lambda x:x.replace('from ','').replace('in ','')
    m=re.match(r"There's no sign of .*, so it wasn't anybody with (.*)\.$",t)
    if m: return thing!=m[1]
    m=re.match(r"There's no .* so it wasn't anybody (.*)\.$",t)
    if m: return rm(m[1])!=room
    m=re.match(r"There's .* It was somebody with (.*) or (.*)\.$",t)
    if m: return thing in m.groups()
    m=re.match(r"There's a trace of .* It was somebody (.*) or (.*)\.$",t)
    if m: return room in [rm(x) for x in m.groups()]
    m=re.match(r"If it was somebody (.*), then it was somebody with (.*)\.$",t)
    if m: return room!=rm(m[1]) or thing==m[2]
    m=re.match(r"Either they'd been (.*) or they had (.*)\. Not both\.$",t)
    if m: return (room==rm(m[1]))!=(thing==m[2])
    m=re.match(r"At (half past \w+), .*\. It was somebody who went past after that\.$",t)
    if m: return hour>HALF[m[1]]
    m=re.match(r"By (half past \w+), .*\. It was somebody who'd already been past\.$",t)
    if m: return hour<HALF[m[1]]
    if t.startswith('Whoever it was, somebody else had been in the same room'): return any(o['facts'][0]==room for o in others)
    if t.startswith('Whoever it was had a room to themselves'): return all(o['facts'][0]!=room for o in others)
    if t.startswith('Whoever it was, somebody else was carrying the same'): return any(o['facts'][1]==thing for o in others)
    if t.startswith('Nobody else was carrying'): return all(o['facts'][1]!=thing for o in others)
    m=re.match(r"The last person to go past before them had (.*)\.$",t)
    if m: b=[o for o in others if H(o)<hour]; return bool(b) and max(b,key=H)['facts'][1]==m[1]
    m=re.match(r"(?:They|Whoever did it) went past (later|earlier) than (.*) did\.$",t)
    if m: o=next(s for s in S if s['name']==m[2]); return hour>H(o) if m[1]=='later' else hour<H(o)
    raise SystemExit('cannot read: '+t)
def order(t,at,n):
    P=lambda x:at[x.lower()]; w=lambda x:n-1 if x=='last' else NTH[x]
    m=re.match(r"(.*) wasn't (\w+)\.$",t)
    if m: return P(m[1])!=w(m[2])
    m=re.match(r"(.*) was either first or last\.$",t)
    if m: return P(m[1]) in (0,n-1)
    m=re.match(r"(.*) came down right behind (.*)\.$",t)
    if m: return P(m[1])==P(m[2])+1
    m=re.match(r"(.*) came down before (.*)\.$",t)
    if m: return P(m[1])<P(m[2])
    m=re.match(r"(.*) and (.*) didn't come down one after the other\.$",t)
    if m: return abs(P(m[1])-P(m[2]))!=1
    m=re.match(r"Exactly (one|two) (?:person|people) came down between (.*) and (.*)\.$",t)
    if m: return abs(P(m[2])-P(m[3]))==(2 if m[1]=='one' else 3)
    m=re.match(r"(.*) came down after one of (.*) and (.*), and before the other\.$",t)
    if m: a,b=sorted((P(m[2]),P(m[3]))); return a<P(m[1])<b
    raise SystemExit('cannot read: '+t)
def said(t,S,c,lying=None):
    q=re.search(r'"(.*)"',t)[1]; nm=S[c]['name']
    m=re.match(r"It wasn't me\.$",q)
    if m: return None
    m=re.match(r"It was (.*) or (.*)\.$",q)
    if m: return nm in m.groups()
    m=re.match(r"It was (.*)\.$",q)
    if m: return nm==m[1]
    m=re.match(r"It wasn't (.*)\.$",q)
    if m: return nm!=m[1]
    m=re.match(r"(.*) is lying\.$",q)
    if m: return nm.lower()==m[1].lower()       # only on days when only the culprit lies
    m=re.match(r"(.*) is telling the truth\.$",q)
    if m: return nm.lower()!=m[1].lower()
    raise SystemExit('cannot read: '+t)
def solve(c):
    S=c['suspects']; n=len(S)
    if c['kind']=='Facts':
        lies=[sum(not fact(t,S,i) for t in c['clues']) for i in range(n)]; want={'Every clue is true.':0,'Exactly one of these clues is a lie.':1,'Every one of these clues is a lie.':len(c['clues'])}[c['rule']]
        need=want!=0 or all(sum(all(fact(t,S,i) for k,t in enumerate(c['clues']) if k!=j) for i in range(n))>1 for j in range(len(c['clues']))); return [i for i in range(n) if lies[i]==want],need
    if c['kind']=='Order':
        names=[s['name'].lower() for s in S]; q=re.search(r'came down (\w+)\?',c['question'])[1]; k=n-1 if q=='last' else NTH[q]
        fits=lambda cl:[p for p in itertools.permutations(names) if all(order(t,{x:i for i,x in enumerate(p)},n) for t in cl)]
        ok=fits(c['clues']); need=all(len(fits([t for t in c['clues'] if t!=u]))>1 for u in c['clues']); return ([names.index(ok[0][k])] if len(ok)==1 else [-1]*len(ok)),need
    true=lambda i,c_:(c_!=i) if said(S[i]['says'],S,c_) is None else said(S[i]['says'],S,c_)
    if c['rule']=='Only the one who did it is lying.': return [k for k in range(n) if all(true(i,k)!=(i==k) for i in range(n))],True
    return [k for k in range(n) if sum(not true(i,k) for i in range(n))==2],True
if __name__=='__main__':
    D=json.load(open(sys.argv[1])); bad=0; T=collections.Counter(); lens=[]
    for c in D:
        a,need=solve(c); T[c['kind']]+=1
        if a!=[c['answer']] or not need: bad+=1; bad<6 and print('WRONG',c['date'],c['kind'],a,c['answer'],need)
        # what it says when he is wrong
        for i,w in enumerate(c['why']):
            if i==c['answer']: continue
            m=re.search(r'(?:the|make the) (\w+) clue',w)
            if m and (fact(c['clues'][NTH[m[1]]],c['suspects'],i)!=('true' in w)): bad+=1; bad<6 and print('BAD REASON',c['date'],w)
            m=re.search(r'would make (\w+) of the clues',w)
            if m and {'two':2,'three':3,'four':4}[m[1]]!=sum(not fact(t,c['suspects'],i) for t in c['clues']): bad+=1; bad<6 and print('BAD COUNT',c['date'],w)
    print(len(D),'cases read and solved from the words alone,',bad,'wrong.',dict(T))
    ans=[c['suspects'][c['answer']]['key'] for c in D]; ti=[c['title'] for c in D]; ex=[c['excuse'] for c in D]
    print('culprits',collections.Counter(ans)); print('same culprit two days running:',sum(a==b for a,b in zip(ans,ans[1:])),' shortest gap between the same crime:',min(j-i for t in set(ti) for i,j in zip([k for k,x in enumerate(ti) if x==t],[k for k,x in enumerate(ti) if x==t][1:])))
    print('same ending word for word within a year:',sum((a,b)==(x,y) for i,(a,b) in enumerate(zip(ti,ex)) for x,y in zip(ti[i+1:i+366],ex[i+1:i+366])))
    print('where the answer sits',collections.Counter((len(c['suspects']),c['answer']) for c in D).most_common(20)); print('clues',collections.Counter((c['kind'],len(c['clues'])) for c in D)); print('longest clue',max((len(t),t) for c in D for t in c['clues'])); print('longest setting',max((len(c['setting']),c['setting']) for c in D)); print('longest why',max((len(w),w) for c in D for w in c['why']))

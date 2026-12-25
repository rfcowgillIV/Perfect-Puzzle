"""Cuts it to the title theme: forty seconds, sixteen bars, so everything lands on a bar."""
import subprocess, glob, numpy as np, cv2, sys
from PIL import Image, ImageDraw, ImageFont
T='/home/claude/trailer/'; W,H=1920,1080; BAR=75; FONT='/home/claude/perfect-puzzle/Assets/_Project/Art/Fonts/Jersey20-Regular.ttf'
def text(lines,y,size=78,ink=(248,238,222),small=None):
    """white-ish words with a soft dark edge, as a premultiplied overlay"""
    im=Image.new('RGBA',(W,H)); d=ImageDraw.Draw(im); yy=y
    for i,l in enumerate(lines):
        s=size if not small or i==0 else small; f=ImageFont.truetype(FONT,s); w=d.textlength(l,font=f); d.text(((W-w)/2,yy),l,font=f,fill=(*ink,255),stroke_width=6,stroke_fill=(10,9,18,235)); yy+=int(s*1.12)
    a=np.asarray(im).astype(np.uint16); al=a[...,3:]; rows=np.where(al[...,0].any(1))[0]; r0,r1=rows[0],rows[-1]+1
    return r0,r1,(a[r0:r1,:,:3]*al[r0:r1]//255)[...,::-1].astype(np.uint8),al[r0:r1].astype(np.uint8)
def put(f,t,k):
    if k<=0: return
    r0,r1,c,a=t; k=int(256*min(1,k)); aa=(a.astype(np.uint32)*k>>8); f[r0:r1]=((f[r0:r1].astype(np.uint32)*(255-aa))//255+(c.astype(np.uint32)*k>>8)).clip(0,255).astype(np.uint8)
frames=lambda s:sorted(glob.glob(T+s+'/*.jpg')); LOW=860
shots=[  # (what, first frame, how many, words, fade the words in after)
 (None,0,75,["A detective wants to give his husband","the perfect puzzle."],4),
 ('open','press',150,["First he has to find out what one is made of."],62),('open',200,75,[],0),
 ('case1',0,75,["A goal."],20),('case2',0,75,["Rules."],20),('case3',0,75,["Clues."],20),('case4',0,75,["Red herrings."],20),('case5',0,75,["A curve."],20),('case6',0,75,["And an aha!"],20),
 ('library',4,75,["Seven people with opinions."],8),('home',10,75,["Two dogs."],8),('garden',0,112,[],0),('title',0,188,[],0)]
def main(out):
    p=subprocess.Popen(['ffmpeg','-v','error','-y','-f','rawvideo','-pix_fmt','bgr24','-s',f'{W}x{H}','-r','30','-i','-','-i','/home/claude/perfect-puzzle/Assets/_Project/Audio/Music/music_01_title.ogg','-af','afade=t=out:st=38.2:d=1.8,loudnorm=I=-15:TP=-1.2:LRA=9','-c:v','libx264','-preset','medium','-crf','22','-pix_fmt','yuv420p','-c:a','aac','-b:a','192k','-ar','48000','-movflags','+faststart','-t','40',out],stdin=subprocess.PIPE)
    n=0
    for what,first,count,words,late in shots:
        fs=frames(what) if what else []; press=first=='press'; first=50 if press else first
        t=(text(words,(H-84*len(words))//2-10) if not what else text(words,LOW) if what=='open' else text(words,846 if what in ('library','home') else 690 if what=='case6' else 452,118 if what in ('library','home') else 132)) if words else None
        end=[text(["Play it in your browser"],868,54,(255,222,140)),text(["rfcowgilliv.github.io/Perfect-Puzzle"],924,54),text(["Designed by Freddie Tindle-Cowgill.  Built with Claude."],1008,36,(196,200,220))] if what=='title' else []
        for i in range(count):
            f=np.zeros((H,W,3),np.uint8) if not what else cv2.imread(fs[min(first+i,len(fs)-1)])
            if t: put(f,t,min((i-late)/9,(count-1-i)/7 ))
            if what=='title':
                k=min(1,max(0,(i-50)/24)); f[:]=(f*(1-k*.93*np.clip((np.arange(H)-838)/24,0,1)[:,None,None])).astype(np.uint8) if k else f
                for j,e in enumerate(end): put(f,e,(i-66-14*j)/12)
            if what is None and i>62: pass
            if what=='open' and press and i<12: f=(f*(i/12)).astype(np.uint8)
            if n>=1176: f=(f*max(0,(1199-n)/23)).astype(np.uint8)
            p.stdin.write(f.tobytes()); n+=1
    p.stdin.close(); p.wait(); print(n,'frames')
if __name__=='__main__': main(sys.argv[1])

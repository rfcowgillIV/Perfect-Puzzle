"""The picture on the desk, and how it is cut.

Three hundred and seventy-eight pieces, twenty-seven by fourteen. Thirteen of them are
in when he sits down, because he knows you would only have started with the corners.
That leaves one for every day of 2027.

    python3 Tools/gen_daily.py      -> Art/Jigsaw/year.png, desk_card.png, Data/Daily/year_cut.bytes
"""
from pathlib import Path
import math
import numpy as np, cv2
from PIL import Image
ROOT=Path(__file__).resolve().parent.parent; ART=ROOT/"Assets/_Project/Art"; CAST=next(ART.rglob("cast_detective_3_0.png")).parent
W,H=864,448; ACROSS,DOWN=27,14; R=np.random.default_rng(2027)

def picture():
    src=np.asarray(Image.open(ROOT/"docs/img/title.jpg").convert("RGB"))              # 1600x900
    top=26; k=2*W/1600; a=cv2.resize(src[top:top+int(1600*H/W)+1],(2*W,2*H),interpolation=cv2.INTER_AREA).astype(np.float32)
    at=lambda x,y:(x*1600/1280*k,(y*1600/1280-top)*k)                                 # a point on the 1280-wide proof
    # midnight, and not a minute before
    cx,cy=at(658.5,198); r=30*1.25*k; yy,xx=np.mgrid[:2*H,:2*W]; d=np.hypot(xx-cx,yy-cy); face=a[int(cy+r*.45),int(cx+r*.45)].copy(); a[d<r*.74]=face
    for w,l in ((6,.44),(4,.70)): a[int(cy-r*l):int(cy+4),int(cx-w/2):int(cx+w/2)]=(38,30,34)
    # fireworks, which are dots like everything else
    light=np.zeros_like(a); P=6
    def burst(x,y,rad,col,rays,seed,tail=.55):
        g=np.random.default_rng(seed)
        for i in range(rays):
            t=2*math.pi*(i+g.random()*.5)/rays; far=rad*(.82+.25*g.random())
            for s in np.arange(tail*.35,1.0,P*1.25/far):
                q=far*s; px,py=x+q*math.cos(t),y+q*math.sin(t)+rad*.16*s*s; b=(.30+.85*s)*(1 if s<.93 else 1.35)
                X,Y=int(px//P*P),int(py//P*P)
                if 0<=X<2*W-P and 0<=Y<2*H-P: light[Y:Y+P,X:X+P]=np.maximum(light[Y:Y+P,X:X+P],np.array(col)*min(1.25,b))
        for _ in range(rays):
            t,q=g.random()*6.283,rad*(1.02+.16*g.random()); X,Y=int((x+q*math.cos(t))//P*P),int((y+q*math.sin(t))//P*P)
            if 0<=X<2*W-P and 0<=Y<2*H-P: light[Y:Y+P,X:X+P]=np.maximum(light[Y:Y+P,X:X+P],np.array((255,250,220))*.9)
    burst(*at(205,112),*(135,(255,206,96),26,1)); burst(*at(420,70),*(92,(255,120,150),20,2)); burst(*at(818,82),*(104,(120,226,214),22,3)); burst(*at(1168,205),*(112,(190,150,255),22,4)); burst(*at(62,232),*(66,(130,200,255),16,5))
    sky=np.zeros((2*H,2*W),np.float32); lum=a.mean(2); blue=(a[...,2]>a[...,0]*1.25); sky[blue]=1; sky[int(at(0,470)[1]):]=0
    sky=(cv2.erode(sky,np.ones((5,5)))>0).astype(np.float32)[...,None]
    glow=cv2.GaussianBlur(light,(0,0),30)*.9+cv2.GaussianBlur(light,(0,0),9)*.45
    a=a+glow*sky*.55; m=(light.max(2,keepdims=True)>20)*sky; a=a*(1-m)+np.maximum(a,light)*m
    snow=np.zeros((2*H,2*W,1),np.float32); snow[int(at(0,540)[1]):]=1; a=a+cv2.GaussianBlur(cv2.resize(glow,(2*W,2*H)),(0,0),60)[::-1]*snow*.25
    # all four of them, on the path, looking up
    def stand(name,x,feet,s=3,flip=False):
        i=Image.open(CAST/name).convert("RGBA"); i=i.transpose(Image.FLIP_LEFT_RIGHT) if flip else i; i=i.resize((i.width*s,i.height*s),Image.NEAREST); p=np.asarray(i).astype(np.float32); al=p[...,3]>128; ys=np.where(al.any(1))[0].max()
        X,Y=int(x-i.width/2),int(feet-ys); sh=np.zeros((2*H,2*W),np.float32); cv2.ellipse(sh,(int(x),int(feet)),(int(i.width*.30),9),0,0,360,1,-1); a[:]=a*(1-.45*cv2.GaussianBlur(sh,(0,0),3)[...,None])
        y1=min(2*H,Y+i.height); part=a[Y:y1,X:X+i.width]; mm=al[:y1-Y]; part[mm]=p[:y1-Y][mm][:,:3]*np.array([.80,.82,1.0])+np.array([10,6,8])
    fx,fy=at(684,671); hole=np.zeros((2*H,2*W),np.uint8); x0,y0=at(656,588); x1,y1=at(712,676); hole[int(y0):int(y1),int(x0):int(x1)]=255
    a[:]=cv2.inpaint(np.clip(a,0,255).astype(np.uint8),hole,7,cv2.INPAINT_TELEA)       # he was there on his own
    stand("cast_detective_3_0.png",fx-22,fy); stand("cast_partner_3_0.png",fx+56,fy); stand("cast_ollie_3_0.png",fx-100,fy+16); stand("cast_rufus_3_0.png",fx+122,fy+18)
    a=np.clip(a,0,255).astype(np.uint8); Image.fromarray(a).resize((W,H),Image.BOX).save(ART/"Jigsaw/year.png"); return a

def cut():
    """Which piece every pixel of it belongs to, at half size: two bytes each, low one first, top row first."""
    w,h=W//2,H//2; c=w//ACROSS; ids=np.zeros((h,w),np.int32); yy,xx=np.mgrid[:h,:w]; ids=(yy//c)*ACROSS+xx//c
    out=ids.copy()
    def tab(x,y,dx,dy,frm):                                            # a knob from one piece into its neighbour
        px,py=x+dx*2.6,y+dy*2.6; near=np.hypot(xx+.5-px,yy+.5-py)<2.9; out[near]=frm
    for r in range(DOWN):
        for q in range(ACROSS):
            me=r*ACROSS+q
            if q<ACROSS-1: s=R.random()<.5; y=r*c+c/2+R.integers(-1,2); x=(q+1)*c; tab(x,y,1 if s else -1,0,me if s else me+1)
            if r<DOWN-1: s=R.random()<.5; x=q*c+c/2+R.integers(-1,2); y=(r+1)*c; tab(x,y,0,1 if s else -1,me if s else me+ACROSS)
    d=ROOT/"Assets/_Project/Data/Daily"; d.mkdir(parents=True,exist_ok=True); (d/"year_cut.bytes").write_bytes(out.astype("<u2").tobytes()); return out

if __name__=="__main__":
    a=picture(); ids=cut(); edge=(ids!=np.roll(ids,1,0))|(ids!=np.roll(ids,1,1)); b=np.asarray(Image.open(ART/"Jigsaw/year.png")).copy(); e=np.repeat(np.repeat(edge,2,0),2,1); proof=b.astype(np.float32); proof[e]*=.72; Image.fromarray(proof.astype(np.uint8)).resize((1728,896),Image.NEAREST).save("/tmp/year_proof.png"); print(len(np.unique(ids)),"pieces")

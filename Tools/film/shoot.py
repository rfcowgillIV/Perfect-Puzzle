exec(open('/tmp/film.py').read()); exec(open('/tmp/second.py').read())
import shutil,sys
ROOT=open('/tmp/webdir').read().strip(); W,H=1920,1080; PORT=[8190]
def shot(p,tag,url,n=2):
    out=f'/home/claude/trailer/{tag}'; shutil.rmtree(out,ignore_errors=True); PORT[0]+=1; f=Film(p,ROOT,url+'&film=30',W=W,H=H,out=out,port=PORT[0]); ok=second(f,n,240); print(tag,ok,time.strftime('%H:%M:%S'),flush=True); return f
want=sys.argv[1:]
with sync_playwright() as p:
    if 'open' in want:
        f=shot(p,'open','?scene=title',1); f.hold(); f.run(6.5,False); f.run(1.6)          # the splash, and then the house
        f.pg.keyboard.down('Enter'); f.run(2/30); f.pg.keyboard.up('Enter'); n=f.n
        b=f.pg.evaluate("1"); f.click(W/2,H*.815); f.run(7.6); print('frames',f.n,[l[:80] for _,l in f.logs][-3:]); f.close()
    if 'title' in want: f=shot(p,'title','?scene=title',1); f.hold(); f.run(6.7,False); f.run(6.3); f.close()
    for k in range(1,7):
        if f'case{k}' in want: f=shot(p,f'case{k}',f'?case={k}'); f.hold(); f.run(2.9); f.close()
    if 'library' in want: f=shot(p,'library','?room=library&found=7&built=2'); f.hold(); f.run(3.5,False); f.pg.keyboard.down('w'); f.run(.7); f.pg.keyboard.up('w'); f.run(2.2); f.close()
    if 'home' in want: f=shot(p,'home','?room=home&found=7&built=1'); f.hold(); f.run(4,False); f.pg.keyboard.down('d'); f.run(.6); f.pg.keyboard.up('d'); f.run(3); f.close()
    if 'garden' in want:
        f=shot(p,'garden','?room=garden&found=7&built=2'); f.hold(); f.run(4,False); k=len(f.logs)
        exec(open('/tmp/wplay.py').read().split('class Night')[0]); 
        class G: pass
        g=G(); g.W,g.H,g.me,g.maxfov=W,H,(5,.6),70; x,y=Game.at(g,(1.2,.2,4.25)); f.click(x,y,False); f.run(3.5,False); f.click(W*.72,H*.42,False); f.run(4.6); print([l[:90] for _,l in f.logs[k:]]); f.close()
print('done',time.strftime('%H:%M:%S'))

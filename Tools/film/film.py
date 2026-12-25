"""Films the game a frame at a time: ?film=30 makes each one a thirtieth of a second, and nothing is drawn until it is asked for."""
import sys,subprocess,time,base64,os,socket,json
from playwright.sync_api import sync_playwright
HOOK="""(()=>{let q=[],on=false;const real=window.requestAnimationFrame.bind(window);window.__held=()=>on;
window.requestAnimationFrame=cb=>{if(!on)return real(cb);q.push(cb);return q.length};
window.__hold=v=>{on=v;if(!v){const p=q;q=[];p.forEach(c=>real(c))}};
window.__step=(shoot)=>{const p=q;q=[];const t=performance.now();for(const c of p)c(t);if(!shoot)return p.length;return document.querySelector('canvas').toDataURL('image/jpeg',.93).slice(23)}})()"""
class Film:
    def __init__(s,p,root,url,W=1280,H=720,port=8180,out='/tmp/film'):
        q=socket.socket(); assert q.connect_ex(('127.0.0.1',port))!=0,'port'; q.close(); os.makedirs(out,exist_ok=True); s.out,s.n,s.logs=out,0,[]; s.W,s.H=W,H
        s.srv=subprocess.Popen(['python3','-I','-m','http.server',str(port),'--bind','127.0.0.1','--directory',root],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL); time.sleep(.8)
        s.b=p.chromium.launch(args=['--use-angle=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']); s.pg=s.b.new_page(viewport={'width':W,'height':H}); s.pg.add_init_script(HOOK)
        s.pg.on('console',lambda m:s.logs.append((s.n,m.text.strip()))); s.pg.goto(f'http://127.0.0.1:{port}/{url}')
    def until(s,word,timeout=150):
        e=time.time()+timeout
        while time.time()<e:
            if any(word in l for _,l in s.logs): return True
            s.pg.wait_for_timeout(200)
        return False
    def hold(s): s.pg.evaluate('__hold(true)'); s.pg.wait_for_timeout(300)
    def run(s,sec,shoot=True,fps=30):
        for _ in range(round(sec*fps)):
            d=s.pg.evaluate(f'__step({str(shoot).lower()})')
            if shoot: open(f'{s.out}/{s.n:05d}.jpg','wb').write(base64.b64decode(d)); s.n+=1
            else: s.n+=0
    def key(s,k,frames=2,shoot=True): s.pg.keyboard.down(k); s.run(frames/30,shoot); s.pg.keyboard.up(k); s.run(1/30,shoot)
    def click(s,x,y,shoot=True): s.pg.mouse.move(x,y); s.run(1/30,shoot); s.pg.mouse.down(); s.run(2/30,shoot); s.pg.mouse.up(); s.run(1/30,shoot)
    def close(s): s.b.close(); s.srv.kill()

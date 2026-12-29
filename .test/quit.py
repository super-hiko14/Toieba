# 1) 終了にかかる時間と、直前の保存が残るか  2) しまう瞬間に、中身のないコマがはさまるか。前の版と直した版を比べる
import sys,os,subprocess,time,json,threading,http.server,urllib.parse,shutil; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
from win import *
import ctypes as C
os.makedirs('out',exist_ok=True); log=open('out/log.txt','w',encoding='utf8')
def P(*a): s=' '.join(map(str,a)); print(s,flush=True); log.write(s+'\n'); log.flush()
w32.OpenEventW.restype=C.c_void_p; w32.SetEvent.argtypes=[C.c_void_p]; w32.CloseHandle.argtypes=[C.c_void_p]
seen=[]
class H(http.server.SimpleHTTPRequestHandler):
    def __init__(s,*a): super().__init__(*a,directory='www')
    def do_GET(s):
        if s.path.startswith('/log'): q=urllib.parse.parse_qs(urllib.parse.urlparse(s.path).query); seen.append((q['k'][0],int(q['v'][0]))); s.send_response(204); s.end_headers(); return
        super().do_GET()
    def log_message(s,*a): pass
d='www/monooki/toieba'; shutil.copytree('site/monooki/toieba',d); p=d+'/index.html'; h=open(p,encoding='utf8').read()
probe='''<script>localStorage.setItem("toieba:settings",JSON.stringify({lang:"ja",theme:"light",motion:"on"}));fetch("/log?k=first&v="+(localStorage.probe||0));setInterval(()=>{const n=Date.now();localStorage.probe=n;fetch("/log?k=probe&v="+n)},50)</script>'''
open(p,'w',encoding='utf8',newline='').write(h.replace('<meta charset="UTF-8">','<meta charset="UTF-8">'+probe,1))
threading.Thread(target=http.server.ThreadingHTTPServer(('127.0.0.1',8765),H).serve_forever,daemon=True).start()
prof=os.path.join(os.environ['LOCALAPPDATA'],'Toieba')
def browsers(): return subprocess.run(['tasklist','/fi','IMAGENAME eq msedgewebview2.exe','/fo','csv','/nh'],capture_output=True,text=True).stdout.count('msedgewebview2')
def start(exe):
    seen.clear(); a=subprocess.Popen([exe,'--url','http://127.0.0.1:8765/monooki/toieba/','--hotkey','Ctrl+Alt+F9'])
    if not until(lambda:any(k=='probe' for k,_ in seen),60): P('NG ページが読めない')
    time.sleep(3); return a
def quit_(a):
    n=w32.OpenEventW(2,False,'Toieba.Quit'); last=max([v for k,v in seen if k=='probe'] or [0]); t=time.perf_counter(); w32.SetEvent(n); w32.CloseHandle(n)
    tb=None
    while a.poll() is None and time.perf_counter()-t<20:
        if tb is None and not browsers(): tb=time.perf_counter()-t
        time.sleep(.02)
    return round(time.perf_counter()-t,2),(None if tb is None else round(tb,2)),max([v for k,v in seen if k=='probe'] or [0])
anim(); workarea(); Z=time.sleep
def hot(): send([IN(1,IU(ki=KI(v,0,f,0,None))) for v,f in ((0x11,0),(0x12,0),(0x78,0),(0x78,2),(0x12,2),(0x11,2))])
def hides(a,name,n=12):
    bad=0; W0,H0=size(); box=(W0//2-340,int(H0*.2)-20,W0//2+340,int(H0*.2)+300)
    for i in range(n):
        hot(); until(lambda:wins(a.pid),3); Z(.6)
        with Rec(box) as R:
            Z(.1); hot(); Z(.5)
        px=[R.image(k).getpixel((340,60)) for k in range(len(R.frames))]; bg=px[-1]; far=[max(abs(x-y) for x,y in zip(c,bg)) for c in px]
        hole=any(far[k]<=3 and any(f>8 for f in far[k+1:]) for k in range(1,len(far))); bad+=hole   # いちど背景が見えて、また窓が見えた
        if hole and bad<3:
            for k in range(len(R.frames)): R.image(k).save(f'out/{name}-{i}-{k:02d}.png')
        Z(.3)
    P(name,'中身のないコマ',bad,'/',n)
LIVE='https://super-hiko14.com/monooki/toieba/'
def start2(exe,live,extra=()):
    seen.clear(); a=subprocess.Popen([exe,'--url',LIVE if live else 'http://127.0.0.1:8765/monooki/toieba/','--hotkey','Ctrl+Alt+F9',*extra])
    if live: Z(9)
    else: until(lambda:any(k=='probe' for k,_ in seen),60); Z(3)
    return a
def timed(a,act):
    t=time.perf_counter(); act(); tb=None
    while a.poll() is None and time.perf_counter()-t<15:
        if tb is None and not browsers(): tb=time.perf_counter()-t
        time.sleep(.02)
    r=round(time.perf_counter()-t,2),(None if tb is None else round(tb,2)); subprocess.run(['taskkill','/t','/f','/im','Toieba.exe'],capture_output=True); until(lambda:not browsers(),10); return r
def ev(): n=w32.OpenEventW(2,False,'Toieba.Quit'); w32.SetEvent(n); w32.CloseHandle(n)
OLD,NEW='site\\monooki\\toieba-windows\\Toieba.exe','dist\\Toieba.exe'
for name,exe in (('1.3.1',OLD),('new',NEW)):
    for live in (False,True):
        for how in ('event','page','settings'):
            for i in range(2):
                try:
                    a=start2(exe,live,('--settings',) if how=='settings' else ())
                    if how=='page':
                        hot(); until(lambda:wins(a.pid),3); Z(.7); burst('quit'); Z(.8); im=__import__('PIL.ImageGrab').ImageGrab.grab(); im.save(f'out/{name}-{live}-{i}.png') if i==0 else None
                        r=timed(a,lambda:key('enter'))
                    else: r=timed(a,ev)
                    P(name,'公開サイト' if live else '手元',how,'終了まで',r[0],'ブラウザが消えるまで',r[1])
                except Exception:
                    import traceback; P(traceback.format_exc()); subprocess.run(['taskkill','/t','/f','/im','Toieba.exe'],capture_output=True)

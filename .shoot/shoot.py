import sys,os,subprocess,time,json,zipfile,io,shutil,urllib.request,math; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
from win import *
from PIL import Image,ImageChops,ImageGrab
import websocket
os.makedirs('out',exist_ok=True); log=open(f'out/log-{sys.argv[2]}.txt','w',encoding='utf8')
def P(*a): s=' '.join(map(str,a)); print(s,flush=True); log.write(s+'\n'); log.flush()
setmode(1920,1080); scale(175); time.sleep(2); smooth(); P('screen',size(),scale(),'anim',anim())
exe=os.path.abspath(sys.argv[1]); prof=os.path.join(os.environ['LOCALAPPDATA'],'Toieba')
desk=subprocess.Popen([sys.executable,D+'/desk.py'],stdin=subprocess.PIPE,stdout=open('out/desk.txt','w'),stderr=subprocess.STDOUT,text=True,encoding='utf8')
def tell(*a): desk.stdin.write('\t'.join(map(str,a))+'\n'); desk.stdin.flush()
time.sleep(3); workarea()
env=dict(os.environ,WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS='--remote-debugging-port=9333 --remote-allow-origins=*',DOTNET_STARTUP_HOOKS=os.path.abspath('hook/hook.dll'))
class App:
    def __init__(s,seed={}):
        subprocess.run(['taskkill','/t','/f','/im','Toieba.exe'],capture_output=True); time.sleep(1); shutil.rmtree(prof,ignore_errors=True)
        s.p=subprocess.Popen([exe,'--url','https://super-hiko14.com/monooki/toieba/','--hotkey','Alt+Space'],env=env); s.ws=None
        def con():
            try:
                l=[x for x in json.load(urllib.request.urlopen('http://127.0.0.1:9333/json',timeout=1)) if x['type']=='page' and 'toieba' in x['url']]; return l and l[0]['webSocketDebuggerUrl']
            except OSError: return None
        u_=until(con,30)
        if not u_:
            P('alive',s.p.poll()); q=subprocess.run(['powershell','-c',"Get-CimInstance Win32_Process -Filter \"name='msedgewebview2.exe'\" | select -First 1 -Expand CommandLine; netstat -ano | findstr 9333; Get-WinEvent -LogName Application -MaxEvents 6 | select -Expand Message"],capture_output=True); P(q.stdout.decode('utf8','replace')[:3000])
        s.ws=websocket.create_connection(u_,suppress_origin=True); s.n=0; time.sleep(1)
        st={'settings':dict(lang='ja',theme='light',motion='on'),**seed}
        s.js('for(const [k,v] of Object.entries(%s))localStorage.setItem("toieba:"+k,JSON.stringify(v));location.reload()'%json.dumps(st)); time.sleep(3)
        r=s.js('''(async()=>{let t='';for(const f of ['app.js','engine.js'])t+=await(await fetch(f)).text();const c=[...new Set(t)].filter(x=>x>' ').join('');let n=0;
          for(const w of [400,500,600,700,900])for(const f of ['Zen Kaku Gothic Antique','Josefin Sans'])n+=(await document.fonts.load(w+' 20px "'+f+'"',c+'牛乳図書館返本集中洗濯麺予約歯医者彩')).length;await document.fonts.ready;return n+' '+document.documentElement.lang+' '+navigator.language})()'''); P('page',r)
        time.sleep(1.2); s.h=None
    def js(s,e):
        s.n+=1; s.ws.send(json.dumps(dict(id=s.n,method='Runtime.evaluate',params=dict(expression=e,awaitPromise=True,returnByValue=True))))
        while True:
            m=json.loads(s.ws.recv())
            if m.get('id')==s.n:
                r=m.get('result',{}); 
                if 'exceptionDetails' in r: P('JS',r['exceptionDetails'].get('exception',{}).get('description'))
                return r.get('result',{}).get('value')
    def at(s,sel,fx=.5,fy=.5):
        q=s.js('(()=>{const e=document.querySelector(%s);if(!e)return null;const r=e.getBoundingClientRect();return [r.x+r.width*%f,r.y+r.height*%f]})()'%(json.dumps(sel),fx,fy))
        if not q: P('NO',sel); return None
        r=rect(wins(s.p.pid)[0]); return r[0]+q[0]*1.75,r[1]+q[1]*1.75
CAP=960; pos=[5,1070]
def cap(ms,*k): tell("cap",ms,CAP,"|".join(k))
def hot(ms=900): cap(ms,'Alt','Space'); time.sleep(.12); key('alt','space')
def tap(*k,show=True,ms=650):
    if show: cap(ms,*[{'up':'↑','down':'↓'}.get(x,x.capitalize() if len(x)>1 else x.upper()) for x in k]); time.sleep(.08)
    key(*k)
def typ(s,d=.1):
    for c in s: char(c); time.sleep(d if c!=' ' else d*1.4)
def go(p,ms=420):
    if not p: return
    x0,y0=pos; t0=time.perf_counter()
    while True:
        k=min(1,(time.perf_counter()-t0)*1000/ms); e=k*k*(3-2*k); move(x0+(p[0]-x0)*e,y0+(p[1]-y0)*e)
        if k>=1: break
        time.sleep(.008)
    pos[:]=p
def press(p,ms=420,wait=.12): go(p,ms); time.sleep(wait); click()
def drag(a,b,ms=900):
    go(a); time.sleep(.1); u.mouse_event(2,0,0,0,0); time.sleep(.08); go(b,ms); time.sleep(.08); u.mouse_event(4,0,0,0,0)
def park(x=1700,y=1000): pos[:]=[x,y]; move(x,y)
Z=time.sleep
def film(name,fn,bottom=930,cursor=False,app=None):
    box=(280,146,1640,bottom); u.SetForegroundWindow(u.FindWindowW(None,'TSUKUE'))
    park(5,1070) if not cursor else park(1500,1040); Z(.6)
    with Rec(box,cursor) as R:
        Z(.35)
        try: fn(app)
        except Exception as e:
            import traceback; P('ERR',name,traceback.format_exc())
    P(name,R.info())
    prev=None; idx=[]
    with zipfile.ZipFile(f'out/{name}.zip','w',zipfile.ZIP_STORED) as z:
        for i in range(len(R.frames)):
            im=R.image(i).copy(); b=ImageChops.difference(im,prev).getbbox() if prev else (0,0)+im.size
            if not b: continue
            o=io.BytesIO(); im.crop(b).save(o,'PNG',optimize=False,compress_level=6); z.writestr(f'{i}.png',o.getvalue()); idx.append((round(R.frames[i][0],4),i,b[0],b[1])); prev=im
        z.writestr('index.json',json.dumps(dict(size=prev.size,end=R.t1,frames=idx)))
    R.frames=[]

# 「path=C:\フォルダ 言葉」を、本物の exe と本物の画面で通しで試す
import sys,os,subprocess,time,json,threading,http.server,urllib.parse,shutil,traceback; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
from win import *
import ctypes as C
from PIL import ImageGrab
os.makedirs('out',exist_ok=True); log=open('out/log-icon.txt','w',encoding='utf8'); bad=[]; Z=time.sleep
def P(*a): s=' '.join(map(str,a)); print(s,flush=True); log.write(s+'\n'); log.flush()
def T(n,c,x=''):
    P('ok' if c else 'NG',n,x)
    if not c: bad.append(n)
# ---- 見本のフォルダ
R='C:\\tt'
for p in ('My Docs\\レポート 7月.txt','My Docs\\sub\\deep\\レポート古い.txt','My Docs\\請求書_2026.pdf','Mya.txt','100%_x.txt','many\\a.log'):
    os.makedirs(os.path.dirname(R+'\\'+p),exist_ok=True); open(R+'\\'+p,'w').close()
# ---- 画面: new (新しい), old (公開中)。入力と候補の変化を知らせる印だけ足す
seen=[]
class H(http.server.SimpleHTTPRequestHandler):
    def __init__(s,*a): super().__init__(*a,directory='www')
    def do_GET(s):
        if s.path.startswith('/log'): q=urllib.parse.parse_qs(urllib.parse.urlparse(s.path).query,keep_blank_values=True); seen.append((time.perf_counter(),q['k'][0],json.loads(q['v'][0]),int(q['n'][0]))); s.send_response(204); s.end_headers(); return
        super().do_GET()
    def log_message(s,*a): pass
probe='''<script>localStorage.setItem("toieba:settings",JSON.stringify({lang:"ja",theme:"light",motion:"on"}));addEventListener("DOMContentLoaded",()=>{const $=s=>document.querySelector(s);let n=0;const L=(k,v)=>fetch("/log?n="+(++n)+"&k="+k+"&v="+encodeURIComponent(JSON.stringify(v)));
$("#q").addEventListener("input",()=>L("q",$("#q").value));const look=()=>L("ln",{q:$("#q").value,on:!$("#launch").hidden,names:[...document.querySelectorAll("#lnList .ln-item .ln-name")].map(x=>x.textContent),sub:($("#lnList .ln-sub")||{}).textContent||"",note:($("#lnList .ln-note,#lnList .hist-empty")||{}).textContent||"",ans:!$("#result").hidden,ic:[...document.querySelectorAll("#lnList img")].map(i=>i.naturalWidth+"x"+i.naturalHeight+"/"+Math.round(i.src.length/1366)+"KB")});
new MutationObserver(look).observe($("#launch"),{childList:true,subtree:true,attributes:true});chrome.webview.addEventListener("message",e=>{if(e.data.type=="hello")setTimeout(()=>L("ready",e.data.features),300)})})</script>'''
LOW='.ln-card{gap:16px;padding:4px 6px}.ln-card .ln-name{font-size:calc(23px*var(--fs))}.ln-card .art{padding:10px 8px;border-radius:calc(12px*var(--rad))}.ln-card .art svg{width:64px;height:56px}'
CSS=dict(old='',a='.ln-card .art.big img{width:76px;height:76px}',b=LOW+'.ln-card .art img{width:34px;height:34px;bottom:21px}',c=LOW+'.ln-card .art.big{width:80px;height:76px;padding:0}.ln-card .art.big svg{display:none}.ln-card .art.big img{width:56px;height:56px;bottom:auto;left:auto;position:static;transform:none}.ln-card .art:not(.big) img{width:32px;height:32px;bottom:21px}')
for v,src in (('a','.test/web'),('b','.test/web'),('c','.test/web'),('old','site/monooki/toieba')):
    d=f'www/{v}/monooki/toieba'; shutil.copytree('site/monooki/toieba',d)
    if v!='old': shutil.copytree(src,d,dirs_exist_ok=True)
    p=d+'/index.html'; h=open(p,encoding='utf8').read(); open(p,'w',encoding='utf8',newline='').write(h.replace('<meta charset="UTF-8">','<meta charset="UTF-8">'+probe,1).replace('</head>','<style>'+CSS[v]+'</style></head>',1))
threading.Thread(target=http.server.ThreadingHTTPServer(('127.0.0.1',8765),H).serve_forever,daemon=True).start()
def last(k): x=[s for s in list(seen) if s[1]==k]; return max(x,key=lambda s:s[3])[2] if x else None
def hot(): send([IN(1,IU(ki=KI(v,0,f,0,None))) for v,f in ((0x11,0),(0x12,0),(0x78,0),(0x78,2),(0x12,2),(0x11,2))])
def clear(): key('ctrl','a'); key('back'); Z(.15)
def put(s): clear(); burst(s); return until(lambda:last('q')==s,3)
def got(s,f,t=8): put(s); return bool(until(lambda:(l:=last('ln')) and l['q']==s and f(l),t)),last('ln')
def shot(a,n): Z(.5); ImageGrab.grab(bbox=rect(wins(a.pid)[0])).save(f'out/{n}.png')
def start(exe,page):
    seen.clear(); a=subprocess.Popen([exe,'--url',f'http://127.0.0.1:8765/{page}/monooki/toieba/','--hotkey','Ctrl+Alt+F9'])
    T('ページが読めた',until(lambda:last('ready'),60),last('ready')); Z(2); hot(); T('出た',until(lambda:wins(a.pid),5)); Z(.6); return a
def stop(a): subprocess.run(['taskkill','/t','/f','/pid',str(a.pid)],capture_output=True); Z(2)
def cpu(pid): return float(subprocess.run(['powershell','-c',f'(Get-Process -Id {pid}).CPU'],capture_output=True,text=True).stdout.strip() or 0)
u.SendMessageTimeoutW.argtypes=[W.HWND,W.UINT,C.c_size_t,C.c_size_t,W.UINT,W.UINT,C.c_void_p]
def lag(h,sec):   # 窓が返事をするまでの、いちばん長い待ち時間
    w=0; e=time.perf_counter()+sec; r=C.c_size_t()
    while time.perf_counter()<e: t=time.perf_counter(); u.SendMessageTimeoutW(h,0,0,0,0,5000,C.byref(r)); w=max(w,time.perf_counter()-t); Z(.005)
    return round(w*1000)
NEW,OLD='dist\\Toieba.exe','site\\monooki\\toieba-windows\\Toieba.exe'
anim(); setmode(1920,1080)
for pct in (100,150):
    P('倍率',pct,scale(pct)); Z(3); tidy()
    for v in ('old','a','b','c'):
        try:
            a=start(OLD if v=='old' else NEW,v)
            for q in ('chrome','notepad','visual','git','download'):
                t=time.perf_counter(); got(q,lambda l:l['names']); P(pct,v,q,round(time.perf_counter()-t,2),last('ln')); shot(a,f'icon-{pct}-{v}-{q}')
            stop(a)
        except Exception: P(traceback.format_exc()); subprocess.run(['taskkill','/t','/f','/im','Toieba.exe'],capture_output=True); Z(2)
# アプリ全部の絵の大きさ
try:
    a=start(NEW,'a'); d={}
    for q in 'abcdefghijklmnopqrstuvwxyz':
        put(q); Z(.9); l=last('ln')
        for n,i in zip(l['names'],l['ic']): d[n]=i
    P('絵の大きさ',d); stop(a)
except Exception: P(traceback.format_exc())

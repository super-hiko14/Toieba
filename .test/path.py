# 「path=C:\フォルダ 言葉」を、本物の exe と本物の画面で通しで試す
import sys,os,subprocess,time,json,threading,http.server,urllib.parse,shutil,traceback; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
from win import *
import ctypes as C
from PIL import ImageGrab
os.makedirs('out',exist_ok=True); log=open('out/log-path.txt','w',encoding='utf8'); bad=[]; Z=time.sleep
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
$("#q").addEventListener("input",()=>L("q",$("#q").value));const look=()=>L("ln",{q:$("#q").value,on:!$("#launch").hidden,names:[...document.querySelectorAll("#lnList .ln-item .ln-name")].map(x=>x.textContent),sub:($("#lnList .ln-sub")||{}).textContent||"",note:($("#lnList .ln-note,#lnList .hist-empty")||{}).textContent||"",ans:!$("#result").hidden});
new MutationObserver(look).observe($("#launch"),{childList:true,subtree:true,attributes:true});chrome.webview.addEventListener("message",e=>{if(e.data.type=="hello")setTimeout(()=>L("ready",e.data.features),300)})})</script>'''
for v,src in (('new','.test/web'),('old','site/monooki/toieba')):
    d=f'www/{v}/monooki/toieba'; shutil.copytree('site/monooki/toieba',d)
    if v=='new': shutil.copytree(src,d,dirs_exist_ok=True)
    p=d+'/index.html'; h=open(p,encoding='utf8').read(); open(p,'w',encoding='utf8',newline='').write(h.replace('<meta charset="UTF-8">','<meta charset="UTF-8">'+probe,1))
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
def main():
    a=start(NEW,'new')
    t=time.perf_counter(); got('f zzz',lambda l:l['note']!=''); P('起動後の最初の検索 (f)',round(time.perf_counter()-t,2)); t=time.perf_counter(); got('path=C:\\tt zzz',lambda l:l['note']=='見つかりませんでした'); P('次の path=',round(time.perf_counter()-t,2))
    for n,q,f in (('言葉','path=C:\\tt\\My Docs れぽ',lambda l:l['names']==['レポート 7月.txt','レポート古い.txt']),('フォルダだけ','path=C:\\tt\\My Docs',lambda l:l['names'][:1]==['My Docs'] and len(l['names'])==4),
        ('途中まで','path=C:\\tt\\My',lambda l:l['names']==['My Docs','Mya.txt']),('種類','path=C:\\tt *.txt',lambda l:len(l['names'])==4),('引用符','path="C:\\tt\\My Docs" 2026',lambda l:l['names']==['請求書_2026.pdf']),
        ('言葉を\\のあとに','path=C:\\tt\\古い',lambda l:l['names']==['レポート古い.txt']),('ない場所','path=C:\\nai\\x',lambda l:'見つかりませんでした' in l['note']),('つながらない','path=\\\\192.0.2.1\\x\\y z',lambda l:'つながりませんでした' in l['note']),
        ('場所なし','path=',lambda l:len(l['names'])>4),('全角','path＝Ｃ：￥tt　100%',lambda l:l['names']==['100%_x.txt'])):
        t=time.perf_counter(); c,l=got(q,f); T(n,c,(round(time.perf_counter()-t,2),l)); shot(a,f'new-{len(bad)}-{n}'.replace('\\',''))
    # → で中へ
    got('path=C:\\tt\\My',lambda l:l['names']==['My Docs','Mya.txt']); send([IN(1,IU(ki=KI(0x27,0,f,0,None))) for f in (1,3)]); T('→',until(lambda:(l:=last('ln')) and l['q']=='path=C:\\tt\\My Docs\\' and len(l['names'])==4,4),last('ln'))
    # とても大きい所: 固まらないか、打ち直しがすぐ効くか
    h=wins(a.pid)[0]; put('path=C:\\ zzqqxx'); w=lag(h,3); T('探している間も固まらない',w<150,f'{w}ms'); P(last('ln'))
    t=time.perf_counter(); c,l=got('path=C:\\tt 100%',lambda l:l['names']==['100%_x.txt']); T('打ち直すとすぐ次が出る',c and time.perf_counter()-t<1.5,round(time.perf_counter()-t,2)); Z(.5); c0=cpu(a.pid); Z(2); c1=cpu(a.pid); T('前の検索は止まっている',c1-c0<.3,round(c1-c0,2))
    clear(); w0=time.perf_counter(); th=[0]; x=threading.Thread(target=lambda:th.__setitem__(0,lag(h,4))); x.start()
    s='path=C:\\ abcdefghijkl'
    for i,ch in enumerate(s): burst(ch); Z(.08)
    x.join(); T('1文字ずつ打っても落ちない・固まらない',last('q')==s and th[0]<150,(last('q'),f'{th[0]}ms'))
    c0=cpu(a.pid); hot(); Z(.5); c1=cpu(a.pid); Z(2); c2=cpu(a.pid); T('しまうと止まる',c2-c1<.3,round(c2-c1,2)); hot(); T('出すとまた探す',until(lambda:(l:=last('ln')) and '探して' in l['note'],5),last('ln'))
    t=time.perf_counter(); c,l=got('path=C:\\ notepad.exe',lambda l:(l['names'] or l['note']) and '探して' not in l['note'],70); P('C:\\ 全体',round(time.perf_counter()-t,1),l)
    t=time.perf_counter(); c,l=got('path=C:\\Users .md',lambda l:(l['names'] or l['note']) and '探して' not in l['note'],70); P('C:\\Users',round(time.perf_counter()-t,1),l)
    # 今ある動き
    for q in ('f レポート','notepad','C:\\tt\\','100+20'): put(q); Z(1.5); P('new',q,last('ln'))
    for q in ('chrome','wifi','downloads'): got(q,lambda l:l['names']); Z(.5); shot(a,'size-'+q)
    # Enter で開く
    got('path=C:\\tt\\My Docs 7月',lambda l:len(l['names'])==1); key('enter'); T('Enter で開いてしまう',until(lambda:not wins(a.pid),4)); T('開いた',until(lambda:'notepad' in subprocess.run(['tasklist'],capture_output=True,text=True).stdout.lower(),8)); stop(a)
def mix(name,exe,page):
    P('=====',name); a=start(exe,page); put('path=C:\\tt 100%'); Z(2); l=last('ln'); T(name+' いつもの答えのまま',l and l['ans'] and '100%_x.txt' not in l['names'],l); shot(a,name)
    for q in ('f レポート','notepad','C:\\tt\\','100+20'): put(q); Z(1.5); P(name,q,last('ln'))
    got('chrome',lambda l:l['names']); Z(.5); shot(a,name+'-chrome')
    stop(a)

# ---- 索引への聞き方 (本体の SQL と同じ形) が通るか
doc=os.path.join(os.environ['USERPROFILE'],'Documents',"tt's フォルダ"); os.makedirs(doc+'\\sub',exist_ok=True); open(doc+'\\索引レポート_100%.txt','w').close(); open(doc+'\\sub\\zz.pdf','w').close()
def index():
    out=''
    for name,pat in (('言葉','%レポート%'),('記号','%[_]100[%]%'),('種類','%.pdf'),('ない','%qqq%')):
        sql="SELECT TOP 150 System.ItemUrl, System.ItemType, System.DateModified FROM SystemIndex WHERE SCOPE='file:"+doc.replace('\\','/').replace("'","''")+"' AND System.FileName LIKE '"+pat+"' ORDER BY System.DateModified DESC"
        open('q.ps1','w',encoding='utf-8-sig').write('[Console]::OutputEncoding=[Text.Encoding]::UTF8;$c=New-Object System.Data.OleDb.OleDbConnection("Provider=Search.CollatorDSO;Extended Properties=\'Application=Windows\';");$c.Open();$m=$c.CreateCommand();$m.CommandText=@\'\n'+sql+'\n\'@;$r=$m.ExecuteReader();while($r.Read()){"ROW "+$r.GetValue(0)};"END"')
        o=subprocess.run(['powershell','-ExecutionPolicy','Bypass','-File','q.ps1'],capture_output=True); out+=name+': '+(o.stdout.decode('utf8','replace')+o.stderr.decode('utf8','replace')[:300]).replace('\r\n',' / ')+'\n'
    return out
def indexed():
    e=time.time()+60; o=''
    while time.time()<e:
        o=index()
        if 'ROW' in o: break
        Z(5)
    P('索引',o); T('索引への聞き方が通る',o.count('END')==4); P('索引に入っていた','ROW' in o)
anim(); workarea(); tidy(); indexed()
def trial():   # 本人に渡す形のまま開く
    P('===== お試し'); d=os.path.abspath("お試し (1)"); shutil.copytree('.test/pc',d); shutil.copytree('www/new/monooki/toieba',d+'\\web'); shutil.copytree('.test/web',d+'\\web',dirs_exist_ok=True)
    shutil.copy('site/monooki/toieba/index.html',d+'\\web\\index.html'); shutil.copy(NEW,d+'\\Toieba.exe')
    a=subprocess.Popen(['cmd','/c',d+'\\ためす.bat'],env={**os.environ,'TOIEBA_TEST':'1'},stdout=open('out/log-trial.txt','wb'),stderr=subprocess.STDOUT)
    pid=lambda:(x:=subprocess.run(['powershell','-c','(Get-Process Toieba -ErrorAction SilentlyContinue).Id'],capture_output=True,text=True).stdout.strip()) and int(x.split()[0])
    p=until(pid,30); T('お試しが開いた',p and until(lambda:wins(p),20)); Z(6); clear(); burst('path=C:\\tt\\My Docs 7月'); Z(3); ImageGrab.grab(bbox=rect(wins(p)[0])).save('out/trial.png')
    b=subprocess.run(['cmd','/c',d+'\\ためす.bat'],env={**os.environ,'TOIEBA_TEST':'1'},capture_output=True,timeout=30); T('二重に開かない',b.returncode==1,b.returncode)
    n=w32.OpenEventW(2,False,'Toieba.Quit'); w32.SetEvent(n); T('終了すると全部終わる',until(lambda:a.poll() is not None,15),a.poll())
w32.OpenEventW.restype=C.c_void_p; w32.SetEvent.argtypes=[C.c_void_p]
for f in (main,lambda:mix('old-exe',OLD,'new'),lambda:mix('old-page',NEW,'old'),trial):
    try: f()
    except Exception: P(traceback.format_exc()); bad.append('例外'); subprocess.run(['taskkill','/t','/f','/im','Toieba.exe'],capture_output=True); Z(2)
P('NG',len(bad),bad)

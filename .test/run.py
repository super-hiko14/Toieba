import ctypes as C,ctypes.wintypes as W,os,shutil,subprocess,sys,threading,time,http.server,json,urllib.parse,functools
from PIL import ImageGrab
u=C.windll.user32;u.SetProcessDPIAware();os.makedirs('out',exist_ok=True)
log=open('out/log.txt','w',encoding='utf8')
def P(*a):
    s=' '.join(str(x) for x in a);print(s,flush=True);log.write(s+'\n');log.flush()
bad=[]
def T(n,c,x=''):
    P('ok' if c else 'NG',n,x)
    if not c:bad.append(n)
# ---- ページ: on/off (新しい連絡あり), old (今公開中のまま)
src='site/monooki/toieba';seen=[]
for v in('on','off','old'):
    d='www/'+v+'/monooki/toieba';shutil.copytree(src,d)
    p=d+'/app.js';s=open(p,encoding='utf8').read()
    if v!='old':
        a="dark: root.dataset.theme === 'dark' });";assert s.count(a)==1;s=s.replace(a,"dark: root.dataset.theme === 'dark', motion: motionOn() });");open(p,'w',encoding='utf8',newline='').write(s)
    p=d+'/index.html';s=open(p,encoding='utf8').read()
    m='off' if v=='off' else 'on'
    s=s.replace('<meta charset="UTF-8">','<meta charset="UTF-8"><script>localStorage.setItem("toieba:settings",JSON.stringify({lang:"ja",theme:"light",motion:"%s"}));addEventListener("DOMContentLoaded",()=>{const q=document.querySelector("#q");const L=(k,v)=>fetch("/log?n="+(window.__n=(window.__n||0)+1)+"&k="+k+"&v="+encodeURIComponent(v));q.addEventListener("input",()=>L("q",q.value));document.addEventListener("visibilitychange",()=>L("vis",document.visibilityState));L("ready","%s")});</script>'%(m,v))
    open(p,'w',encoding='utf8',newline='').write(s)
class H(http.server.SimpleHTTPRequestHandler):
    def __init__(s,*a):super().__init__(*a,directory='www')
    def do_GET(s):
        if s.path.startswith('/log'):
            q=urllib.parse.parse_qs(urllib.parse.urlparse(s.path).query,keep_blank_values=True);seen.append((time.perf_counter(),q['k'][0],q['v'][0],int(q['n'][0])));s.send_response(204);s.end_headers();return
        super().do_GET()
    def log_message(s,*a):pass
srv=http.server.ThreadingHTTPServer(('127.0.0.1',8765),H);threading.Thread(target=srv.serve_forever,daemon=True).start()
# ---- 道具
class KI(C.Structure):_fields_=[('vk',W.WORD),('sc',W.WORD),('fl',W.DWORD),('t',W.DWORD),('x',C.c_void_p)]
class IU(C.Union):_fields_=[('ki',KI),('pad',C.c_byte*32)]
class IN(C.Structure):_fields_=[('type',W.DWORD),('u',IU)]
def key(*vks):
    a=[]
    for v in vks:a.append(IN(1,IU(ki=KI(v,0,0,0,None))))
    for v in reversed(vks):a.append(IN(1,IU(ki=KI(v,0,2,0,None))))
    n=u.SendInput(len(a),(IN*len(a))(*a),C.sizeof(IN))
    if n!=len(a):P('SendInput',n,C.GetLastError())
def text(s):
    for c in s:key({'+':0x6B}.get(c,ord(c.upper())))
HOT=(0x11,0x12,0x78)   # Ctrl+Alt+F9
EP=C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
def wins(pid,visible=True):
    o=[]
    def f(h,_):
        p=W.DWORD();u.GetWindowThreadProcessId(h,C.byref(p))
        if p.value==pid and (u.IsWindowVisible(h) or not visible):
            r=W.RECT();u.GetWindowRect(h,C.byref(r));b=C.create_unicode_buffer(99);u.GetWindowTextW(h,b,99)
            o.append((h,b.value,(r.left,r.top,r.right,r.bottom),u.GetWindowLongW(h,-20)&0xffffffff))
        return True
    u.EnumWindows(EP(f),0);return o
big=lambda pid:[w for w in wins(pid) if w[2][2]-w[2][0]>300]
def fg():
    h=u.GetForegroundWindow();b=C.create_unicode_buffer(99);u.GetWindowTextW(h,b,99);return b.value
def alpha(h):
    a=C.c_ubyte();k=W.DWORD();f=W.DWORD();return a.value if u.GetLayeredWindowAttributes(h,C.byref(k),C.byref(a),C.byref(f)) else None
def until(f,t=5):
    e=time.perf_counter()+t
    while time.perf_counter()<e:
        r=f()
        if r:return r
        time.sleep(.005)
def film(name,act,ms=420,box=None):
    o=[];t0=time.perf_counter();act()
    while (time.perf_counter()-t0)*1000<ms:
        t=(time.perf_counter()-t0)*1000;im=ImageGrab.grab(bbox=box);o.append((round(t),im))
    for i,(t,im) in enumerate(o[:16]):im.save(f'out/{name}-{i:02d}-{t:03d}ms.png')
    # 画面中央 (窓の帯) の明るさの移り変わり
    P(name,[(t,im.getpixel(PX)) for t,im in o]);return o
val=C.c_int(1);u.SystemParametersInfoW(0x1043,0,C.c_void_p(1),2)   # Windows の「アニメーション効果」をオンに
an=C.c_int();u.SystemParametersInfoW(0x1042,0,C.byref(an),0);P('animations',an.value,'remote',u.GetSystemMetrics(0x1000),'screen',u.GetSystemMetrics(0),u.GetSystemMetrics(1),sys.getwindowsversion())
other=subprocess.Popen([sys.executable,'.test/other.py',os.path.abspath('other.txt')]);time.sleep(2)
SW,SH=u.GetSystemMetrics(0),u.GetSystemMetrics(1);PX=(SW//2+150,int(SH*.2)+20)
got=lambda:open('other.txt').read()
def last(k):
    x=sorted((n,v) for _,q,v,n in list(seen) if q==k);return x[-1][1] if x else None
def session(name,exe,page,motion):
    P('=====',name);seen.clear()
    p=subprocess.Popen([exe,'--url',f'http://127.0.0.1:8765/{page}/monooki/toieba/','--hotkey','Ctrl+Alt+F9']);
    T(name+' ページが読めた',until(lambda:last('ready'),60));time.sleep(3)
    u.SetForegroundWindow(u.FindWindowW(None,'OTHERAPP'));time.sleep(.5);P('fg',fg())
    # 1) 出る
    f=film(name+'-show',lambda:key(*HOT),900);c0=f[0][1].getpixel(PX);P('最初に見えるまで',next((t for t,im in f if im.getpixel(PX)!=c0),None),'すっかり出るまで',next((t for t,im in f if im.getpixel(PX)==f[-1][1].getpixel(PX)),None));T(name+' 出た',len(big(p.pid))==1 and fg()=='トイエバ',(big(p.pid),fg()))
    mid=[t for t,im in f if im.getpixel(PX) not in(f[0][1].getpixel(PX),f[-1][1].getpixel(PX))];T(name+(' 途中の濃さがある' if motion else ' 途中の濃さがない'),bool(mid)==motion,mid)
    h=big(p.pid)[0][0];T(name+' 透かしの印が残らない',not u.GetWindowLongW(h,-20)&0x80000)
    # 2) 打つ → 高さ
    text('1+2');until(lambda:last('q')=='1+2',2);time.sleep(.8);T(name+' 打てた',last('q')=='1+2',last('q'));T(name+' 伸びた',big(p.pid)[0][2][3]-big(p.pid)[0][2][1]>120,big(p.pid)[0][2]);ImageGrab.grab().save(f'out/{name}-typed.png')
    # 3) 消える (呼び出しキー)。すぐ次のアプリへ打てるか
    n=len(got());f=film(name+'-hide',lambda:(key(*HOT)));T(name+' 消えた',not big(p.pid),big(p.pid));T(name+' 元のアプリへ戻った',fg()=='OTHERAPP',fg())
    mid=[t for t,im in f if im.getpixel(PX) not in(f[0][1].getpixel(PX),f[-1][1].getpixel(PX))];P('hide mid',mid)
    key(*HOT);until(lambda:big(p.pid));time.sleep(.5);key(*HOT);t0=time.perf_counter();until(lambda:fg()=='OTHERAPP',1);dt=(time.perf_counter()-t0)*1000;text('z');time.sleep(.3);T(name+' 消えてすぐ打てる',len(got())==n+1,(round(dt),'ms',got()))
    # 4) 出してすぐ打つ: 間をあけずに
    lat=[]
    for i in range(6):
        time.sleep(.4);seen.clear();t0=time.perf_counter();key(*HOT);until(lambda:fg()=='トイエバ',2);t1=time.perf_counter();text('7');r=until(lambda:[x for x in seen if x[1]=='q'],2);lat.append((round((t1-t0)*1000),round((r[0][0]-t0)*1000) if r else None,r and r[0][2]));time.sleep(.35);key(*HOT)
    T(name+' 出してすぐ打てる',all(x[2] and x[2].endswith('7') for x in lat),lat)
    time.sleep(.5);f=film(name+'-show2',lambda:key(*HOT),500);c0=f[0][1].getpixel(PX);P('2回目: 最初に見えるまで',next((t for t,im in f if im.getpixel(PX)!=c0),None),'すっかり出るまで',next((t for t,im in f if im.getpixel(PX)==f[-1][1].getpixel(PX)),None));key(*HOT)
    # 5) 連打しても、おかしな状態で止まらない
    time.sleep(.5)
    for d in(.03,.06,.09,.12,.02,.15,.05,.2,.08,.01):key(*HOT);time.sleep(d)
    time.sleep(1);b=big(p.pid)
    if not b:key(*HOT);time.sleep(.6);b=big(p.pid)
    T(name+' 連打のあと',len(b)==1 and not b[0][3]&0x80000 and fg()=='トイエバ',(b,fg()));ImageGrab.grab().save(f'out/{name}-after.png')
    # 6) よそを押したら引っこむ
    u.SetCursorPos(100,SH-140);u.mouse_event(2,0,0,0,0);u.mouse_event(4,0,0,0,0);time.sleep(.6);T(name+' よそを押すと引っこむ',not big(p.pid),big(p.pid))
    T(name+' 残像が残らない',len([w for w in wins(p.pid) if w[2][2]-w[2][0]>300])==0);T(name+' 動いている',p.poll() is None)
    P('mem',subprocess.run(['tasklist','/fi',f'PID eq {p.pid}','/fo','csv','/nh'],capture_output=True,text=True).stdout.strip())
    subprocess.run(['taskkill','/t','/f','/pid',str(p.pid)],capture_output=True);time.sleep(2)
new='dist\\Toieba.exe';old='site\\monooki\\toieba-windows\\Toieba.exe'
for a in(('v130-1',old,'on',False),('new-1',new,'on',True),('v130-2',old,'on',False),('new-2',new,'on',True),('new-off',new,'off',False),('new-3',new,'old',True)):
    try:session(*a)
    except Exception as e:
        import traceback;P(traceback.format_exc());bad.append(a[0]);subprocess.run(['taskkill','/f','/im','Toieba.exe'],capture_output=True)
other.kill();P('NG',len(bad),bad)

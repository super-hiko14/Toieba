# 撮影の道具: 画面の設定、キー入力、画面の取り込み (Windows だけで動く)
import ctypes as C, ctypes.wintypes as W, time, threading
u=C.windll.user32; g=C.windll.gdi32; w32=C.windll.kernel32
try: u.SetProcessDpiAwarenessContext(C.c_void_p(-4))
except Exception: u.SetProcessDPIAware()
C.windll.winmm.timeBeginPeriod(1)
u.GetDC.restype=W.HDC; g.CreateCompatibleDC.restype=W.HDC; g.CreateCompatibleDC.argtypes=[W.HDC]
g.CreateDIBSection.restype=W.HBITMAP; g.CreateDIBSection.argtypes=[W.HDC,C.c_void_p,W.UINT,C.POINTER(C.c_void_p),W.HANDLE,W.DWORD]
g.SelectObject.argtypes=[W.HDC,W.HGDIOBJ]; g.BitBlt.argtypes=[W.HDC,C.c_int,C.c_int,C.c_int,C.c_int,W.HDC,C.c_int,C.c_int,W.DWORD]
u.FindWindowW.restype=W.HWND; u.GetForegroundWindow.restype=W.HWND
# ---- 画面の大きさと表示倍率
class DEVMODE(C.Structure):
    _fields_=[('name',W.WCHAR*32),('spec',W.WORD),('drv',W.WORD),('size',W.WORD),('extra',W.WORD),('fields',W.DWORD),('x',W.LONG),('y',W.LONG),('orient',W.DWORD),('fixed',W.DWORD),
      ('color',W.SHORT),('duplex',W.SHORT),('yres',W.SHORT),('tt',W.SHORT),('collate',W.SHORT),('form',W.WCHAR*32),('logpix',W.WORD),('bpp',W.DWORD),('w',W.DWORD),('h',W.DWORD),('flags',W.DWORD),('hz',W.DWORD),('pad',W.DWORD*8)]
def modes():
    o=set(); i=0; d=DEVMODE(); d.size=C.sizeof(d)
    while u.EnumDisplaySettingsW(None,i,C.byref(d)): o.add((d.w,d.h,d.hz)); i+=1
    return sorted(o)
def setmode(w,h):
    d=DEVMODE(); d.size=C.sizeof(d); u.EnumDisplaySettingsW(None,-1,C.byref(d)); d.w,d.h=w,h; d.fields=0x80000|0x100000
    return u.ChangeDisplaySettingsW(C.byref(d),0)
class LUID(C.Structure): _fields_=[('lo',W.DWORD),('hi',W.LONG)]
class HDR(C.Structure): _fields_=[('type',C.c_int),('size',W.UINT),('adapter',LUID),('id',W.UINT)]
class DGET(C.Structure): _fields_=[('h',HDR),('min',C.c_int),('cur',C.c_int),('max',C.c_int)]
class DSET(C.Structure): _fields_=[('h',HDR),('rel',C.c_int)]
STEPS=[100,125,150,175,200,225,250,300,350,400,450,500]
def source():
    np,nm=W.UINT(),W.UINT(); u.GetDisplayConfigBufferSizes(2,C.byref(np),C.byref(nm))
    p=(C.c_byte*(72*np.value))(); m=(C.c_byte*(64*nm.value))()
    r=u.QueryDisplayConfig(2,C.byref(np),p,C.byref(nm),m,None)
    l=LUID.from_buffer_copy(p,0); return l,W.UINT.from_buffer_copy(p,8).value,r
def scale(pct=None):
    l,i,r=source(); d=DGET(HDR(-3,C.sizeof(DGET),l,i)); a=u.DisplayConfigGetDeviceInfo(C.byref(d))
    base=-d.min; info=dict(ret=(r,a),min=STEPS[0],cur=STEPS[base+d.cur] if a==0 else None,max=STEPS[min(base+d.max,11)] if a==0 else None,rec=STEPS[base] if a==0 else None)
    if pct:
        s=DSET(HDR(-4,C.sizeof(DSET),l,i),STEPS.index(pct)-base); info['set']=u.DisplayConfigSetDeviceInfo(C.byref(s))
    return info
def dpi(): return u.GetDpiForSystem(),C.windll.user32.GetDpiForWindow(u.GetDesktopWindow())
def size(): return u.GetSystemMetrics(0),u.GetSystemMetrics(1)
def smooth(kind=1): u.SystemParametersInfoW(0x200B,0,C.c_void_p(kind),3)   # 文字のにじみを灰色だけにする
def anim(): 
    v=C.c_int(1); u.SystemParametersInfoW(0x1043,0,C.c_void_p(1),2); a=C.c_int(); u.SystemParametersInfoW(0x1042,0,C.byref(a),0); return a.value
def workarea(full=True):
    r=W.RECT(0,0,*size()); return u.SystemParametersInfoW(0x2F,0,C.byref(r),2)
def tidy():   # タスクバーとほかの窓を片づける
    for c in ('Shell_TrayWnd','Shell_SecondaryTrayWnd'):
        h=u.FindWindowW(c,None)
        if h: u.ShowWindow(h,0)
    def f(h,_):
        b=C.create_unicode_buffer(99); u.GetClassNameW(h,b,99)
        if u.IsWindowVisible(h) and b.value in('CASCADIA_HOSTING_WINDOW_CLASS','ConsoleWindowClass','CabinetWClass'): u.ShowWindow(h,6)
        return True
    u.EnumWindows(EP(f),0)
    def k(h,_):   # 機械が起動したときに出す、関係のないお知らせなど
        b=C.create_unicode_buffer(99); u.GetWindowTextW(h,b,99); r=rect(h)
        if u.IsWindowVisible(h) and b.value and b.value not in('TSUKUE','トイエバ','おえかき','Program Manager') and r[2]-r[0]>80: u.ShowWindow(h,0)
        return True
    u.EnumWindows(EP(k),0)
# ---- キーとマウス
class KI(C.Structure):_fields_=[('vk',W.WORD),('sc',W.WORD),('fl',W.DWORD),('t',W.DWORD),('x',C.c_void_p)]
class IU(C.Union):_fields_=[('ki',KI),('pad',C.c_byte*32)]
class IN(C.Structure):_fields_=[('type',W.DWORD),('u',IU)]
def send(a): return u.SendInput(len(a),(IN*len(a))(*a),C.sizeof(IN))
VK=dict(ctrl=0x11,alt=0x12,shift=0x10,space=0x20,enter=0x0D,esc=0x1B,tab=9,up=0x26,down=0x28,back=8,delete=0x2E)
def key(*ks):
    v=[VK.get(k,ord(k.upper()) if len(k)==1 else 0) for k in ks]
    send([IN(1,IU(ki=KI(x,0,0,0,None))) for x in v]+[IN(1,IU(ki=KI(x,0,2,0,None))) for x in reversed(v)])
def char(c):
    for x in c.encode('utf-16-le')[::2] and [int.from_bytes(c.encode('utf-16-le')[i:i+2],'little') for i in range(0,len(c.encode('utf-16-le')),2)]:
        send([IN(1,IU(ki=KI(0,x,4,0,None))),IN(1,IU(ki=KI(0,x,6,0,None)))])
def burst(t):
    b=t.encode('utf-16-le'); a=[]
    for i in range(0,len(b),2): x=int.from_bytes(b[i:i+2],'little'); a+=[IN(1,IU(ki=KI(0,x,4,0,None))),IN(1,IU(ki=KI(0,x,6,0,None)))]
    send(a)
def move(x,y): u.SetCursorPos(int(x),int(y))
def click(): u.mouse_event(2,0,0,0,0); time.sleep(.06); u.mouse_event(4,0,0,0,0)
EP=C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
def rect(h): r=W.RECT(); u.GetWindowRect(h,C.byref(r)); return r.left,r.top,r.right,r.bottom
def wins(pid):
    o=[]
    def f(h,_):
        p=W.DWORD(); u.GetWindowThreadProcessId(h,C.byref(p))
        if p.value==pid and u.IsWindowVisible(h) and rect(h)[2]-rect(h)[0]>300: o.append(h)
        return True
    u.EnumWindows(EP(f),0); return o
def until(f,t=10):
    e=time.perf_counter()+t
    while time.perf_counter()<e:
        r=f()
        if r: return r
        time.sleep(.01)
# ---- 取り込み。変わった画面だけを時刻つきで残す
class BIH(C.Structure): _fields_=[('s',W.DWORD),('w',W.LONG),('h',W.LONG),('p',W.WORD),('b',W.WORD),('c',W.DWORD),('i',W.DWORD),('x',W.LONG),('y',W.LONG),('u',W.DWORD),('m',W.DWORD)]
class CI(C.Structure): _fields_=[('s',W.DWORD),('f',W.DWORD),('h',W.HANDLE),('x',W.LONG),('y',W.LONG)]
class II(C.Structure): _fields_=[('icon',W.BOOL),('hx',W.DWORD),('hy',W.DWORD),('m',W.HBITMAP),('c',W.HBITMAP)]
u.GetIconInfo.argtypes=[W.HANDLE,C.c_void_p]; u.DrawIconEx.argtypes=[W.HDC,C.c_int,C.c_int,W.HANDLE,C.c_int,C.c_int,W.UINT,W.HBRUSH,W.UINT]
class Rec:
    def __init__(s,box,cursor=False,where=lambda:None): s.box,s.cursor,s.where=box,cursor,where; s.rects=[]; s.frames=[]; s.n=0; s.stop=False
    def grab(s):
        x,y,X,Y=s.box; g.BitBlt(s.dc,0,0,X-x,Y-y,s.sdc,x,y,0x00CC0020)
        if s.cursor:
            c=CI(); c.s=C.sizeof(c); u.GetCursorInfo(C.byref(c))
            if c.f&1:
                if c.h not in s.hot:
                    i=II(); u.GetIconInfo(c.h,C.byref(i)); s.hot[c.h]=(i.hx,i.hy)
                hx,hy=s.hot[c.h]; u.DrawIconEx(s.dc,c.x-x-hx,c.y-y-hy,c.h,0,0,0,None,3)
        g.GdiFlush(); return C.string_at(s.bits,s.len)
    def run(s):
        s.hot={}; x,y,X,Y=s.box; s.sdc=u.GetDC(None); s.dc=g.CreateCompatibleDC(s.sdc); b=BIH(40,X-x,-(Y-y),1,32,0,0,0,0,0,0); s.bits=C.c_void_p()
        s.len=(X-x)*(Y-y)*4; bm=g.CreateDIBSection(s.dc,C.byref(b),0,C.byref(s.bits),None,0); g.SelectObject(s.dc,bm); last=None
        s.t0=time.perf_counter()
        while not s.stop:
            t=time.perf_counter(); f=s.grab(); s.n+=1
            if f!=last: s.frames.append((t-s.t0,f)); s.rects.append(s.where()); last=f
            d=.0085-(time.perf_counter()-t)
            if d>0: time.sleep(d)
        s.t1=time.perf_counter()-s.t0
    def __enter__(s): s.th=threading.Thread(target=s.run); s.th.start(); time.sleep(.15); return s
    def __exit__(s,*a): s.stop=True; s.th.join()
    def info(s): return dict(frames=len(s.frames),grabs=s.n,sec=round(s.t1,2),grab_ms=round(s.t1/s.n*1000,1))
    def image(s,i):
        from PIL import Image
        x,y,X,Y=s.box; return Image.frombuffer('RGB',(X-x,Y-y),s.frames[i][1],'raw','BGRX',0,1)

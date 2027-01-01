# 設定画面を本物の Windows で: 絵・操作・開く速さ・メモリ・読み上げの名前
import os,sys,time,json,subprocess,shutil
D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
from win import *
from PIL import ImageGrab
out='out/windows'; os.makedirs(out,exist_ok=True); log=open(out+'/log.txt','w',encoding='utf8')
def P(*a): s=' '.join(map(str,a)); print(s,flush=True); log.write(s+'\n'); log.flush()
def ok(n,v): P('OK' if v else 'NG',n)
cfgp=os.path.join(os.environ['APPDATA'],'Toieba','settings.json')
cfg=lambda: json.load(open(cfgp,encoding='utf-8-sig'))
env=dict(os.environ,DOTNET_STARTUP_HOOKS=os.path.abspath('hook/hook.dll'))
def title(h): b=C.create_unicode_buffer(99); u.GetWindowTextW(h,b,99); return b.value
def find(t):
    o=[]
    def f(h,_):
        if u.IsWindowVisible(h) and t in title(h) and rect(h)[2]-rect(h)[0]>300: o.append(h)
        return True
    u.EnumWindows(EP(f),0); return o[0] if o else None
def kill(): subprocess.run(['taskkill','/t','/f','/im','Toieba.exe'],capture_output=True); time.sleep(.8)
def theme(light): subprocess.run(['reg','add',r'HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize','/v','AppsUseLightTheme','/t','REG_DWORD','/d',str(int(light)),'/f'],capture_output=True)
def mem():
    r=subprocess.run(['powershell','-c',"$p=Get-CimInstance Win32_Process; $t=($p|? Name -eq 'Toieba.exe'); $ids=@($t.ProcessId); $w=$p|? {$_.Name -eq 'msedgewebview2.exe' -and $_.CommandLine -match 'Toieba'}; '{0:N0} MB app, {1:N0} MB webview x{2}' -f (($t|measure PrivatePageCount -Sum).Sum/1MB),(($w|measure PrivatePageCount -Sum).Sum/1MB),@($w).Count"],capture_output=True,text=True); return r.stdout.strip()
def start(exe,*a):
    t=time.perf_counter(); p=subprocess.Popen([exe,*a],env=env,stdout=subprocess.PIPE,stderr=subprocess.STDOUT); return p,t
def shot(h,n):
    move(5,5); time.sleep(.5); r=W.RECT(); C.windll.dwmapi.DwmGetWindowAttribute(h,9,C.byref(r),16); ImageGrab.grab((r.left,r.top,r.right,r.bottom)).save(f'{out}/{n}.png')
def at(h,x,y):
    s=u.GetDpiForWindow(h)/96; p=W.POINT(int(x*s),int(y*s)); u.ClientToScreen(h,C.byref(p)); move(p.x,p.y); time.sleep(.1); click(); time.sleep(.35)
setmode(1920,1080); time.sleep(1); smooth(); tidy()
new,old=os.path.abspath('dist/Toieba.exe'),os.path.abspath('old/Toieba.exe')
# ---- 速さとメモリ (前の版と比べる)
for name,exe,t in (('old',old,'トイエバの設定'),('new',new,'トイエバappの設定')):
    for k in range(3 if name=='new' else 0):
        kill(); p,t0=start(exe,'--settings'); h=until(lambda:(lambda w: w if w and not u.GetWindowLongW(w,-20)&0x80000 else None)(find(t)),25); dt=time.perf_counter()-t0
        P(name,'settings visible',round(dt,2),'s' if h else 'NOT FOUND'); time.sleep(3)
        if k==2: P(name,'mem with settings',mem())
P('size',os.path.getsize(old),os.path.getsize(new)); kill()
# ---- 絵
SC=100
for sc in (100,175):
    scale(sc); time.sleep(2); tidy()
    for dark in (0,1):
        theme(not dark); kill(); p,_=start(new,'--settings'); h=until(lambda:find('トイエバappの設定'),20)
        if not h: P('NG no window',sc,dark); P(p.stdout.read(2000) if p.poll() is not None else ''); continue
        time.sleep(4)
        for i in range(4): at(h,60,38+44*i); time.sleep(.5); shot(h,f's{sc}-{"dark" if dark else "light"}-{i}')
scale(100); theme(True); time.sleep(2); kill()
setmode(1280,720); time.sleep(1.5); start(new,'--settings'); h=until(lambda:find('トイエバappの設定'),20); time.sleep(3); at(h,60,82); time.sleep(.5); ImageGrab.grab().save(out+'/small.png'); P('small',rect(h)); setmode(1920,1080); time.sleep(1.5); kill()
# ---- 操作
os.path.exists(cfgp) and os.remove(cfgp); start(new,'--settings'); h=until(lambda:find('トイエバappの設定'),20); time.sleep(4)
at(h,400,60); key('ctrl','shift','k'); time.sleep(.6); ok('Ctrl+Shift+K に変わる',cfg()['hotkey']=='Ctrl+Shift+K'); shot(h,'key-changed')
at(h,400,60); key('a'); time.sleep(.3); shot(h,'key-plain'); key('esc'); time.sleep(.3); ok('Esc でやめても窓は残る',u.IsWindow(h) and u.IsWindowVisible(h))
at(h,400,60); key('alt','space'); time.sleep(.6); ok('Alt+Space も受け取れる',cfg()['hotkey']=='Alt+Space')
at(h,60,82); at(h,400,68); at(h,400,203); c=cfg(); ok('アプリ off / ファイル on',c['searchApps'] is False and c['searchFilesWhileTyping'] is True)
at(h,670,310); at(h,670,357); c=cfg(); ok('候補の数 8 / 3文字目から',(c['searchCount'],c['searchMinChars'])==(8,3))
at(h,655,403); key('ctrl','a'); burst('ふぁ'); key('enter'); time.sleep(.3); key('tab'); time.sleep(.2); shot(h,'focus'); ok('合図',cfg()['filePrefix']=='ふぁ'); shot(h,'after')
at(h,60,170); time.sleep(.5); at(h,400,148); ok('更新を知らせない',cfg()['checkUpdates'] is False)
at(h,60,38); at(h,400,192); time.sleep(1); f=u.GetForegroundWindow(); ok('見た目と言語で入力欄が出る',title(f)=='トイエバ'); shot(f,'look'); start(new,'--x') if False else None
u.SetForegroundWindow(h); time.sleep(.5); at(h,300,600)
# ---- 読み上げの名前 (UI オートメーション)
ps=r'''Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes; $h=[IntPtr]%d; $r=[Windows.Automation.AutomationElement]::FromHandle($h)
$r.FindAll('Descendants',[Windows.Automation.Condition]::TrueCondition)|%%{$c=$_.Current; if($c.IsKeyboardFocusable){$s=''; $p=$null; if($_.TryGetCurrentPattern([Windows.Automation.TogglePattern]::Pattern,[ref]$p)){$s=$p.Current.ToggleState}; "$($c.ControlType.ProgrammaticName) | $($c.Name) | $s"}}'''%h
at(h,60,82); r=subprocess.run(['powershell','-c','[Console]::OutputEncoding=[Text.Encoding]::UTF8;'+ps],capture_output=True); P('UIA\n'+r.stdout.decode('utf8','replace')+r.stderr.decode('utf8','replace')[:500])
key('esc'); time.sleep(.6); ok('Esc で閉じる',not find('トイエバappの設定'))
key('alt','space'); time.sleep(1); ok('閉じたあと Alt+Space で入力欄',bool([1 for h in [u.GetForegroundWindow()] if title(h)=='トイエバ']))
# ---- もう一度開いて、終わらせる
subprocess.run([new,'--quit-test'],env=env,timeout=10) if False else None
k32=C.windll.kernel32; e=k32.OpenEventW(2,False,'Toieba.Quit'); t=time.perf_counter(); k32.SetEvent(e); gone=until(lambda:'Toieba.exe' not in subprocess.run(['tasklist'],capture_output=True,text=True,errors='replace').stdout,10); ok('終わる '+str(round(time.perf_counter()-t,1))+'s',gone)

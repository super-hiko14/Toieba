# 設定画面を本物の Windows で: 絵・操作・開く速さ・メモリ・読み上げの名前
import os,sys,time,json,subprocess,shutil
D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
from win import *
from PIL import ImageGrab
out='out/one'; os.makedirs(out,exist_ok=True); log=open(out+'/log.txt','w',encoding='utf8')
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
    move(1900,900) if u.GetSystemMetrics(0)>1300 else move(5,700); time.sleep(.8); r=W.RECT(); C.windll.dwmapi.DwmGetWindowAttribute(h,9,C.byref(r),16); ImageGrab.grab((r.left,r.top,r.right,r.bottom)).save(f'{out}/{n}.png')
def at(h,x,y):
    s=u.GetDpiForWindow(h)/96; p=W.POINT(int(x*s),int(y*s)); u.ClientToScreen(h,C.byref(p)); move(p.x,p.y); time.sleep(.1); click(); time.sleep(.35)
setmode(1920,1080); time.sleep(1); smooth(); tidy()
new,old=os.path.abspath('dist/Toieba.exe'),os.path.abspath('old/Toieba.exe')


T='トイエバappの設定'
def opened(t=T):
    h=until(lambda:find(t),25); time.sleep(4); return h
P('modes',sorted({m[:2] for m in modes()})[-8:]); P('mode',setmode(2560,1600)); time.sleep(1.5); scale(150); time.sleep(2); P('size',size()); tidy()
def pic(h,n): u.SetWindowPos(h,0,300,20,0,0,5); time.sleep(6); shot(h,n)
for dark in (0,1):
    theme(not dark); kill(); start(new,'--settings'); h=opened()
    if not h: P('NG no window'); continue
    pic(h,'dark' if dark else 'light')
theme(True); kill(); start(old,'--settings'); h=opened('トイエバの設定'); P('old',h); time.sleep(4); h and pic(h,'v140'); kill()
setmode(1920,1080); time.sleep(1); scale(100); time.sleep(2); tidy()
os.path.exists(cfgp) and os.remove(cfgp); start(new,'--settings'); h=opened(); P('rect',rect(h))
def A(x,y): at(h,x,y)
A(200,322); A(515,369); A(480,409); c=cfg(); ok('ウェブ off・8個・2文字',(c['searchWeb'],c['searchCount'],c['searchMinChars'])==(False,8,2))
A(80,58); key('ctrl','shift','k'); time.sleep(.6); ok('Ctrl+Shift+K',cfg()['hotkey']=='Ctrl+Shift+K'); A(75,98); time.sleep(.4); ok('Alt+Space に戻す',cfg()['hotkey']=='Alt+Space')
A(80,58); key('esc'); time.sleep(.3); ok('Esc でやめても窓は残る',bool(u.IsWindowVisible(h)))
A(80,58); key('ctrl','shift','k'); time.sleep(.5); A(80,58); key('alt','space'); time.sleep(.6); ok('Alt+Space',cfg()['hotkey']=='Alt+Space')
A(448,449); key('ctrl','a'); burst('ふぁ'); key('enter'); time.sleep(.4); ok('合図',cfg()['filePrefix']=='ふぁ')
A(200,577); ok('知らせない',cfg()['checkUpdates'] is False); A(485,616); time.sleep(3); shot(h,'after')
ps=r"""Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes; $h=[IntPtr]%d; $r=[Windows.Automation.AutomationElement]::FromHandle($h)
$r.FindAll('Descendants',[Windows.Automation.Condition]::TrueCondition)|%%{$c=$_.Current; if($c.IsKeyboardFocusable){$s=''; $p=$null; if($_.TryGetCurrentPattern([Windows.Automation.TogglePattern]::Pattern,[ref]$p)){$s=$p.Current.ToggleState}; if($_.TryGetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern,[ref]$p)){$s=$p.Current.IsSelected}; "$($c.ControlType.ProgrammaticName) | $($c.Name) | $s"}}"""%h
r=subprocess.run(['powershell','-c','[Console]::OutputEncoding=[Text.Encoding]::UTF8;'+ps],capture_output=True); P('UIA\n'+r.stdout.decode('utf8','replace')+r.stderr.decode('utf8','replace')[:500])

A(200,704); time.sleep(1); f=u.GetForegroundWindow(); ok('見た目と言語で入力欄が出る '+title(f),title(f)=='トイエバ')
u.SetForegroundWindow(h); time.sleep(.5); key('esc'); time.sleep(.6); ok('Esc で閉じる',not find(T)); key('alt','space'); time.sleep(1); ok('Alt+Space で入力欄',title(u.GetForegroundWindow())=='トイエバ')
kill(); setmode(1280,720); time.sleep(1.5); start(new,'--settings'); h=opened(); ImageGrab.grab().save(out+'/small.png'); P('small',rect(h)); kill()

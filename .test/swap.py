# 設定画面を本物の Windows で: 絵・操作・開く速さ・メモリ・読み上げの名前
import os,sys,time,json,subprocess,shutil
D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
from win import *
from PIL import ImageGrab
out='out/swap'; os.makedirs(out,exist_ok=True); log=open(out+'/log.txt','w',encoding='utf8')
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



from ctypes import *
# 「トイエバ for Windows」1.4.0 が入っているパソコンで、新しい exe を開く
P('mode',setmode(1920,1080)); ins=os.path.join(os.environ['LOCALAPPDATA'],'Programs','Toieba'); menu=os.path.join(os.environ['APPDATA'],'Microsoft','Windows','Start Menu','Programs')
start(old); h=until(lambda:find('トイエバ セットアップ') or find('Toieba Setup'),25); time.sleep(1); P('old setup',title(h)); shot(h,'1old'); u.SetForegroundWindow(h); key('enter'); time.sleep(9)
def state():
    r=subprocess.run(['powershell','-c',"[Console]::OutputEncoding=[Text.Encoding]::UTF8; $i=(Get-Item '%s\\Toieba.exe').VersionInfo; $i.ProductName+' '+$i.ProductVersion; (Get-ItemProperty 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\Toieba').DisplayName; (Get-ItemProperty 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Run').Toieba"%ins],capture_output=True)
    P(r.stdout.decode('utf8','replace').strip().replace('\r\n',' / '),[f for f in os.listdir(menu) if 'トイエバ' in f or 'oieba' in f])
state(); ImageGrab.grab().save(out+'/2old.png'); key('enter'); time.sleep(1); key('esc'); time.sleep(1); kill()
# 文字の設定が日本語でない Windows では、1.4.0 はショートカットで止まる。日本語の Windows で入れたのと同じ形にする
open(menu+'\\トイエバ.lnk','wb').write(b'x')
for k,n,v in ((r'HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\Toieba','DisplayName','トイエバ'),(r'HKCU\Software\Microsoft\Windows\CurrentVersion\Run','Toieba','"'+ins+'\\Toieba.exe"')): subprocess.run(['reg','add',k,'/v',n,'/d',v,'/f'],capture_output=True)
os.makedirs(os.path.dirname(cfgp),exist_ok=True); start(ins+'\\Toieba.exe'); time.sleep(8); state()
c=cfg() if os.path.exists(cfgp) else {}; c['searchCount']=8; json.dump(c,open(cfgp,'w',encoding='utf8'))
start(new); h=until(lambda:find('トイエバapp セットアップ') or find('Toieba app Setup'),25); time.sleep(1.5); P('new setup',title(h)); shot(h,'3new'); u.SetForegroundWindow(h); key('enter'); time.sleep(10)
state(); ImageGrab.grab().save(out+'/4new.png'); P('count kept',cfg().get('searchCount'))
key('alt','space'); time.sleep(1); key('alt','space'); time.sleep(1.5); burst('12*34'); time.sleep(1.5); ImageGrab.grab().save(out+'/5calc.png'); key('ctrl','a'); burst('notepad'); time.sleep(2); ImageGrab.grab().save(out+'/6app.png')
key('ctrl','a'); burst('path=C:\\Windows\\'); time.sleep(2); ImageGrab.grab().save(out+'/7path.png')
P(mem()); P(subprocess.run(['tasklist','/fi','imagename eq Toieba.exe'],capture_output=True,text=True).stdout)
# アイコンの見え方: タスクバー、トレイ、スタートメニューのフォルダ、インストール先
subprocess.run(['powershell','-c',"Get-ChildItem 'HKCU:\\Control Panel\\NotifyIconSettings' -EA 0 | %{ Set-ItemProperty $_.PSPath IsPromoted 1 -Type DWord }; Stop-Process -Name explorer -Force"],capture_output=True); time.sleep(8)
for light in (1,0):
    subprocess.run(['reg','add',r'HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize','/v','SystemUsesLightTheme','/t','REG_DWORD','/d',str(light),'/f'],capture_output=True); theme(light)
    subprocess.run(['powershell','-c',"Stop-Process -Name explorer -Force"],capture_output=True); time.sleep(6)
    subprocess.Popen([ins+'\\Toieba.exe','--settings']); time.sleep(4)
    subprocess.Popen(['explorer',menu]); time.sleep(4)
    subprocess.run(['powershell','-c',"$w=(New-Object -ComObject Shell.Application).Windows(); foreach($x in $w){ $x.Document.CurrentViewMode=1; $x.Document.IconSize=96; $x.Left=900; $x.Top=60; $x.Width=900; $x.Height=700 }"],capture_output=True); time.sleep(2)
    ImageGrab.grab().save(out+('/a-light.png' if light else '/a-dark.png'))
# もう一度開くと「入れ直す」
start(new); h=until(lambda:find('セットアップ') or find(' Setup'),25); time.sleep(1.5); shot(h,'8again'); key('esc'); time.sleep(1)
subprocess.Popen([ins+'\\Toieba.exe','--uninstall']); time.sleep(3); ImageGrab.grab().save(out+'/9uninstall.png')

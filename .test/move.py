# 設定画面を本物の Windows で: 絵・操作・開く速さ・メモリ・読み上げの名前
import os,sys,time,json,subprocess,shutil
D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
from win import *
from PIL import ImageGrab
out='out/move'; os.makedirs(out,exist_ok=True); log=open(out+'/log.txt','w',encoding='utf8')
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
import winreg
P('mode',setmode(1920,1080)); L=os.environ['LOCALAPPDATA']; ins=L+'\\Programs\\Toieba'; exe=ins+'\\Toieba.exe'; menu=os.environ['APPDATA']+'\\Microsoft\\Windows\\Start Menu\\Programs'; pins=os.environ['APPDATA']+'\\Microsoft\\Internet Explorer\\Quick Launch\\User Pinned\\TaskBar'
def ps(s): r=subprocess.run(['powershell','-NoProfile','-c','[Console]::OutputEncoding=[Text.Encoding]::UTF8; '+s],capture_output=True); return (r.stdout+r.stderr).decode('utf8','replace').strip()
def full(n): time.sleep(.5); ImageGrab.grab().save(f'{out}/{n}.png')
def state(t):
    P('==',t); P(ps("$i=(Get-Item '%s').VersionInfo; $i.ProductName+' '+$i.FileVersion; $u=Get-ItemProperty 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\Toieba'; $u.DisplayName+' '+$u.DisplayVersion; 'run '+(Get-ItemProperty 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Run').Toieba"%exe).replace('\r\n',' / '))
    P('menu',[f for f in os.listdir(menu) if 'トイエバ' in f or 'oieba' in f],'pins',os.listdir(pins) if os.path.isdir(pins) else None); P('cfg',json.dumps(cfg(),ensure_ascii=False))
os.environ['WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS']='--lang=ja'
def front(h): u.SetForegroundWindow(h); time.sleep(.4)
# --- 1.4.0 を、日本語の Windows で入れたのと同じ形にする
start(old); h=until(lambda:find('トイエバ セットアップ'),25); time.sleep(1); front(h); key('enter'); time.sleep(5); key('enter'); time.sleep(1); key('esc'); time.sleep(1); kill()
P(ps("$s=(New-Object -ComObject WScript.Shell).CreateShortcut('%s\\t.lnk'); $s.TargetPath='%s'; $s.IconLocation='%s,0'; $s.WorkingDirectory='%s'; $s.Save()"%(menu,exe,exe,ins))); os.replace(menu+'\\t.lnk',menu+'\\トイエバ.lnk')
for k,n,v in ((r'HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\Toieba','DisplayName','トイエバ'),(r'HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\Toieba','DisplayVersion','1.4.0'),(r'HKCU\Software\Microsoft\Windows\CurrentVersion\Run','Toieba','"'+exe+'"')): subprocess.run(['reg','add',k,'/v',n,'/d',v,'/f'],capture_output=True)
# タスクバーとスタートにピン留め (会社のパソコンなどで使う、正式な置き方の設定で)
xml=os.path.abspath('layout.xml'); lnk=menu+'\\トイエバ.lnk'
open(xml,'w',encoding='utf8').write('<?xml version="1.0" encoding="utf-8"?><LayoutModificationTemplate xmlns="http://schemas.microsoft.com/Start/2014/LayoutModification" xmlns:defaultlayout="http://schemas.microsoft.com/Start/2014/FullDefaultLayout" xmlns:start="http://schemas.microsoft.com/Start/2014/StartLayout" xmlns:taskbar="http://schemas.microsoft.com/Start/2014/TaskbarLayout" Version="1"><CustomTaskbarLayoutCollection PinListPlacement="Replace"><defaultlayout:TaskbarLayout><taskbar:TaskbarPinList><taskbar:DesktopApp DesktopApplicationLinkPath="'+lnk+'" /></taskbar:TaskbarPinList></defaultlayout:TaskbarLayout></CustomTaskbarLayoutCollection></LayoutModificationTemplate>')
k=winreg.CreateKey(winreg.HKEY_LOCAL_MACHINE,r'SOFTWARE\Policies\Microsoft\Windows\Explorer'); winreg.SetValueEx(k,'StartLayoutFile',0,winreg.REG_EXPAND_SZ,xml); winreg.SetValueEx(k,'LockedStartLayout',0,winreg.REG_DWORD,1)
k=winreg.CreateKey(winreg.HKEY_LOCAL_MACHINE,r'SOFTWARE\Microsoft\PolicyManager\current\device\Start'); winreg.SetValueEx(k,'ConfigureStartPins',0,winreg.REG_SZ,json.dumps({'pinnedList':[{'desktopAppLink':'%APPDATA%\\Microsoft\\Windows\\Start Menu\\Programs\\トイエバ.lnk'}]},ensure_ascii=False))
ps('Stop-Process -Name explorer -Force'); time.sleep(12); tray=u.FindWindowW('Shell_TrayWnd',None); u.ShowWindow(tray,5); subprocess.run(['powershell','-c',"Get-ChildItem 'HKCU:\\Control Panel\\NotifyIconSettings' -EA 0 | %{ Set-ItemProperty $_.PSPath IsPromoted 1 -Type DWord }"])
# --- ふだんどおり使っている 1.4.0: ブックマークを 1 つ付けて、設定を変えておく
subprocess.Popen([exe]); time.sleep(9); key('alt','space'); time.sleep(2); burst('1280*1.1'); time.sleep(1.5); key('ctrl','s'); time.sleep(1); full('0before'); key('esc'); key('esc'); time.sleep(1); u.keybd_event(0x5B,0,0,0); u.keybd_event(0x5B,0,2,0); time.sleep(3); full('0start'); key('esc'); time.sleep(1)
c=cfg(); c['searchCount']=8; kill(); json.dump(c,open(cfgp,'w',encoding='utf8')); state('before'); before=cfg()
# 「おやすみモード」を切る (試験用の Windows は、はじめから入っている)
u.keybd_event(0x5B,0,0,0); key('n'); u.keybd_event(0x5B,0,2,0); time.sleep(3); full('0nc')
P('dnd',ps("Add-Type -A UIAutomationClient,UIAutomationTypes; $r=[Windows.Automation.AutomationElement]::RootElement; $all=$r.FindAll('Descendants',[Windows.Automation.Condition]::TrueCondition); foreach($e in $all){ $n=$e.Current.Name; if($n -match 'disturb|Notification'){ $n+' | '+$e.Current.ControlType.ProgrammaticName; $p=$null; if($n -match 'disturb' -and $e.TryGetCurrentPattern([Windows.Automation.TogglePattern]::Pattern,[ref]$p)){ 'was '+$p.Current.ToggleState; $p.Toggle(); 'now '+$p.Current.ToggleState } elseif($n -match 'disturb' -and $e.TryGetCurrentPattern([Windows.Automation.InvokePattern]::Pattern,[ref]$p)){ $p.Invoke(); 'invoked' } } }"))
time.sleep(1); full('0nc2'); key('esc'); time.sleep(1)
# --- お知らせ
subprocess.Popen([exe]); got=False
for i in range(14): time.sleep(2); full('1notice-%02d'%i)
# お知らせを押す (見えなければ、設定から自分で確認する)
subprocess.Popen([exe,'--settings']); time.sleep(1)
tr=[h for h in [find('トイエバ の設定') or find('トイエバの設定') or find('設定')] if h]; P('settings windows',[title(h) for h in tr])
if not tr: kill(); subprocess.Popen([exe,'--settings']); time.sleep(9); h=find('設定')
else: h=tr[0]
P('settings',title(h) if h else None); front(h); full('2settings')
x0,y0,x1,y1=rect(h); P('rect',rect(h)); move(0,0)
# 左下の文字が「更新を確認」/「今すぐ更新」。幅は少しずつ試す
def foot():
    a=rect(h); yield a[0]+160,a[3]-42
for n in ('3found','4downloading'):
    for X,Y in list(foot())[:1]: move(X,Y); time.sleep(.3); click()
    time.sleep(3 if n=='3found' else 8); full(n)
s=until(lambda:find('トイエバapp セットアップ'),15); P('setup by itself',bool(s))
if not s: start(new); s=until(lambda:find('トイエバapp セットアップ'),25)
time.sleep(1.5); front(s); shot(s,'5setup'); full('5setup-full'); key('enter'); time.sleep(4); full('6a'); time.sleep(5); full('6moved')
fg=u.GetForegroundWindow(); P('front window',title(fg)); shot(fg,'6moved-only'); full('6bar'); key('enter'); time.sleep(2); full('7box'); state('after')
c=cfg(); P('cfg same',{k:(before.get(k),c.get(k)) for k in set(before)|set(c) if before.get(k)!=c.get(k)})
key('esc'); time.sleep(1); key('alt','space'); time.sleep(1.5); key('ctrl','b'); time.sleep(1.5); full('8bookmarks'); key('esc'); key('ctrl','a'); burst('3割引 5000'); time.sleep(2); full('r1'); key('ctrl','a'); burst('notepad'); time.sleep(3); full('r2'); key('ctrl','a'); key('esc'); key('esc'); time.sleep(1)
u.keybd_event(0x5B,0,0,0); u.keybd_event(0x5B,0,2,0); time.sleep(3); full('9start'); key('esc'); time.sleep(1)
for f in os.listdir(pins) if os.path.isdir(pins) else []: P(f,ps("(New-Object -ComObject Shell.Application).NameSpace('%s').ParseName('%s').GetLink.Path"%(pins,f)))
# もう一度起動しても、お知らせは出ない
kill(); subprocess.Popen([exe]); time.sleep(9); P('shown again',bool(find('トイエバapp')) ); full('a-second')
# エクスプローラーを開き直したあとのタスクバー
ps('Stop-Process -Name explorer -Force'); time.sleep(10); full('b-taskbar')
P('web',ps('(Invoke-WebRequest https://super-hiko14.com/monooki/toieba-windows/version.json -UseBasicParsing).Content'))
# 引き返す: 1.4.0 をもう一度入れる
start(old); h=until(lambda:find('トイエバ セットアップ'),25); time.sleep(1); front(h); shot(h,'c-back'); key('enter'); time.sleep(7); full('c-back2'); key('enter'); time.sleep(1); state('back to 1.4.0')
subprocess.run(['taskkill','/f','/im','Toieba.exe'],capture_output=True)

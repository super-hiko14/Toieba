import sys,os,subprocess,time; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from win import *
os.makedirs('out',exist_ok=True); log=open('out/log.txt','w',encoding='utf8')
def P(*a): s=' '.join(map(str,a)); print(s,flush=True); log.write(s+'\n'); log.flush()
P(sys.getwindowsversion(),size(),'modes',modes()); P('scale',scale())
P('setmode',setmode(1920,1080),size())
for s in (200,175,150):
    r=scale(s); time.sleep(2); P('scale',s,r,scale(),dpi())
    if r.get('set')==0: break
smooth(); P('anim',anim(),'work',workarea())
exe=sys.argv[1]
env=dict(os.environ,WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS='--lang=ja')
p=subprocess.Popen([exe,'--show','--hotkey','Alt+Space'],env=env)
h=until(lambda:wins(p.pid),40); P('win',h); time.sleep(12)
from PIL import ImageGrab
ImageGrab.grab().save('out/full0.png')
if h:
    r=rect(wins(p.pid)[0]) if wins(p.pid) else None; P('rect',r,'fg',u.GetForegroundWindow(),h)
    W_,H_=size(); box=(W_//2-800,100,W_//2+800,1000)
    if not wins(p.pid): key('alt','space'); time.sleep(1)
    for c in '1280+980*3': char(c); time.sleep(.09)
    time.sleep(1); ImageGrab.grab().save('out/full1.png')
    key('alt','space'); time.sleep(1); P('hidden',wins(p.pid))
    with Rec(box) as R:
        key('alt','space'); time.sleep(.8); key('esc'); time.sleep(.5)
        for c in '5kmは何マイル': char(c); time.sleep(.11)
        time.sleep(.8); key('alt','space'); time.sleep(.6)
    P('rec',R.info()); ts=[t for t,_ in R.frames]; P('gaps ms',[round((b-a)*1000) for a,b in zip(ts,ts[1:])])
    for i in range(len(R.frames)): 
        if i%max(1,len(R.frames)//14)==0: R.image(i).save(f'out/r{i:03d}-{round(ts[i]*1000)}ms.png')
subprocess.run(['taskkill','/t','/f','/pid',str(p.pid)],capture_output=True)

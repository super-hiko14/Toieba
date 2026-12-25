# 撮影用の作り物の机の上。壁紙・メモの窓・押したキーの絵だけを出す (標準入力から指示を受ける)
import sys,threading,queue,ctypes as C,tkinter as tk
from PIL import Image,ImageDraw,ImageFont,ImageTk
C.windll.user32.SetProcessDpiAwarenessContext(C.c_void_p(-4))
W,H=1920,1080; S=8; F='C:/Windows/Fonts/'
def font(names,size):
    for n in names:
        try: return ImageFont.truetype(F+n,size)
        except OSError: pass
    return ImageFont.load_default(size)
SKY,FAR,MID,NEAR,DARK,CLOUD=('#c9dcd6','#b3ccc1','#9dbbab','#86a894','#739781','#e3eeea')
def wall():
    im=Image.new('RGB',(W//S,H//S),SKY); d=ImageDraw.Draw(im); w,h=im.size
    def hill(cx,cy,rx,ry,c): d.ellipse((cx-rx,cy-ry,cx+rx,cy+ry),fill=c)
    for x,y,n in((18,14,14),(196,10,16),(150,22,9),(66,8,10),(8,60,9),(214,52,11)): d.rectangle((x,y,x+n,y+2),fill=CLOUD); d.rectangle((x+3,y-2,x+n-3,y),fill=CLOUD)
    hill(40,150,90,60,FAR); hill(200,155,95,70,FAR); hill(120,165,110,62,MID); hill(10,170,70,58,NEAR); hill(236,175,80,66,NEAR); hill(120,196,200,76,DARK)
    return im.resize((W,H),Image.NEAREST)
def rr(size,r,fill,edge=None,k=4):
    im=Image.new('RGBA',(size[0]*k,size[1]*k)); ImageDraw.Draw(im).rounded_rectangle((0,0,size[0]*k-1,size[1]*k-1),r*k,fill=fill,outline=edge,width=2*k if edge else 0); return im.resize(size,Image.LANCZOS)
root=tk.Tk(); root.title('TSUKUE'); root.overrideredirect(True); root.geometry(f'{W}x{H}+0+0')
cv=tk.Canvas(root,width=W,height=H,highlightthickness=0,bd=0,cursor='arrow'); cv.pack()
base=wall(); keep={}
def show(tag,im,x,y): keep[tag]=ImageTk.PhotoImage(im); cv.delete(tag); cv.create_image(x,y,image=keep[tag],anchor='nw',tags=tag)
show('wall',base,0,0)
def cap(names,bottom):
    cv.delete('cap')
    if not names: return
    f=font(['YuGothB.ttc','segoeuib.ttf'],30); parts=[]
    for n in names:
        w=max(76,int(f.getlength(n))+52); k=Image.new('RGBA',(w,76)); k.alpha_composite(rr((w,76),16,'#5d7f6b')); k.alpha_composite(rr((w,68),16,'#fbfaf6'))
        ImageDraw.Draw(k).text((w/2,33),n,font=f,fill='#2e2c28',anchor='mm'); parts.append(k)
    im=Image.new('RGBA',(sum(p.width for p in parts)+18*(len(parts)-1),76)); x=0
    for p in parts: im.alpha_composite(p,(x,0)); x+=p.width+18
    x,y=(W-im.width)//2,bottom; bg=base.crop((x,y,x+im.width,y+76)).convert('RGBA') if not memo else None
    if bg: bg.alpha_composite(im); im=bg
    show('cap',im,x,y)
memo=None
def openmemo(text):
    global memo
    x,y,w,h=350,180,1220,640
    im=base.crop((x-20,y-10,x+w+20,y+h+40)).convert('RGBA'); im.alpha_composite(rr((w+4,h+8),18,'#6d8f7a'),(18,12)); im.alpha_composite(rr((w,h),16,'#ffffff'),(20,10)); im.alpha_composite(rr((w,64),16,'#eef2ee'),(20,10))
    d=ImageDraw.Draw(im); d.rectangle((20,50,20+w-1,74),fill='#eef2ee'); d.text((52,42),'メモ',font=font(['YuGothB.ttc','meiryob.ttc','msgothic.ttc'],26),fill='#55605a',anchor='lm')
    for i,c in enumerate(('#c9d4cd','#c9d4cd','#c9d4cd')): d.ellipse((w-40-i*40,32,w-20-i*40,52),fill=c)
    show('memo',im,x-20,y-10)
    fam=next((f for f in('Yu Gothic UI','Yu Gothic','Meiryo','MS Gothic') if f in tkfont.families()),'Segoe UI'); print('font',fam,flush=True)
    t=memo=tk.Text(root,font=(fam,-38),bd=0,highlightthickness=0,bg='#ffffff',fg='#2e2c28',insertwidth=3,insertbackground='#2e2c28',spacing1=10,spacing3=14,padx=0,pady=0)
    t.insert('1.0',text); t.mark_set('insert','end-1c'); cv.create_window(x+44,y+96,window=t,anchor='nw',width=w-88,height=h-130,tags='memo'); t.focus_force()
from tkinter import font as tkfont
Q=queue.Queue(); threading.Thread(target=lambda:[Q.put(l.rstrip('\n')) for l in iter(sys.stdin.readline,'')],daemon=True).start()
hide=None
def tick():
    global hide
    while not Q.empty():
        a=Q.get().split('\t')
        if a[0]=='cap':
            if hide: root.after_cancel(hide)
            cap(a[3].split('|'),int(a[2])); hide=root.after(int(a[1]),lambda:cap([],0))
        elif a[0]=='memo': openmemo(a[1].replace('\\n','\n'))
        elif a[0]=='quit': root.destroy(); return
    root.after(4,tick)
tick(); root.focus_force(); print('ready',flush=True); root.mainloop()

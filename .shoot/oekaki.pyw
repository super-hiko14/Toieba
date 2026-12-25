# 撮影用の架空のアプリ「おえかき」(アプリ検索で開いて見せるためだけのもの)
import ctypes as C,tkinter as tk,sys,os
from PIL import Image,ImageTk
C.windll.user32.SetProcessDpiAwarenessContext(C.c_void_p(-4))
r=tk.Tk(); r.title('おえかき'); r.geometry('1000x600+460+190'); r.iconbitmap(os.path.join(os.path.dirname(__file__),'oekaki.ico')); r.configure(bg='#c4dde6')
A=["................","......gggg......","....gggggggg....","...gggggggggg...","...ggrgggggrg...","..ggggggggggggg.","..ggggrgggggggg.","...ggggggggrgg..","....gggggggg....","......bbb.......","......bbb.......","......bbb.......",".....bbbbb......","ssssssssssssssss","ssssssssssssssss"]
P={'g':(134,168,148),'r':(217,119,87),'b':(150,118,90),'s':(214,205,160),'.':(196,221,230)}
im=Image.new('RGB',(16,15)); [im.putpixel((x,y),P[c]) for y,l in enumerate(A) for x,c in enumerate(l[:16])]
p=ImageTk.PhotoImage(im.resize((512,480),0)); tk.Label(r,image=p,bd=0).pack(expand=True)
r.after(9000,r.destroy); r.mainloop()

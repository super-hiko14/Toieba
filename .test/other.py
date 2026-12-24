import tkinter as tk,sys
r=tk.Tk();r.title('OTHERAPP');r.geometry('900x600+20+60');r.configure(bg='#3060a0')
e=tk.Entry(r,font=('Arial',20));e.pack(padx=20,pady=20);e.focus_force()
def tick():
    open(sys.argv[1],'w').write(e.get());r.after(20,tick)
tick();r.mainloop()

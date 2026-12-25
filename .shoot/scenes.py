import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from shoot import *
import time as _t
T0=int(_t.time()*1000)
todos=[dict(id='a',text='図書館に本を返す',done=False),dict(id='b',text='歯医者の予約',done=False)]
marks=[dict(q='5kmは何マイル',a='3.106856 mi',label='',id=None),dict(q='#d97757',a='#D97757',label='',id='color')]
def hero(a):
    Z(.5); hot(); Z(.75); ch('1280+980*3'); Z(1.4); tap('enter'); Z(.75); tap('ctrl','v'); Z(2.0)
def calc(a):
    hot(); Z(.6); typ('3','割引 5','0','0','0'); Z(1.5); press(a.at('#qClear')); Z(.45); ch('2980'); typ(' 税込'); Z(1.6); press(a.at('#qClear'),200); Z(.45); typ('1','時間','30分',' ×',' 3',d=.17); Z(1.8)
def unit(a):
    hot(); Z(.6); typ('5','km','は何マイル',d=.2); Z(1.5); tap('esc'); Z(.45); typ('大さじ2'); Z(1.6); tap('esc'); Z(.45); typ('3','0','℃',d=.16); Z(1.7)
def date(a):
    hot(); Z(.6); typ('4','/','8','まで',d=.17); Z(1.6); tap('esc'); Z(.45); typ('9','0','日後',d=.17); Z(1.6); tap('esc'); Z(.45); typ('ニューヨークの時間'); Z(2.6)
def split(a):
    hot(); Z(.6); ch('12/6',.17); Z(1.6); tap('tab'); Z(1.2); tap('tab'); Z(1.1); tap('enter'); Z(.9)
def todo(a):
    hot(); Z(.6); typ('todo'); Z(.9); tap('enter'); Z(.6); typ('牛乳を','買う',d=.25); Z(.5); tap('enter'); Z(.9)
    press(a.at('#tpList li:nth-child(2) .tp-check')); Z(1.2); go(a.at('#tpList li:nth-child(2) .it-text'),300); press(a.at('#tpList li:nth-child(2) .del'),300); Z(1.1); press(a.at('#toast button')); Z(1.6)
def timer(a):
    hot(); Z(.6); typ('タイマー'); Z(.8); tap('enter'); Z(.5); typ('2','5','m',' ','集中タイム'); Z(.6); tap('enter'); Z(.7); typ('3','m',' ','カップ麺'); Z(.6); tap('enter'); Z(3.2)
def color(a):
    subprocess.run(['powershell','-c',"Set-Clipboard '#5b8fd9'"]); hot(); Z(.7); tap('ctrl','v'); Z(1.1); press(a.at('#rbig .swatch')); Z(.9); drag(a.at('#cpHue',.6),a.at('#cpHue',.06),1300); Z(.4); drag(a.at('#cpCursor'),a.at('#cpSquare',.62,.12),900); Z(1.5)
def pas(a):
    hot(); Z(.6); typ('pass'); typ(' ','1','6'); Z(1.0); drag(a.at('#ppLen',.2),a.at('#ppLen',.42),900); Z(.6); press(a.at('#ppToggles [data-k=sym]')); Z(.9); tap('shift','enter'); Z(.8); tap('shift','enter'); Z(1.0); tap('enter'); Z(.9)
def pick(a):
    hot(); Z(.6); typ('どれ ラーメン カレー',' 寿司',d=.3); Z(.9)
    for _ in range(3): tap('enter'); Z(.85)
    tap('esc'); Z(.45); ch('2d6',.15); Z(1.0); tap('enter'); Z(.9); tap('enter'); Z(1.4)
def bookmark(a):
    hot(); Z(.6); ch('2980'); typ(' 税込'); Z(.9); tap('ctrl','s'); Z(1.6); tap('esc'); Z(.6); tap('ctrl','b'); Z(1.3); press(a.at('#hist li:nth-child(2) .bm-open',.3)); go((1700,1000),500); Z(1.5)
def launch(a):
    hot(); Z(.6); typ('おえかき'); Z(1.5); tap('enter'); Z(2.3); hot(); Z(.7); typ('ディスプレイ'); Z(1.6); tap('esc'); Z(.45); typ('カレーの','作り方',d=.3); Z(2.0)
def theme(a):
    hot(); Z(.6); typ('設定'); Z(1.1)
    for i in (2,3,5,6): press(a.at(f'#accList button.acc:nth-child({i})'),380); Z(.85)
    tap('esc'); Z(.45); typ('3','0','℃',d=.16); Z(1.9)
def look(a):
    hot(); Z(.6); typ('設定'); Z(1.1)
    for s in ('[data-set=size] [data-v=l]','[data-set=size] [data-v=m]','[data-set=face] [data-v=round]','[data-set=face] [data-v=serif]','[data-set=face] [data-v=dot]','[data-set=face] [data-v=std]','[data-set=round] [data-v=square]','[data-set=round] [data-v=round]'): press(a.at(s),320); Z(.9)
def dark(a):
    hot(); Z(.6); typ('大さじ2'); Z(1.2); tap('esc'); Z(.4); typ('ダークモード'); Z(.7); tap('enter'); Z(1.6); typ('大さじ2'); Z(1.8); tap('esc'); Z(.4); typ('ライトモード'); Z(.7); tap('enter'); Z(1.8)
S=dict(hero=(hero,dict(bottom=992),{}),calc=(calc,dict(cursor=True),{}),unit=(unit,{},{}),date=(date,{},{}),split=(split,{},{}),
  todo=(todo,dict(cursor=True),dict(todos=todos)),timer=(timer,{},{}),color=(color,dict(cursor=True,bottom=1064),dict(settings=dict(rows=False))),pas=(pas,dict(cursor=True,bottom=1064),{}),pick=(pick,{},{}),
  bookmark=(bookmark,dict(cursor=True),dict(bookmarks=marks)),launch=(launch,dict(bottom=1064),{}),theme=(theme,dict(cursor=True,bottom=1072),{}),look=(look,dict(cursor=True,bottom=1072),{}),dark=(dark,{},{}))
CAPS=dict(hero=896,color=970,pas=970,launch=974,theme=980,look=980)
SCALES=dict(color=150,launch=150,theme=150,look=150)
import shoot
now=None
for n in sys.argv[3:]:
    fn,kw,seed=S[n]; shoot.CAP=CAPS.get(n,872); P('=====',n)
    try:
        if SCALES.get(n,175)!=now: now=SCALES.get(n,175); setscale(now)
        a=App(seed)
        if n=='hero': tell('memo','文化祭の買い出し\\n\\n模造紙セット  1,280円\\nガムテープ  980円 × 3本\\n\\n合計  '); Z(1)
        film(n,fn,app=a,**kw)
    except Exception as e:
        import traceback; P('FAIL',n,traceback.format_exc()); ImageGrab.grab().save(f'out/fail-{n}.png')
subprocess.run(['taskkill','/t','/f','/im','Toieba.exe'],capture_output=True); tell('quit')

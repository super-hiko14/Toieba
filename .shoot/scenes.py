import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from shoot import *
import time as _t
T0=int(_t.time()*1000)
todos=[dict(id='a',text='図書館に本を返す',done=False),dict(id='b',text='歯医者の予約',done=False)]
marks=[dict(q='5kmは何マイル',a='3.106856 mi',label='',id=None),dict(q='#d97757',a='#D97757',label='',id='color')]
def hero(a):
    Z(.5); hot(); Z(.75); typ('1280+980*3',.12); Z(1.3); tap('enter'); Z(.75); tap('ctrl','v'); Z(1.9)
def calc(a):
    hot(); Z(.6); typ('3割引 5000',.12); Z(1.4); press(a.at('#qClear')); Z(.5); typ('税込 2980',.12); Z(1.4); press(a.at('#qClear'),200); Z(.5); typ('1時間30分 × 3',.11); Z(1.6)
def unit(a):
    hot(); Z(.6); typ('5kmは何マイル',.13); Z(1.3); tap('esc'); Z(.5); typ('大さじ2',.14); Z(1.3); tap('esc'); Z(.5); typ('20坪',.15); Z(1.7)
def date(a):
    hot(); Z(.6); typ('4/8まで',.14); Z(1.4); tap('esc'); Z(.5); typ('90日後',.14); Z(1.4); tap('esc'); Z(.5); typ('ニューヨークの時間',.1); Z(2.4)
def split(a):
    hot(); Z(.6); typ('12/6',.17); Z(1.5); tap('tab'); Z(1.1); tap('tab'); Z(1.0); tap('tab'); Z(.9); tap('enter'); Z(.9)
def todo(a):
    hot(); Z(.6); typ('todo',.13); Z(.9); tap('enter'); Z(.6); typ('牛乳を買う',.13); Z(.5); tap('enter'); Z(.9)
    press(a.at('#tpList li:nth-child(2) .tp-check')); Z(1.1); go(a.at('#tpList li:nth-child(2) .it-text'),300); press(a.at('#tpList li:nth-child(2) .del'),300); Z(1.0); press(a.at('#toast button')); Z(1.5)
def timer(a):
    hot(); Z(.6); typ('タイマー',.13); Z(.8); tap('enter'); Z(.5); typ('25m 集中タイム',.11); Z(.6); tap('enter'); Z(.7); typ('3m カップ麺',.12); Z(.6); tap('enter'); Z(3.2)
def color(a):
    hot(); Z(.6); typ('#5b8fd9',.13); Z(1.0); press(a.at('#rbig .swatch')); Z(.8); drag(a.at('#cpHue',.6),a.at('#cpHue',.06),1300); Z(.4); drag(a.at('#cpCursor'),a.at('#cpSquare',.62,.12),900); Z(1.4)
def pas(a):
    hot(); Z(.6); typ('pass 16',.14); Z(1.0); drag(a.at('#ppLen',.2),a.at('#ppLen',.42),900); Z(.5); press(a.at('#ppToggles [data-k=sym]')); Z(.8); tap('shift','enter'); Z(.7); tap('shift','enter'); Z(.9); tap('enter'); Z(.9)
def pick(a):
    hot(); Z(.6); typ('どれ ラーメン カレー 寿司',.09); Z(.9); 
    for _ in range(3): tap('enter'); Z(.75)
    tap('esc'); Z(.5); typ('2d6',.15); Z(.9); tap('enter'); Z(.8); tap('enter'); Z(1.4)
def bookmark(a):
    hot(); Z(.6); typ('税込 2980',.12); Z(.9); tap('ctrl','s'); Z(1.1); tap('esc'); Z(.6); tap('ctrl','b'); Z(1.3); press(a.at('#hist li:nth-child(1) .it-text') or a.at('#hist li:nth-child(1)')); Z(1.6)
def launch(a):
    hot(); Z(.6); typ('おえかき',.15); Z(1.2); tap('enter'); Z(2.2); hot(); Z(.7); typ('ディスプレイ',.12); Z(1.3); tap('esc'); Z(.5); typ('カレーの作り方',.11); Z(1.8)
def theme(a):
    hot(); Z(.6); typ('設定',.18); Z(1.0)
    for i in (2,3,5,6): press(a.at(f'#accList button.acc:nth-child({i})'),380); Z(.75)
    tap('esc'); Z(.5); typ('30℃',.15); Z(1.7)
def look(a):
    hot(); Z(.6); typ('設定',.18); Z(1.0)
    for s in ('[data-set=face] [data-v=round]','[data-set=face] [data-v=dot]','[data-set=face] [data-v=std]','[data-set=round] [data-v=square]','[data-set=round] [data-v=round]'): press(a.at(s),380); Z(.95)
    Z(.5)
def dark(a):
    hot(); Z(.6); typ('大さじ2',.14); Z(.9); tap('esc'); Z(.4); typ('ダークモード',.11); Z(.6); tap('enter'); Z(1.5); typ('大さじ2',.14); Z(1.5); tap('esc'); Z(.4); typ('ライトモード',.11); Z(.6); tap('enter'); Z(1.7)
S=dict(hero=(hero,dict(bottom=930),{}),calc=(calc,dict(cursor=True),{}),unit=(unit,{},{}),date=(date,{},{}),split=(split,{},{}),
  todo=(todo,dict(cursor=True),dict(todos=todos)),timer=(timer,{},{}),color=(color,dict(cursor=True,bottom=1050),{}),pas=(pas,dict(cursor=True),{}),pick=(pick,{},{}),
  bookmark=(bookmark,dict(cursor=True),dict(bookmarks=marks)),launch=(launch,{},{}),theme=(theme,dict(cursor=True,bottom=1050),{}),look=(look,dict(cursor=True,bottom=1050),{}),dark=(dark,{},{}))
CAPS=dict(hero=838,color=960,theme=960,look=960)
import shoot
for n in sys.argv[3:]:
    fn,kw,seed=S[n]; shoot.CAP=CAPS.get(n,840); P('=====',n)
    try:
        a=App(seed)
        if n=='hero': tell('memo','文化祭の買い出し\\n\\n模造紙セット  1,280円\\nガムテープ  980円 × 3本\\n\\n合計  '); Z(1)
        film(n,fn,app=a,**kw)
        P('rect',[rect(h) for h in wins(a.p.pid)],a.js('getComputedStyle(document.documentElement).getPropertyValue("--card")'))
    except Exception as e:
        import traceback; P('FAIL',n,traceback.format_exc()); ImageGrab.grab().save(f'out/fail-{n}.png')
subprocess.run(['taskkill','/t','/f','/im','Toieba.exe'],capture_output=True); tell('quit')

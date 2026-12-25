import os
from PIL import Image
A=["................","...oooooooo.....","..oppppppppo....",".oppgpprppppo...",".opppppppppppo..",".opbppppppppppo.",".oppppppppppppo.",".opyppppppoooo..",".opppppppo......",".oppkppppo..w...","..opppppppo.ww..","...opppppppo.t..","....oooooooo.t..","..............t.","................","................"]
P=dict(o=(110,86,66),p=(214,178,134),g=(134,168,148),r=(217,119,87),b=(91,143,217),y=(231,196,92),k=(154,111,176),w=(255,255,255),t=(110,86,66))
im=Image.new('RGBA',(16,16)); [im.putpixel((x,y),P[c]+(255,)) for y,l in enumerate(A) for x,c in enumerate(l[:16]) if c!='.']
im.resize((256,256),0).save(os.path.join(os.path.dirname(os.path.abspath(__file__)),'oekaki.ico'),sizes=[(16,16),(32,32),(48,48),(256,256)])

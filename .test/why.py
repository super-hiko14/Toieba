# 通知が断られる理由を書き出す (試すときだけ)
p='desktop/Mac/MacDesk.cs'; s=open(p,encoding='utf8').read()
a='OnAllowed(nint block, byte yes, nint error) => Dispatcher.UIThread.Post(() =>'; assert a in s
i=s.index(a); j=s.index('\n    });',i)+len('\n    });')
body=s[i:j].replace(a,'OnAllowed(nint block, byte yes, nint error) { var why = "allowed " + yes + " " + (error == 0 ? "" : ObjC.Str(Send(error, "description"))) + "\\n"; File.AppendAllText("/tmp/note.log", why); Dispatcher.UIThread.Post(() =>')+' }'
s=s[:i]+body+s[j:]
b='nint done) => Call(done, 1 << 1 | 1 << 3 | 1 << 4);'; assert b in s
s=s.replace(b,'nint done) { Call(done, 1 << 1 | 1 << 3 | 1 << 4); File.AppendAllText("/tmp/note.log", "shown\\n"); }')
open(p,'w',encoding='utf8').write(s)

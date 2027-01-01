using System.Diagnostics;using Toieba;
int ok=0,ng=0; void T(string n,object? got,object? want){ if(Equals(got?.ToString(),want?.ToString())) ok++; else {ng++;Console.WriteLine($"NG {n}: got [{got}] want [{want}]");} }
bool win=OperatingSystem.IsWindows();
// ---- 場所と言葉の区切り
var dirs=new HashSet<string>(StringComparer.OrdinalIgnoreCase){@"C:\",@"C:\My",@"C:\My Documents",@"C:\書類",@"C:\書類\請求書 2026",@"C:\Users",@"C:\Users\me",@"D:\",@"\\nas\pub\",@"\\nas\pub\写真"};
bool Ex(string p)=>dirs.Contains(p)||dirs.Contains(p.TrimEnd('\\'))&&p.Length>3;
string R(string s){var t=PathSearch.Read(s,x=>x.Replace("%APPDATA%",@"C:\Users\me\AppData\Roaming"),@"C:\Users\me"); if(t==null)return "null"; if(t.Parent=="")return "typing"; var r=PathSearch.Split(t,Ex); return r is {} q?q.Dir+"|"+q.Words:"?"+t.Parent+"|"+t.Leaf;}
foreach(var (i,w) in new[]{
 ("","null"),("foo","null"),("C",  "null"),("C:",@"C:\|"),("c:\\",@"c:\|"),("C: 請求",@"C:\|請求"),("C:\\ 請求",@"C:\|請求"),("C:Users",@"C:\Users|"),
 (@"C:\書類 請求 2026",@"C:\書類|請求 2026"),(@"C:\書類\ 請求",@"C:\書類\|請求"),(@"C:\書類　請求",@"C:\書類|請求"),(@"C:\書類\請求書 2026",@"C:\書類\請求書 2026|"),(@"C:\書類\請求書 2026 a",@"C:\書類\請求書 2026|a"),
 (@"C:\My Documents",@"C:\My Documents|"),(@"C:\My Documents a b",@"C:\My Documents|a b"),(@"C:\My foo",@"C:\My|foo"),(@"C:\My Do",@"C:\My|Do"),
 ("\"C:\\My\" Documents",@"C:\My|Documents"),("\"C:\\My Documents\" a",@"C:\My Documents|a"),("\"C:\\My Documents",@"C:\My Documents|"),("\"C:\\My Documents\\\" x",@"C:\My Documents\|x"),("“C:\\My” x",@"C:\My|x"),
 ("Ｃ：￥書類　請求",@"C:\書類|請求"),("C:¥書類",@"C:\書類|"),("C:/Users/me x",@"C:\Users\me|x"),
 (@"%APPDATA%",@"?C:\Users\me\AppData\|Roaming"),("~",@"C:\Users\me|"),(@"~\ a",@"C:\Users\me\|a"),("~ a",@"C:\Users\me\|a"),
 (@"C:\Us",@"?C:\|Us"),(@"C:\nai\x",@"?C:\nai\|x"),(@"C:\..",@"?C:\|.."),(@"C:\.. a",@"?C:\|.. a"),
 (@"\\",@"typing"),(@"\\nas","typing"),(@"\\nas\",  "typing"),(@"\\nas\pub","typing"),(@"\\nas\pub\",@"\\nas\pub\|"),(@"\\nas\pub\写真 海",@"\\nas\pub\写真|海"),(@"\\\a\b","typing"),
 (new string(' ',3),"null"),("\"","null"),("\"\"","null"),("%","null"),("1:\\a","null"),("::","null")}) T("split "+i,R(i),w);
// ---- 言葉
bool M(string n,string q)=>PathSearch.Matches(n,PathSearch.Words(q));
foreach(var (n,q,w) in new[]{("請求書_2026.pdf","2026 請求",true),("レポート.docx","れぽーと",true),("ﾚﾎﾟｰﾄ.docx","レポート",true),("Report.PDF","*.pdf",true),("Report.pdf.zip","*.pdf",false),("a1.txt","a?.txt",true),("100%_a.txt","100%",true),("a+b.txt","a b c",false),("x","*",true),("a.txt","＊.txt",true)}) T($"match {n} {q}",M(n,q),w);
// ---- でたらめな入力で落ちない
var rnd=new Random(1); var ab="C:\\ \"%~/.*?請あ￥：　\\\\a".ToCharArray();
for(int i=0;i<200000;i++){ var s=new string(Enumerable.Range(0,rnd.Next(0,12)).Select(_=>ab[rnd.Next(ab.Length)]).ToArray()); try{R(s);}catch(Exception e){ng++;Console.WriteLine("NG fuzz ["+s+"] "+e.GetType().Name);break;} }
// ---- 見て回る
var root=Path.Combine(Path.GetTempPath(),"tp"+Environment.ProcessId); var S=Path.DirectorySeparatorChar; string J(params string[] a)=>Path.Combine([root,..a]);
void F(params string[] a){var p=J(a);Directory.CreateDirectory(Path.GetDirectoryName(p)!);File.WriteAllText(p,"");}
F("請求書.pdf");F("a","請求書 7月.pdf");F("a","b","c","d","e","f","深い請求書.txt");F("node_modules","請求書.js");F("My Docs","メモ.txt");F("My Docs","sub","レポート.docx");F("Mya.txt");F("100%_x.txt");Directory.CreateDirectory(J("請求書フォルダ"));Directory.CreateDirectory(J("空"));
foreach(var i in Enumerable.Range(0,30)) F("many",$"f{i:00}.log");
try{ Directory.CreateSymbolicLink(J("a","loop"),root);}catch(Exception e){Console.WriteLine("link: "+e.Message);}
var c=new PathSearch.Crawl(root,PathSearch.Words("請求書"),TimeSpan.FromSeconds(15)); c.Run(default);
T("crawl",string.Join(",",c.Top(99).Select(h=>h.Name)),"請求書.pdf,請求書フォルダ,請求書 7月.pdf,深い請求書.txt,請求書.js"); T("cut",c.Cut,false);
var big=J("big"); for(int d=0;d<200;d++){Directory.CreateDirectory(Path.Combine(big,"d"+d)); for(int i=0;i<150;i++) File.Create(Path.Combine(big,"d"+d,$"file{d}_{i}.dat")).Dispose();}
var sw=Stopwatch.StartNew(); var c2=new PathSearch.Crawl(big,PathSearch.Words("file199_7"),TimeSpan.FromSeconds(15)); c2.Run(default); Console.WriteLine($"{c2.Seen} 個 {sw.ElapsedMilliseconds}ms {c2.Top(99).Count} 件");
T("big",c2.Top(99).Count,11);
var c3=new PathSearch.Crawl(big,PathSearch.Words("file"),TimeSpan.Zero); c3.Run(default); T("cut by limit",c3.Cut,true);
var cts=new CancellationTokenSource(); cts.Cancel(); var c4=new PathSearch.Crawl(big,PathSearch.Words("file"),TimeSpan.FromSeconds(9)); c4.Run(cts.Token); T("cancel",c4.Seen<=1,true);
// ---- 全体 (Windows の形のパスが要る)
if(win){
 async Task<List<PathReply>> Go(string q,CancellationToken k=default){var l=new List<PathReply>();await PathSearch.FindAsync(q,true,r=>{l.Add(r);return Task.CompletedTask;},k);return l;}
 async Task<string> G(string q){var l=await Go(q);var r=l[^1];return r.State+"|"+string.Join(",",r.Items.Select(f=>f.Name));}
 T("list",(await G(root+@"\My Docs")),"list|My Docs,メモ.txt,sub");
 T("next",(await G(root+@"\My")),"done|My Docs,Mya.txt"); T("next2",(await G(root+@"\my d")),"done|My Docs");
 T("words",(await G(root+@"\My Docs れぽ")),"done|レポート.docx"); T("quoted",(await G("\""+root+"\\My Docs\" メモ")),"done|メモ.txt");
 T("leaf deep",(await G(root+@"\レポート")),"done|レポート.docx"); T("none",(await G(root+@"\a zzz")),"done|");
 T("missing",(await G(root+@"\nai\x")),"missing|"); T("missing2",(await G(root+@"\nai")),"done|"); T("empty",(await G(root+@"\空")),"list|空");
 T("wild",(await G(root+@"\*.txt")),"done|100%_x.txt,Mya.txt"); T("file",(await G(root+@"\mya.txt")),"done|Mya.txt"); T("percent",(await G(root+" 100%")),"done|100%_x.txt");
 T("many",(await Go(root+@"\many"))[^1].Items.Count,12); T("typing",(await G(@"\\srv\a")),"typing|");
 var h=(await Go(""))[^1]; Console.WriteLine("home: "+string.Join(" ; ",h.Items.Select(f=>f.Name+"="+f.Fill))); T("home",h.State,"home"); T("home c",(await Go("C"))[^1].Items.Any(f=>f.Fill==@"C:\"),true);
 T("fill",(await Go(root+@"\My"))[^1].Items[0].Fill,root+@"\My Docs\");
 sw.Restart(); var o=await G(@"\\192.0.2.1\x\y z"); Console.WriteLine($"offline {o} {sw.ElapsedMilliseconds}ms"); T("offline",o.StartsWith("offline")&&sw.ElapsedMilliseconds<5000,true);
 // 打ち直し: 前の検索がすぐ止まる
 PathSearch.Limit=TimeSpan.FromSeconds(8); var th0=Process.GetCurrentProcess().Threads.Count; long worst=0;
 for(int i=0;i<30;i++){var k=new CancellationTokenSource();var t=Go(@"C:\ "+new string('q',i+1),k.Token);await Task.Delay(140);sw.Restart();k.Cancel();try{await t;}catch(OperationCanceledException){}worst=Math.Max(worst,sw.ElapsedMilliseconds);}
 await Task.Delay(300);Console.WriteLine($"cancel worst {worst}ms threads {th0}->{Process.GetCurrentProcess().Threads.Count}"); T("cancel fast",worst<100,true);
 sw.Restart(); var b=await Go(@"C:\ e"); Console.WriteLine($"C:\\ 全体: {b.Count} 回, 最初 {b[0].State}, 最後 {b[^1].State}, {sw.ElapsedMilliseconds}ms");
}
if(win){ var w=Environment.GetFolderPath(Environment.SpecialFolder.Windows); foreach(var (d,q) in new[]{(@"C:\","notepad.exe"),(@"C:\Users","*.md")}){ var x=new PathSearch.Crawl(d,PathSearch.Words(q),TimeSpan.FromSeconds(40)); sw.Restart(); x.Run(default); Console.WriteLine($"{d} {q}: {x.Seen} 個 {sw.ElapsedMilliseconds}ms 途中={x.Cut} {string.Join(" ; ",x.Top(5).Select(h=>h.Path))}"); } }
Directory.Delete(root,true); Console.WriteLine($"ok {ok} NG {ng}");

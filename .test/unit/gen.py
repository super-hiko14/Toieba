import re
s=open('src/Search.cs',encoding='utf8').read()
def cut(sig):
    i=s.index(sig); j=s.index('\n    }\n',i)+6; return s[i:j]
open('.test/unit/gen.cs','w',encoding='utf8').write('''using System.Text;
namespace Toieba;
'''+re.search(r'sealed record Found\(.*?;',s,re.S).group(0)+'''
static class Search {
'''+cut('    public static int Score(')+'\n'+cut('    public static string Norm(')+'''
}
static class ShellIcons { public static string KeyForFile(string p,bool d)=>p; }
static class FileSearch { public static Func<string,string,List<PathSearch.Hit>>? Fake; public static List<PathSearch.Hit> Within(string d,string t,CancellationToken c)=>Fake?.Invoke(d,t)??[]; }
''')

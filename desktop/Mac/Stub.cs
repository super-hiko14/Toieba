namespace Toieba { sealed partial class Search {
 static List<Entry> LoadAppsMac()=>[]; List<Entry> MakeBuiltinsMac()=>[]; static string? OpenMac(Found f,bool r)=>null; static string? IconMac(string s,int n)=>null; }
 static partial class FileSearch { static List<(string Path, bool Dir, DateTime Modified)>? QueryMac(string[] w, CancellationToken ct, string? within)=>null; } }
namespace Toieba.Mac { sealed class MacDesk : IDesk { public IBox NewBox(Uri p)=>null!; public IHotkey NewHotkey()=>null!; public bool CopyText(string t,bool s)=>false; public void Notify(string a,string b,bool c,Action? d){} public bool AutoStart{get;set;} public void Open(string t){} } }

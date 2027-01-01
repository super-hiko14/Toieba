namespace Toieba;

/// <summary>ページとの橋。ページは Windows 版の WebView2 と話すつもりでいるので、同じ形 (window.chrome.webview) を用意する。</summary>
static class Bridge
{
    /// <summary>send は、m を本体へ送る 1 文。</summary>
    public static string Script(string send) =>
        "(()=>{const on=[];window.chrome=Object.assign(window.chrome||{},{webview:{postMessage(m){" + send + "},addEventListener(t,f){if(t==='message')on.push(f)}}});" +
        "Object.defineProperty(window,'__toieba',{value:d=>{for(const f of on)f({data:d})}})})()";
    public static string Call(string json) => "window.__toieba&&window.__toieba(" + json + ")";
}

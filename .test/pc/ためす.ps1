# お試し用: まだ公開していない画面をこのPCの中だけで開き、試験用の Toieba.exe で使う。Toieba.exe を終了すると、これも終わる
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
if (Get-Process Toieba -ErrorAction SilentlyContinue) {
  Write-Host 'いつものトイエバが動いています。画面右下のトイエバのアイコンを右クリックして「終了」を押してから、もう一度開いてください。'
  if (-not $env:TOIEBA_TEST) { Read-Host 'Enter で閉じます' }; exit 1
}
$web = [IO.Path]::GetFullPath((Join-Path $here 'web')); $base = 'http://localhost:8767/monooki/toieba/'
$http = New-Object Net.HttpListener; $http.Prefixes.Add('http://localhost:8767/'); $http.Start()
$types = @{ '.html'='text/html; charset=utf-8'; '.js'='text/javascript; charset=utf-8'; '.css'='text/css; charset=utf-8'; '.png'='image/png'; '.webmanifest'='application/manifest+json' }
$app = Start-Process (Join-Path $here 'Toieba.exe') -ArgumentList '--url', $base, '--show' -PassThru
Write-Host 'お試し版のトイエバを開きました。終わるときは、右下のアイコンの「終了」を押してください。この窓は開いたままで大丈夫です。'
try {
  $wait = $http.GetContextAsync()
  while (-not $app.HasExited) {
    if (-not $wait.Wait(500)) { continue }
    $c = $wait.Result; $wait = $http.GetContextAsync(); $r = $c.Response
    try {
      $name = $c.Request.Url.AbsolutePath -replace '^/monooki/toieba/', ''; if ($name -eq '') { $name = 'index.html' }
      $file = Join-Path $web $name
      # web フォルダの中の、決まったファイルだけを返す
      if ($name -match '^[\w.-]+$' -and (Test-Path -LiteralPath $file -PathType Leaf)) {
        $b = [IO.File]::ReadAllBytes($file); $r.ContentType = $types[[IO.Path]::GetExtension($file)]; $r.Headers.Add('Cache-Control', 'no-store'); $r.ContentLength64 = $b.Length; $r.OutputStream.Write($b, 0, $b.Length)
      } else { $r.StatusCode = 404 }
    } catch {} finally { try { $r.Close() } catch {} }
  }
} finally { $http.Stop() }

# GitHub で「Publish release」を押したあとに使う。ホームページを、公開した版に合わせる。
#   powershell -ExecutionPolicy Bypass -File pack\site.ps1
# ・ダウンロードページと紹介ページの番号とリンクを書きかえる
# ・更新履歴のページに、この版を足す (中身は pack\notes.md から)
# ・version.json を 2 つ置く (これをホームページに上げると、使っている人に更新のお知らせが出る)
# ホームページのフォルダが toieba のとなりの portfolio でないときは、-Site で場所を書く。
param([string]$Site = "$PSScriptRoot\..\..\portfolio")
$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = 'Tls12'
function Stop-With($text) { Write-Host $text -ForegroundColor Red; exit 1 }

$version = ([xml][IO.File]::ReadAllText("$PSScriptRoot\..\Directory.Build.props")).Project.PropertyGroup.Version
$root = "https://github.com/super-hiko14/toieba/releases/download/v$version"
if (-not (Test-Path "$Site\monooki\toieba-app\index.html")) { Stop-With "ホームページのフォルダが見つかりません: $Site`n-Site のあとに場所を書いてください。" }
$Site = (Resolve-Path $Site).Path

# 公開した版から homepage.zip を落とす。まだ下書きのうちは落とせない
$temp = Join-Path ([IO.Path]::GetTempPath()) "toieba-homepage-$PID"
New-Item -ItemType Directory $temp | Out-Null
try { Invoke-WebRequest "$root/homepage.zip" -OutFile "$temp\homepage.zip" -UseBasicParsing }
catch { Stop-With "v$version を落とせませんでした。GitHub で「Publish release」を押したか確かめてください。`n$_" }
Expand-Archive "$temp\homepage.zip" $temp
$got = ([IO.File]::ReadAllText("$temp\version.json") | ConvertFrom-Json).version
if ($got -ne $version) { Stop-With "落とした version.json の番号が $got です (v$version のはず)。" }

# ページの番号とリンク
$utf8 = New-Object Text.UTF8Encoding $false
function Edit-Page($path, $rules) {
    $old = [IO.File]::ReadAllText("$Site\$path"); $new = $old
    foreach ($r in $rules) { $new = [regex]::Replace($new, $r[0], $r[1]) }
    if ($new -ne $old) { [IO.File]::WriteAllText("$Site\$path", $new, $utf8); Write-Host "書きかえた: $path" }
}
Edit-Page 'monooki\toieba-app\index.html' @(@('/releases/download/v[\d.]+/', "/releases/download/v$version/"), @('<small>v[\d.]+ ·', "<small>v$version ·"))
Edit-Page 'toieba\index.html' @(, @('(class="ver">)v[\d.]+', "`${1}v$version"))
# 更新履歴。同じ版がもうあれば、入れかえる
$entry = [IO.File]::ReadAllText("$temp\changelog.html"); $mark = '<!-- 新しい版はここに入る -->'
$path = "$Site\toieba\changelog\index.html"; $page = [IO.File]::ReadAllText($path).Replace("`r`n", "`n")
$page = [regex]::Replace($page, "<article id=`"v$([regex]::Escape($version))`"[\s\S]*?</article>\n", '')
if (-not $page.Contains("$mark`n")) { Stop-With "更新履歴のページに「$mark」の行がありません。" }
[IO.File]::WriteAllText($path, $page.Replace("$mark`n", "$mark`n$entry"), $utf8)
Write-Host "足した: toieba\changelog\index.html に v$version"
Copy-Item "$temp\version.json" "$Site\monooki\toieba-app\version.json"
Copy-Item "$temp\version-toieba-windows.json" "$Site\monooki\toieba-windows\version.json"
Write-Host "置いた: monooki\toieba-app\version.json と monooki\toieba-windows\version.json (v$version)"

Write-Host "`nこのあと、ホームページのフォルダで次の 3 つを打つと、お知らせが届くようになります:" -ForegroundColor Green
Write-Host "cd `"$Site`"`ngit add monooki/toieba-app monooki/toieba-windows toieba`ngit commit -m `"toieba-app v$version`"`ngit push"

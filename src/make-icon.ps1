# toieba.ico を作り直す。アイコンを変えたいときだけ実行する。
#   powershell -ExecutionPolicy Bypass -File make-icon.ps1
# 元の絵はリポジトリ直下の icon.png (大きい絵) と icon_16_16.png (16x16 用に描いた絵)。
# 16x16 は icon_16_16.png をそのまま入れ、ほかの大きさは icon.png を縮めて作る。
# (icon.xcf は GIMP で編集するための元ファイルなので、ここでは使わない)
Add-Type -AssemblyName System.Drawing

$root = Split-Path $PSScriptRoot -Parent
$big = [System.Drawing.Image]::FromFile((Join-Path $root 'icon.png'))
$small = Join-Path $root 'icon_16_16.png'

$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256
$pngs = foreach ($s in $sizes) {
    if ($s -eq 16) { , [System.IO.File]::ReadAllBytes($small); continue }
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.InterpolationMode = 'HighQualityBicubic'
    $g.PixelOffsetMode = 'HighQuality'
    $g.CompositingQuality = 'HighQuality'
    $attr = New-Object System.Drawing.Imaging.ImageAttributes
    $attr.SetWrapMode('TileFlipXY')   # 縁がにじんで薄くならないように
    $g.DrawImage($big, (New-Object System.Drawing.Rectangle 0, 0, $s, $s), 0, 0, $big.Width, $big.Height, 'Pixel', $attr)
    $g.Dispose()

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    , $ms.ToArray()
}
$big.Dispose()

# ICO (PNG をそのまま格納する形式)
$out = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter $out
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]
    $w.Write([byte]($(if ($s -ge 256) { 0 } else { $s }))); $w.Write([byte]($(if ($s -ge 256) { 0 } else { $s })))
    $w.Write([byte]0); $w.Write([byte]0); $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$pngs[$i].Length); $w.Write([uint32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $w.Write($p) }
[System.IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'toieba.ico'), $out.ToArray())
"toieba.ico: $($out.Length) bytes"

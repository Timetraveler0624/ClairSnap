# 生成 assets/ClairSnap.ico：圆角炭灰底，两只对角的取景框角。
# 每个尺寸单独画（不是从大图缩小），小尺寸的线条才能落在整像素上、不发糊。
# 用法：powershell -ExecutionPolicy Bypass -File tools/make-icon.ps1

Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'assets\ClairSnap.ico'
New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null

function Draw-Icon([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $g.Clear([System.Drawing.Color]::Transparent)

    $k = $size / 32.0
    # 底板
    $inset = [Math]::Max(0.5, 1 * $k)
    $r = 7 * $k
    $w = $size - 2 * $inset
    $d = 2 * $r
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc($inset, $inset, $d, $d, 180, 90)
    $path.AddArc($inset + $w - $d, $inset, $d, $d, 270, 90)
    $path.AddArc($inset + $w - $d, $inset + $w - $d, $d, $d, 0, 90)
    $path.AddArc($inset, $inset + $w - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    $bg = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 52, 52, 52))
    $g.FillPath($bg, $path)

    # 取景框角
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 236, 236, 236)), ([Math]::Max(1.6, 2.6 * $k))
    $pen.StartCap = 'Round'; $pen.EndCap = 'Round'; $pen.LineJoin = 'Round'
    $p = { param($x, $y) New-Object System.Drawing.PointF ($x * $k), ($y * $k) }
    $g.DrawLines($pen, [System.Drawing.PointF[]]@((& $p 8 15), (& $p 8 8), (& $p 15 8)))
    $g.DrawLines($pen, [System.Drawing.PointF[]]@((& $p 24 17), (& $p 24 24), (& $p 17 24)))

    $g.Dispose()
    return $bmp
}

$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256
$pngs = foreach ($s in $sizes) {
    $bmp = Draw-Icon $s
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    , $ms.ToArray()
}

# ICO 文件：6 字节头 + 每张 16 字节目录 + PNG 数据（Vista 起所有尺寸都支持 PNG 条目）
$fs = [System.IO.File]::Create($out)
$bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]
    $dim = if ($s -ge 256) { 0 } else { $s }
    $bw.Write([byte]$dim); $bw.Write([byte]$dim); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([UInt16]1); $bw.Write([UInt16]32)
    $bw.Write([UInt32]$pngs[$i].Length); $bw.Write([UInt32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($png in $pngs) { $bw.Write($png) }
$bw.Close()
Write-Host "wrote $out"

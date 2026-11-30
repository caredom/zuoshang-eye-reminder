# 生成 左大人护眼提醒.ico（多尺寸，PNG 压缩）
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = Join-Path $root "左大人护眼提醒.ico"
$sizes = @(16, 24, 32, 48, 64, 128, 256)
$images = @()
$source = [System.Drawing.Bitmap]::FromFile((Join-Path $root "assets\zuoshang-idle-v2.png"))

try {
    $head = New-Object System.Drawing.Rectangle(337, 0, 536, 470)
    foreach ($s in $sizes) {
        $bmp = New-Object System.Drawing.Bitmap($s, $s, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $ms = New-Object System.IO.MemoryStream
        try {
            $g.Clear([System.Drawing.Color]::Transparent)
            $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            $margin = [int][Math]::Max(1, [Math]::Floor($s * 0.035))
            $width = $s - 2 * $margin
            $height = [int][Math]::Round($width * $head.Height / $head.Width)
            $target = New-Object System.Drawing.Rectangle($margin, [int][Math]::Floor(($s - $height) / 2), $width, $height)
            $g.DrawImage($source, $target, $head, [System.Drawing.GraphicsUnit]::Pixel)
            $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
            $images += , @($s, $ms.ToArray())
        }
        finally {
            $ms.Dispose()
            $g.Dispose()
            $bmp.Dispose()
        }
    }
}
finally {
    $source.Dispose()
}

$fs = [System.IO.File]::Create($out)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0)
$bw.Write([UInt16]1)
$bw.Write([UInt16]$images.Count)

$offset = 6 + 16 * $images.Count
foreach ($img in $images) {
    $s = [int]$img[0]
    $data = [byte[]]$img[1]
    $dim = if ($s -ge 256) { 0 } else { $s }
    $bw.Write([Byte]$dim)
    $bw.Write([Byte]$dim)
    $bw.Write([Byte]0)
    $bw.Write([Byte]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]32)
    $bw.Write([UInt32]$data.Length)
    $bw.Write([UInt32]$offset)
    $offset += $data.Length
}
foreach ($img in $images) {
    $bw.Write([byte[]]$img[1])
}
$bw.Close()

Write-Host ("OK -> " + $out + " (" + (Get-Item $out).Length + " bytes)") -ForegroundColor Green

<#
.SYNOPSIS
  Regenerates src/PadNav/Assets/padnav.ico (16-256 px) from simple vector shapes.
  Run from the repository root: pwsh ./build/make-icon.ps1
#>
[CmdletBinding()]
param([string]$OutFile = (Join-Path $PSScriptRoot '..\src\PadNav\Assets\padnav.ico'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

function New-RoundedRect([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function New-IconBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)
    $s = $size / 256.0

    # Green rounded tile
    $tile = New-RoundedRect (8 * $s) (8 * $s) (240 * $s) (240 * $s) (56 * $s)
    $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(34, 197, 94))), $tile)

    # Controller silhouette
    $dark = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(6, 24, 12))
    $body = New-RoundedRect (40 * $s) (82 * $s) (176 * $s) (84 * $s) (40 * $s)
    $g.FillPath($dark, $body)
    $g.FillEllipse($dark, 36 * $s, 104 * $s, 70 * $s, 86 * $s)
    $g.FillEllipse($dark, 150 * $s, 104 * $s, 70 * $s, 86 * $s)

    # D-pad and buttons
    $green = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(34, 197, 94))
    $g.FillRectangle($green, 66 * $s, 112 * $s, 36 * $s, 12 * $s)
    $g.FillRectangle($green, 78 * $s, 100 * $s, 12 * $s, 36 * $s)
    foreach ($b in @(@(170, 100), @(186, 116), @(154, 116), @(170, 132))) {
        $g.FillEllipse($green, ($b[0] - 7) * $s, ($b[1] - 7) * $s, 14 * $s, 14 * $s)
    }

    $g.Dispose()
    return $bmp
}

$sizes = 16, 24, 32, 48, 64, 128, 256
$images = foreach ($size in $sizes) {
    $bmp = New-IconBitmap $size
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    , $ms.ToArray()
}

# ICO container with PNG-compressed entries
New-Item -ItemType Directory -Force (Split-Path $OutFile) | Out-Null
$out = New-Object System.IO.BinaryWriter ([System.IO.File]::Create($OutFile))
$out.Write([uint16]0); $out.Write([uint16]1); $out.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dim = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
    $out.Write([byte]$dim); $out.Write([byte]$dim); $out.Write([byte]0); $out.Write([byte]0)
    $out.Write([uint16]1); $out.Write([uint16]32)
    $out.Write([uint32]$images[$i].Length); $out.Write([uint32]$offset)
    $offset += $images[$i].Length
}
foreach ($img in $images) { $out.Write($img) }
$out.Close()
Write-Host "Wrote $OutFile"

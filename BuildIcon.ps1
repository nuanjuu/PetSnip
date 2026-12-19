using namespace System.Drawing
using namespace System.Drawing.Drawing2D
using namespace System.Drawing.Imaging
using namespace System.IO
using namespace System.Runtime.InteropServices
param([switch]$Preview)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

function New-PetSnipBitmap([int]$Size) {
    # Draw in 64-unit vector coordinates. Slightly enlarge the eyes in the tray.
    $img = [Bitmap]::new($Size,$Size,[PixelFormat]::Format32bppArgb)
    $g = [Graphics]::FromImage($img)
    $g.SmoothingMode = [SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [PixelOffsetMode]::HighQuality
    $g.ScaleTransform($Size/64.0,$Size/64.0)
    $tile = [GraphicsPath]::new()
    $tile.AddArc(0,0,30,30,180,90)
    $tile.AddArc(34,0,30,30,270,90)
    $tile.AddArc(34,34,30,30,0,90)
    $tile.AddArc(0,34,30,30,90,90)
    $tile.CloseFigure()
    $gradient = [LinearGradientBrush]::new([Point]::new(13,0),[Point]::new(51,64),
        [Color]::FromArgb(0,164,180),[Color]::FromArgb(17,86,178))
    $g.FillPath($gradient,$tile)
    $frame = [GraphicsPath]::new()
    $frame.AddLine(10,20,10,14)
    $frame.AddArc(10,10,8,8,180,90)
    $frame.AddLine(14,10,20,10)
    $pen = [Pen]::new([Color]::White,4.6)
    $pen.StartCap = $pen.EndCap = [LineCap]::Round
    for ($i=0; $i -lt 4; $i++) {
        $g.DrawPath($pen,$frame)
        $g.TranslateTransform(64,0)
        $g.RotateTransform(90)
    }
    $cat = [GraphicsPath]::new()
    $cat.AddBezier(15,34,15,29,16,21,17,16)
    $cat.AddBezier(17,16,18,14,24,20,27,22)
    $cat.AddBezier(27,22,30,21,34,21,37,22)
    $cat.AddBezier(37,22,40,20,46,14,47,16)
    $cat.AddBezier(47,16,48,21,49,29,49,34)
    $cat.AddBezier(49,34,49,43,42,47,32,47)
    $cat.AddBezier(32,47,22,47,15,43,15,34)
    $cat.CloseFigure()
    $g.FillPath([Brushes]::White,$cat)
    $ink = [SolidBrush]::new([Color]::FromArgb(4,66,119))
    if ($Size -le 24) {
        $g.FillEllipse($ink,21,29,6,9)
        $g.FillEllipse($ink,37,29,6,9)
    } else {
        $g.FillEllipse($ink,22,29,5,8)
        $g.FillEllipse($ink,37,29,5,8)
        $g.FillEllipse($ink,30,36,4,3)
    }
    $g.Dispose(); $tile.Dispose(); $frame.Dispose(); $pen.Dispose()
    $cat.Dispose(); $ink.Dispose(); $gradient.Dispose()
    return $img
}

function ConvertTo-PetSnipIconFrame([Bitmap]$Image) {
    $size = $Image.Width
    $stream = [MemoryStream]::new()
    $w = [BinaryWriter]::new($stream)
    if ($size -eq 256) {
        $Image.Save($stream,[ImageFormat]::Png)
    } else {
        # Uncompressed 32-bit bottom-up BGRA, followed by a DWORD-aligned AND mask.
        $w.Write([int]40); $w.Write([int]$size); $w.Write([int](2*$size))
        $w.Write([uint16]1); $w.Write([uint16]32)
        $w.Write([int]0); $w.Write([int](4*$size*$size))
        $w.Write([byte[]]::new(16))
        $maskStride = [int](4*[Math]::Ceiling($size/32.0))
        $mask = [byte[]]::new($maskStride*$size)
        $data = $Image.LockBits([Rectangle]::new(0,0,$size,$size),
            [ImageLockMode]::ReadOnly,[PixelFormat]::Format32bppArgb)
        try {
            $row = [byte[]]::new(4*$size)
            for ($y=0; $y -lt $size; $y++) {
                $addr = [IntPtr]::Add($data.Scan0,($size-1-$y)*$data.Stride)
                [Marshal]::Copy($addr,$row,0,$row.Length)
                $w.Write($row)
                for ($x=0; $x -lt $size; $x++) {
                    if ($row[4*$x+3] -eq 0) {
                        $idx = $y*$maskStride+($x -shr 3)
                        $mask[$idx] = $mask[$idx] -bor (128 -shr ($x -band 7))
                    }
                }
            }
        } finally { $Image.UnlockBits($data) }
        $w.Write($mask)
    }
    $w.Flush()
    $bytes = $stream.ToArray()
    $w.Dispose(); $stream.Dispose()
    return ,$bytes
}

$sizes = @(16,24,32,48,64,256)
$frames = @{}
if ($Preview) {
    $sheet = [Bitmap]::new(508,280)
    $canvas = [Graphics]::FromImage($sheet)
    $canvas.Clear([Color]::FromArgb(35,36,46))
    $canvas.FillRectangle([Brushes]::White,0,140,234,140)
    $left = 8
}
foreach ($size in $sizes) {
    $img = New-PetSnipBitmap $size
    $frames[$size] = ConvertTo-PetSnipIconFrame $img
    if ($Preview) {
        if ($size -lt 256) {
            $canvas.DrawImageUnscaled($img,$left,(70-$size/2))
            $canvas.DrawImageUnscaled($img,$left,(210-$size/2))
            $left += $size+8
        } else { $canvas.DrawImageUnscaled($img,242,12) }
    }
    $img.Dispose()
}
if ($Preview) {
    $canvas.Dispose()
    $sheet.Save((Join-Path $PSScriptRoot 'IconPreview.png'),[ImageFormat]::Png)
    $sheet.Dispose()
}
$path = Join-Path $PSScriptRoot 'PetSnip.ico'
$w = [BinaryWriter]::new([File]::Create($path))
try {
    $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
    $pos = 6+16*$sizes.Count
    foreach ($size in $sizes) {
        $w.Write([byte]($size%256)); $w.Write([byte]($size%256))
        $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32)
        $w.Write([int]$frames[$size].Length); $w.Write([int]$pos)
        $pos += $frames[$size].Length
    }
    foreach ($size in $sizes) { $w.Write([byte[]]$frames[$size]) }
} finally { $w.Dispose() }
foreach ($size in $sizes) {
    $icon = [Icon]::new($path,$size,$size)
    try {
        if ($icon.Width -ne $size -or $icon.Height -ne $size) { throw "Bad icon frame $size" }
        Write-Output "Verified $size x $size"
    } finally { $icon.Dispose() }
}

<#
.SYNOPSIS
    Generates src\Bookmarker\bookmarker.ico: the bookmark ribbon of the page favicon on the page's
    dark background, drawn separately at 16, 20, 24, 32, 48 and 256 px so it stays crisp at the
    small sizes the tray and the title bar use.
    The .ico is committed; run this only to change the design.
#>

Add-Type -AssemblyName System.Drawing

$sizes  = 16, 20, 24, 32, 48, 256
$output = Join-Path (Split-Path $PSScriptRoot -Parent) "src\Bookmarker\bookmarker.ico"

$background = [System.Drawing.ColorTranslator]::FromHtml("#16181d")  # template.html --bg
$accent     = [System.Drawing.ColorTranslator]::FromHtml("#3fd7d6")  # template.html --accent

function New-IconPng([int] $size) {
    $bitmap   = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.Clear([System.Drawing.Color]::Transparent)

    # Rounded square background.
    $radius = [single] ($size / 5)
    $d      = $radius * 2
    $edge   = [single] ($size - 1)
    $square = New-Object System.Drawing.Drawing2D.GraphicsPath
    $square.AddArc(0, 0, $d, $d, 180, 90)
    $square.AddArc($edge - $d, 0, $d, $d, 270, 90)
    $square.AddArc($edge - $d, $edge - $d, $d, $d, 0, 90)
    $square.AddArc(0, $edge - $d, $d, $d, 90, 90)
    $square.CloseFigure()
    $graphics.FillPath((New-Object System.Drawing.SolidBrush $background), $square)

    # The ribbon is the page favicon's path (M3 1h10v14l-5-4-5 4Z on a 16 grid), scaled to the size.
    $scale  = [single] ($size / 16)
    $ribbon = [System.Drawing.PointF[]] @(
        (New-Object System.Drawing.PointF (3 * $scale), (1 * $scale)),
        (New-Object System.Drawing.PointF (13 * $scale), (1 * $scale)),
        (New-Object System.Drawing.PointF (13 * $scale), (15 * $scale)),
        (New-Object System.Drawing.PointF (8 * $scale), (11 * $scale)),
        (New-Object System.Drawing.PointF (3 * $scale), (15 * $scale)))
    $graphics.FillPolygon((New-Object System.Drawing.SolidBrush $accent), $ribbon)

    $stream = New-Object System.IO.MemoryStream
    $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $bitmap.Dispose()
    , $stream.ToArray()
}

$images = foreach ($size in $sizes) { , (New-IconPng $size) }

# ICO container: header, one directory entry per image, then the PNG data.
$stream = New-Object System.IO.MemoryStream
$writer = New-Object System.IO.BinaryWriter $stream
$writer.Write([uint16] 0)               # reserved
$writer.Write([uint16] 1)               # type: icon
$writer.Write([uint16] $sizes.Count)

$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $size = $sizes[$i]
    $writer.Write([byte] $(if ($size -ge 256) { 0 } else { $size }))   # width, 0 means 256
    $writer.Write([byte] $(if ($size -ge 256) { 0 } else { $size }))   # height
    $writer.Write([byte] 0)             # palette
    $writer.Write([byte] 0)             # reserved
    $writer.Write([uint16] 1)           # colour planes
    $writer.Write([uint16] 32)          # bits per pixel
    $writer.Write([uint32] $images[$i].Length)
    $writer.Write([uint32] $offset)
    $offset += $images[$i].Length
}
foreach ($image in $images) { $writer.Write([byte[]] $image) }
$writer.Flush()

[System.IO.File]::WriteAllBytes($output, $stream.ToArray())
Write-Host "Wrote $output ($($stream.Length) bytes, sizes: $($sizes -join ', '))"

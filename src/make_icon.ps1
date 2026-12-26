param(
    [string]$OutputPath = (Join-Path $PSScriptRoot "TodoApp.ico")
)

Add-Type -AssemblyName System.Drawing

function New-RoundedRectPath {
    param([float]$x, [float]$y, [float]$w, [float]$h, [float]$r)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2.0
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Render-IconPng {
    param([int]$size)
    $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $pad = [float]($size * 0.06)
    $w = [float]($size - $pad * 2.0)
    $r = [float]($w * 0.24)
    $rectPath = New-RoundedRectPath -x $pad -y $pad -w $w -h $w -r $r

    $gradStart = [System.Drawing.Color]::FromArgb(255, 59, 130, 246)  # #3B82F6
    $gradEnd = [System.Drawing.Color]::FromArgb(255, 29, 78, 216)     # #1D4ED8
    $rect = New-Object System.Drawing.RectangleF $pad, $pad, $w, $w
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, $gradStart, $gradEnd, 45.0
    $g.FillPath($brush, $rectPath)

    # Crisp subtle inner highlight stroke
    if ($size -ge 32) {
        $highlightPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(55, 255, 255, 255)), ([float][Math]::Max(1.0, $size * 0.02))
        $innerPad = $pad + ([float][Math]::Max(0.5, $size * 0.015))
        $innerW = $w - ([float][Math]::Max(1.0, $size * 0.03))
        $innerPath = New-RoundedRectPath -x $innerPad -y $innerPad -w $innerW -h $innerW -r ($r * 0.92)
        $g.DrawPath($highlightPen, $innerPath)
        $highlightPen.Dispose()
        $innerPath.Dispose()
    }

    # Crisp white checkmark
    $penWidth = [float][Math]::Max(1.8, $size * 0.115)
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), $penWidth
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round

    $p1 = New-Object System.Drawing.PointF ([float]($size * 0.28)), ([float]($size * 0.52))
    $p2 = New-Object System.Drawing.PointF ([float]($size * 0.44)), ([float]($size * 0.68))
    $p3 = New-Object System.Drawing.PointF ([float]($size * 0.73)), ([float]($size * 0.34))
    $pts = [System.Drawing.PointF[]]@($p1, $p2, $p3)
    $g.DrawLines($pen, $pts)

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bytes = $ms.ToArray()

    $ms.Dispose()
    $pen.Dispose()
    $brush.Dispose()
    $rectPath.Dispose()
    $g.Dispose()
    $bmp.Dispose()
    return ,$bytes
}

$sizes = @(16, 24, 32, 48, 64, 256)
$images = @()
foreach ($s in $sizes) {
    $images += ,@($s, (Render-IconPng -size $s))
}

$out = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter $out

# ICONDIR header
$bw.Write([uint16]0)             # reserved
$bw.Write([uint16]1)             # type = 1 (icon)
$bw.Write([uint16]$images.Count) # image count

$offset = 6 + (16 * $images.Count)
foreach ($entry in $images) {
    $s = [int]$entry[0]
    $data = [byte[]]$entry[1]
    $dim = if ($s -ge 256) { [byte]0 } else { [byte]$s }
    $bw.Write($dim)              # width
    $bw.Write($dim)              # height
    $bw.Write([byte]0)           # color count
    $bw.Write([byte]0)           # reserved
    $bw.Write([uint16]1)         # planes
    $bw.Write([uint16]32)        # bit count
    $bw.Write([uint32]$data.Length)
    $bw.Write([uint32]$offset)
    $offset += $data.Length
}

foreach ($entry in $images) {
    $data = [byte[]]$entry[1]
    $bw.Write($data)
}

$bw.Flush()
[System.IO.File]::WriteAllBytes($OutputPath, $out.ToArray())
$bw.Dispose()
$out.Dispose()

Write-Host "Generated icon: $OutputPath ($((Get-Item $OutputPath).Length) bytes)"

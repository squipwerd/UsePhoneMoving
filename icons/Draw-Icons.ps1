# Draws wasd.png and mouse.png in the style of the game's own key hints, at 4 pixels per canvas unit.
Add-Type -AssemblyName System.Drawing
$key = [Drawing.Color]::FromArgb(255, 56, 56, 56); $ink = [Drawing.Color]::FromArgb(255, 240, 240, 240)
function New-RoundedPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object Drawing.Drawing2D.GraphicsPath; $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90); $p.CloseFigure(); $p
}
function New-Canvas([int]$w, [int]$h) {
    $script:bmp = New-Object Drawing.Bitmap $w, $h; $script:g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.TextRenderingHint = 'AntiAliasGridFit'
}
# Three 24-unit keys with 4-unit gaps: 80 x 52
New-Canvas 320 208
$font = New-Object Drawing.Font 'Segoe UI', 58, ([Drawing.FontStyle]::Bold), 'Pixel'
$centre = New-Object Drawing.StringFormat; $centre.Alignment = 'Center'; $centre.LineAlignment = 'Center'
foreach ($k in @('W', 112, 0), @('A', 0, 112), @('S', 112, 112), @('D', 224, 112)) {
    $g.FillPath((New-Object Drawing.SolidBrush $key), (New-RoundedPath $k[1] $k[2] 96 96 18))
    $g.DrawString($k[0], $font, (New-Object Drawing.SolidBrush $ink), (New-Object Drawing.RectangleF $k[1], ($k[2] - 2), 96, 96), $centre)
}
$bmp.Save("$PSScriptRoot\wasd.png"); $g.Dispose(); $bmp.Dispose()
# Mouse with the middle button lit: 28 x 42
New-Canvas 112 168
$g.FillPath((New-Object Drawing.SolidBrush $key), (New-RoundedPath 4 4 104 160 50))
$line = New-Object Drawing.Pen $ink, 6
$g.DrawPath($line, (New-RoundedPath 4 4 104 160 50))
$g.DrawLine($line, 56, 4, 56, 24); $g.DrawLine($line, 4, 76, 108, 76)
$g.FillPath((New-Object Drawing.SolidBrush $ink), (New-RoundedPath 44 24 24 40 11))
$bmp.Save("$PSScriptRoot\mouse.png"); $g.Dispose(); $bmp.Dispose()

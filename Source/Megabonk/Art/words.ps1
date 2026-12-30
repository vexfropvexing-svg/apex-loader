# Draws the comic hit words with our own font: 256 x 128 pictures word0.png to word7.png.
param([string]$Out)
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force $Out | Out-Null
$fonts = New-Object Drawing.Text.PrivateFontCollection
$fonts.AddFontFile("$PSScriptRoot\..\..\BlenderSource\Fonts\Oswald-Bold.ttf")
$family = $fonts.Families[0]
$list = @(@('BONK!', 'FFF27A', 'FF9A1E', '3A0A2A'), @('POW!', 'FFFFFF', 'FF5A6E', '3A0A1A'), @('BAM!', 'FFD9F4', 'FF4FC0', '2A0A3A'), @('OOF!', 'E8FFD0', '5AD04A', '0A2A1A'),
          @('ZAP!', 'FFFFFF', '4FD8FF', '0A1A4A'), @('YEET', 'FFF0C0', 'FF7A2E', '3A1408'), @('K.O.', 'FFFFFF', 'FFC22E', '4A1408'), @('CRACK', 'FFFFFF', '9A7BFF', '1A0A4A'))
function Tone([string]$h) { [Drawing.Color]::FromArgb(255, [Convert]::ToInt32($h.Substring(0, 2), 16), [Convert]::ToInt32($h.Substring(2, 2), 16), [Convert]::ToInt32($h.Substring(4, 2), 16)) }
for ($i = 0; $i -lt $list.Count; $i++) {
    $w = $list[$i]; $b = New-Object Drawing.Bitmap 256, 128, ([Drawing.Imaging.PixelFormat]::Format32bppArgb); $g = [Drawing.Graphics]::FromImage($b)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
    $p = New-Object Drawing.Drawing2D.GraphicsPath; $p.AddString($w[0], $family, [int][Drawing.FontStyle]::Bold, 100, (New-Object Drawing.PointF 0, 0), [Drawing.StringFormat]::GenericTypographic)
    $r = $p.GetBounds(); $s = [math]::Min(212 / $r.Width, 84 / $r.Height)
    $m = New-Object Drawing.Drawing2D.Matrix; $m.Translate(128, 64); $m.Rotate(-6); $m.Shear(-0.14, 0); $m.Scale($s, $s); $m.Translate(-($r.X + $r.Width / 2), -($r.Y + $r.Height / 2)); $p.Transform($m)
    $dark = New-Object Drawing.Pen (Tone $w[3]), 15; $dark.LineJoin = 'Round'; $light = New-Object Drawing.Pen ([Drawing.Color]::White), 5; $light.LineJoin = 'Round'
    $g.DrawPath($dark, $p); $g.DrawPath($light, $p)
    $fill = New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.Point 0, 18), (New-Object Drawing.Point 0, 112), (Tone $w[1]), (Tone $w[2]); $g.FillPath($fill, $p)
    $g.Dispose(); $b.Save("$Out\word$i.png"); $b.Dispose()
}
"$($list.Count) words"

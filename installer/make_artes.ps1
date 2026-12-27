# Generates high-DPI blue-obsidian Inno Setup 7 artwork for Translate Modal.
# Keeps all files inside D:\Peta-Discord-Translator\installer\artes (never writes to C:).

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$projRoot = Split-Path -Parent $root
$outDir = Join-Path $root 'artes'
$chibiPath = Join-Path $projRoot 'Assets\chibi-translate.png'

if (!(Test-Path $chibiPath)) { throw "Missing chibi-translate.png at $chibiPath" }
New-Item -ItemType Directory -Path $outDir -Force | Out-Null

function New-RoundedRectPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Save-Resized([System.Drawing.Bitmap]$master, [int]$w, [int]$h, [string]$fileName) {
    $bmp = New-Object System.Drawing.Bitmap($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.DrawImage($master, 0, 0, $w, $h)
    $g.Dispose()
    $bmp.Save((Join-Path $outDir $fileName), [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

function Draw-RadialGlow([System.Drawing.Graphics]$g, [float]$cx, [float]$cy, [float]$rx, [float]$ry, [System.Drawing.Color]$centerColor) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddEllipse($cx - $rx, $cy - $ry, $rx * 2, $ry * 2)
    $pgb = New-Object System.Drawing.Drawing2D.PathGradientBrush($path)
    $pgb.CenterPoint = New-Object System.Drawing.PointF($cx, $cy)
    $pgb.CenterColor = $centerColor
    $pgb.SurroundColors = @([System.Drawing.Color]::FromArgb(0, $centerColor.R, $centerColor.G, $centerColor.B))
    $g.FillPath($pgb, $path)
    $pgb.Dispose()
    $path.Dispose()
}

$chibi = [System.Drawing.Image]::FromFile($chibiPath)

# ---------------- 1. LATERAL (master 1068x2044 -> 202x387, 336x643, 430x823, 534x1022) ----------------
$lw = 1068; $lh = 2044
$lat = New-Object System.Drawing.Bitmap($lw, $lh, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($lat)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit

# Base obsidian-blue gradient
$bgRect = New-Object System.Drawing.Rectangle(0, 0, $lw, $lh)
$bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    $bgRect,
    [System.Drawing.Color]::FromArgb(255, 13, 21, 38),
    [System.Drawing.Color]::FromArgb(255, 8, 12, 18),
    90.0
)
$g.FillRectangle($bgBrush, $bgRect)
$bgBrush.Dispose()

# Calm overhead blue glow + subtle emerald glow behind badge area
Draw-RadialGlow $g ($lw * 0.50) ($lh * 0.36) ($lw * 0.78) ($lh * 0.32) ([System.Drawing.Color]::FromArgb(92, 78, 128, 232))
Draw-RadialGlow $g ($lw * 0.65) ($lh * 0.53) ($lw * 0.52) ($lh * 0.18) ([System.Drawing.Color]::FromArgb(34, 44, 168, 97))
Draw-RadialGlow $g ($lw * 0.25) ($lh * 0.90) ($lw * 0.60) ($lh * 0.22) ([System.Drawing.Color]::FromArgb(42, 62, 108, 198))

# Subtle right hairline separator
$sepPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(52, 148, 182, 245), 3)
$g.DrawLine($sepPen, $lw - 2, 0, $lw - 2, $lh)
$sepPen.Dispose()

# Elegant thin inner card frame
$framePath = New-RoundedRectPath 56 56 ($lw - 112) ($lh - 112) 44
$framePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(44, 150, 184, 245), 3)
$g.DrawPath($framePen, $framePath)
$framePen.Dispose()
$framePath.Dispose()

# Top minimal version badge
$pillW = 300; $pillH = 68; $pillX = ($lw - $pillW) / 2; $pillY = 148
$pillPath = New-RoundedRectPath $pillX $pillY $pillW $pillH 34
$pillFill = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(140, 15, 22, 36))
$pillPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(72, 110, 155, 242), 3)
$g.FillPath($pillFill, $pillPath)
$g.DrawPath($pillPen, $pillPath)
$dotBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 44, 168, 97))
$g.FillEllipse($dotBrush, ($pillX + 34), ($pillY + 23), 22, 22)
$dotBrush.Dispose()
$verFont = New-Object System.Drawing.Font('Segoe UI', 24, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$verBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(230, 197, 208, 226))
$sfCenter = New-Object System.Drawing.StringFormat
$sfCenter.Alignment = [System.Drawing.StringAlignment]::Center
$sfCenter.LineAlignment = [System.Drawing.StringAlignment]::Center
$g.DrawString('WIN 10/11 · x64', $verFont, $verBrush, [System.Drawing.RectangleF]::new($pillX + 54, $pillY, $pillW - 70, $pillH), $sfCenter)
$verFont.Dispose(); $verBrush.Dispose(); $pillFill.Dispose(); $pillPen.Dispose(); $pillPath.Dispose()

# Subtle glowing circular halo + Chibi Translate mascot
$haloCx = $lw / 2; $haloCy = 760; $haloR = 320
$haloBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(30, 110, 155, 242))
$g.FillEllipse($haloBrush, $haloCx - $haloR, $haloCy - $haloR, $haloR * 2, $haloR * 2)
$haloBrush.Dispose()
$haloPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(70, 110, 155, 242), 3)
$g.DrawEllipse($haloPen, $haloCx - $haloR, $haloCy - $haloR, $haloR * 2, $haloR * 2)
$haloPen.Dispose()

# Fit chibi keeping aspect ratio
$maxC = 640
$ratio = [Math]::Min($maxC / $chibi.Width, $maxC / $chibi.Height)
$cw = $chibi.Width * $ratio
$ch = $chibi.Height * $ratio
$g.DrawImage($chibi, ($lw - $cw) / 2, $haloCy - ($ch / 2), $cw, $ch)

# Wordmark
$titleFont = New-Object System.Drawing.Font('Segoe UI', 92, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$subFont = New-Object System.Drawing.Font('Segoe UI', 42, [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
$tagFont = New-Object System.Drawing.Font('Segoe UI', 30, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$inkBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 237, 242, 249))
$mutedBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(220, 152, 166, 190))
$blueBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(235, 110, 155, 242))

$g.DrawString('Translate', $titleFont, $inkBrush, [System.Drawing.RectangleF]::new(0, 1210, $lw, 118), $sfCenter)
$g.DrawString('Modal', $titleFont, $blueBrush, [System.Drawing.RectangleF]::new(0, 1310, $lw, 118), $sfCenter)

# Short subtle divider line
$divPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(120, 44, 168, 97), 6)
$g.DrawLine($divPen, ($lw / 2) - 92, 1480, ($lw / 2) + 92, 1480)
$divPen.Dispose()

$g.DrawString('Discord · WhatsApp · Messenger', $subFont, $mutedBrush, [System.Drawing.RectangleF]::new(40, 1526, $lw - 80, 74), $sfCenter)

# Bottom brand signature
$g.DrawString('PETA LEGEND', $tagFont, $mutedBrush, [System.Drawing.RectangleF]::new(0, 1810, $lw, 52), $sfCenter)

$titleFont.Dispose(); $subFont.Dispose(); $tagFont.Dispose()
$inkBrush.Dispose(); $mutedBrush.Dispose(); $blueBrush.Dispose()
$sfCenter.Dispose(); $g.Dispose()

Save-Resized $lat 202 387 'lateral-202.png'
Save-Resized $lat 336 643 'lateral-336.png'
Save-Resized $lat 430 823 'lateral-430.png'
Save-Resized $lat 534 1022 'lateral-534.png'
$lat.Dispose()

# ---------------- 2. FUNDO (master 1630x1181 -> 596x432, 994x720, 1272x921, 1630x1181) ----------------
$fw = 1630; $fh = 1181
$bg = New-Object System.Drawing.Bitmap($fw, $fh, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($bg)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic

$fRect = New-Object System.Drawing.Rectangle(0, 0, $fw, $fh)
$fBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    $fRect,
    [System.Drawing.Color]::FromArgb(255, 11, 15, 24),
    [System.Drawing.Color]::FromArgb(255, 8, 11, 16),
    135.0
)
$g.FillRectangle($fBrush, $fRect)
$fBrush.Dispose()

Draw-RadialGlow $g ($fw * 0.22) ($fh * 0.08) ($fw * 0.58) ($fh * 0.52) ([System.Drawing.Color]::FromArgb(52, 78, 118, 212))
Draw-RadialGlow $g ($fw * 0.88) ($fh * 0.86) ($fw * 0.45) ($fh * 0.45) ([System.Drawing.Color]::FromArgb(24, 44, 168, 97))

# Ultra-subtle low-opacity chibi watermark on bottom-right so inner pages stay calm & readable
$cm = New-Object System.Drawing.Imaging.ColorMatrix
$cm.Matrix33 = 0.06
$ia = New-Object System.Drawing.Imaging.ImageAttributes
$ia.SetColorMatrix($cm, [System.Drawing.Imaging.ColorMatrixFlag]::Default, [System.Drawing.Imaging.ColorAdjustType]::Bitmap)
$wmSize = 540
$wmRatio = [Math]::Min($wmSize / $chibi.Width, $wmSize / $chibi.Height)
$ww = [int]($chibi.Width * $wmRatio)
$wh = [int]($chibi.Height * $wmRatio)
$destRect = New-Object System.Drawing.Rectangle(($fw - $ww - 40), ($fh - $wh + 40), $ww, $wh)
$g.DrawImage($chibi, $destRect, 0, 0, $chibi.Width, $chibi.Height, [System.Drawing.GraphicsUnit]::Pixel, $ia)
$ia.Dispose()
$g.Dispose()

Save-Resized $bg 596 432 'fundo-596.png'
Save-Resized $bg 994 720 'fundo-994.png'
Save-Resized $bg 1272 921 'fundo-1272.png'
Save-Resized $bg 1630 1181 'fundo-1630.png'
$bg.Dispose()

# ---------------- 3. SELO (master 318x318 -> 58, 97, 124, 159) ----------------
# chibi-translate.png already has its own rounded-square frame, so render it clean with no double box.
$sw = 318
$selo = New-Object System.Drawing.Bitmap($sw, $sw, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($selo)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.Clear([System.Drawing.Color]::Transparent)

$scSize = 294
$scRatio = [Math]::Min($scSize / $chibi.Width, $scSize / $chibi.Height)
$scw = $chibi.Width * $scRatio
$sch = $chibi.Height * $scRatio
$g.DrawImage($chibi, ($sw - $scw) / 2, ($sw - $sch) / 2, $scw, $sch)
$g.Dispose()

Save-Resized $selo 58 58 'selo-58.png'
Save-Resized $selo 97 97 'selo-97.png'
Save-Resized $selo 124 124 'selo-124.png'
Save-Resized $selo 159 159 'selo-159.png'
$selo.Dispose()

$chibi.Dispose()
Write-Host "Generated 12 Inno Setup 7 artwork PNGs in $outDir"

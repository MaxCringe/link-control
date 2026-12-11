param(
    [string]$OutDir = (Join-Path $PSScriptRoot "Assets")
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

function New-RoundedPath {
    param([single]$X, [single]$Y, [single]$W, [single]$H, [single]$R)
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $R * 2
    $p.AddArc($X, $Y, $d, $d, 180, 90)
    $p.AddArc($X + $W - $d, $Y, $d, $d, 270, 90)
    $p.AddArc($X + $W - $d, $Y + $H - $d, $d, $d, 0, 90)
    $p.AddArc($X, $Y + $H - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function New-LiquidIcon {
    param([string]$Path, [int]$Width, [int]$Height)

    $bmp = New-Object System.Drawing.Bitmap($Width, $Height)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.Clear([System.Drawing.Color]::Transparent)

    $pad = [single]([Math]::Min($Width, $Height) * 0.04)
    $radius = [single]([Math]::Min($Width, $Height) * 0.22)
    $rect = New-RoundedPath $pad $pad ($Width - $pad * 2) ($Height - $pad * 2) $radius

    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(0, 0)),
        (New-Object System.Drawing.Point($Width, $Height)),
        [System.Drawing.Color]::FromArgb(255, 122, 170, 255),
        [System.Drawing.Color]::FromArgb(255, 12, 30, 70))
    $blend = New-Object System.Drawing.Drawing2D.ColorBlend(3)
    $blend.Colors = @(
        [System.Drawing.Color]::FromArgb(255, 118, 166, 255),
        [System.Drawing.Color]::FromArgb(255, 48, 102, 226),
        [System.Drawing.Color]::FromArgb(255, 9, 22, 54)
    )
    $blend.Positions = @(0.0, 0.45, 1.0)
    $brush.InterpolationColors = $blend
    $g.FillPath($brush, $rect)

    $inner = New-RoundedPath ($pad + 1.5) ($pad + 1.5) ($Width - $pad * 2 - 3) ($Height - $pad * 2 - 3) ($radius - 1)
    $highlight = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(0, 0)),
        (New-Object System.Drawing.Point(0, $Height)),
        [System.Drawing.Color]::FromArgb(90, 255, 255, 255),
        [System.Drawing.Color]::FromArgb(0, 255, 255, 255))
    $g.FillPath($highlight, $inner)
    $g.DrawPath((New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(120, 190, 215, 255), [single]([Math]::Max(1, $Width * 0.012)))), $rect)

    $unit = [single]([Math]::Min($Width, $Height))
    $pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(235, 226, 240, 255), [single]($unit * 0.072))
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round

    $cx = $Width / 2.0
    $cy = $Height / 2.0
    $r = $unit * 0.19
    $g.DrawArc($pen, [single]($cx - $r), [single]($cy - $r * 1.35), [single]($r * 1.7), [single]($r * 1.7), 300, 200)
    $g.DrawArc($pen, [single]($cx - $r * 0.7), [single]($cy - $r * 0.35), [single]($r * 1.7), [single]($r * 1.7), 120, 200)

    $pen.Dispose()
    $brush.Dispose()
    $highlight.Dispose()
    $g.Dispose()

    $bmp.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Output ("asset: " + $Path)
}

New-LiquidIcon (Join-Path $OutDir "Square44x44Logo.png") 44 44
New-LiquidIcon (Join-Path $OutDir "Square71x71Logo.png") 71 71
New-LiquidIcon (Join-Path $OutDir "Square150x150Logo.png") 150 150
New-LiquidIcon (Join-Path $OutDir "Square310x310Logo.png") 310 310
New-LiquidIcon (Join-Path $OutDir "Wide310x150Logo.png") 310 150
New-LiquidIcon (Join-Path $OutDir "StoreLogo.png") 50 50

Write-Output ("done: " + $OutDir)

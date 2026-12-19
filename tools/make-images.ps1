<#
.SYNOPSIS
    Draws the site's icons and its social preview image.

.DESCRIPTION
    Creates these files in src/Portfolio.Web/wwwroot:

      favicon.ico               16, 32 and 48 px (browser tabs and bookmarks)
      img/favicon-32.png        32 px
      img/apple-touch-icon.png  180 px (iPhone home screen)
      img/icon-192.png          192 px (Android home screen, see site.webmanifest)
      img/icon-512.png          512 px
      img/og-image.jpg          1200 x 630 px (the preview card when someone shares your link)

    The icon is a terracotta square with the first letter of your name.
    The preview image shows your name, role and website from Data/profile.json,
    so run this again after you change them.

    It uses System.Drawing, which comes with Windows PowerShell 5.1.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\tools\make-images.ps1

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\tools\make-images.ps1 -Tagline "C# | Blazor | Azure"
#>
[CmdletBinding()]
param(
    # The small line under your role on the preview image.
    [string] $Tagline = ('C#  {0}  ASP.NET Core  {0}  SQL Server' -f [char]0x00B7),

    # The letter on the icon. Leave it out to use the first letter of your name.
    [string] $Letter
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$repoRoot = Split-Path $PSScriptRoot -Parent
$webRoot  = Join-Path $repoRoot 'src\Portfolio.Web'
$wwwroot  = Join-Path $webRoot 'wwwroot'
$imgDir   = Join-Path $wwwroot 'img'
New-Item -ItemType Directory -Force $imgDir | Out-Null

# ------------------------------------------------------------------ Settings
# The same colours as wwwroot/css/site.css (section 1).
$paper      = [System.Drawing.ColorTranslator]::FromHtml('#f6f2ea')
$ink        = [System.Drawing.ColorTranslator]::FromHtml('#2b2620')
$muted      = [System.Drawing.ColorTranslator]::FromHtml('#675d52')
$border     = [System.Drawing.ColorTranslator]::FromHtml('#e2d9ca')
$terracotta = [System.Drawing.ColorTranslator]::FromHtml('#a5482a')
$cream      = [System.Drawing.ColorTranslator]::FromHtml('#fffaf4')

$serif = 'Palatino Linotype'    # the heading font Windows visitors see on the site
$sans  = 'Segoe UI'

# ------------------------------------------------------- Read profile.json
$json = Get-Content (Join-Path $webRoot 'Data\profile.json') -Raw -Encoding UTF8
$json = $json -replace '(?m)^\s*//.*$', ''        # ConvertFrom-Json can't read // comments...
$json = $json -replace ',(\s*[}\]])', '$1'        # ...or a comma before } or ]
$details = $json | ConvertFrom-Json

if (-not $Letter) { $Letter = $details.name.Substring(0, 1).ToUpper() }
$website = if ($details.website) { $details.website -replace '^https?://(www\.)?', '' -replace '/$', '' } else { '' }

# ------------------------------------------------------------------ Helpers
function New-Canvas([int] $Width, [int] $Height) {
    $bitmap = New-Object System.Drawing.Bitmap $Width, $Height
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $graphics.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAlias
    return $bitmap, $graphics
}

# A rectangle with rounded corners (radius 0 = square corners).
function New-RoundedRect([float] $X, [float] $Y, [float] $Width, [float] $Height, [float] $Radius) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    if ($Radius -le 0) {
        $path.AddRectangle((New-Object System.Drawing.RectangleF $X, $Y, $Width, $Height))
        return $path
    }
    $d = $Radius * 2
    $path.AddArc($X, $Y, $d, $d, 180, 90)
    $path.AddArc($X + $Width - $d, $Y, $d, $d, 270, 90)
    $path.AddArc($X + $Width - $d, $Y + $Height - $d, $d, $d, 0, 90)
    $path.AddArc($X, $Y + $Height - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

# The terracotta square with the letter, drawn at (X, Y) and Size pixels wide.
# The letter is drawn as a shape, so it can be centred exactly.
function Draw-Monogram($Graphics, [float] $X, [float] $Y, [float] $Size, [float] $CornerRadius) {
    $square = New-RoundedRect $X $Y $Size $Size $CornerRadius
    $brush = New-Object System.Drawing.SolidBrush $terracotta
    $Graphics.FillPath($brush, $square)

    $family = New-Object System.Drawing.FontFamily $serif
    $letterPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $letterPath.AddString($Letter, $family, [int][System.Drawing.FontStyle]::Bold, $Size * 0.84,
        (New-Object System.Drawing.PointF 0, 0), [System.Drawing.StringFormat]::GenericTypographic)

    $bounds = $letterPath.GetBounds()
    $move = New-Object System.Drawing.Drawing2D.Matrix
    $move.Translate($X + ($Size - $bounds.Width) / 2 - $bounds.X, $Y + ($Size - $bounds.Height) / 2 - $bounds.Y)
    $letterPath.Transform($move)

    $brush.Color = $cream
    $Graphics.FillPath($brush, $letterPath)

    $move.Dispose(); $letterPath.Dispose(); $family.Dispose(); $brush.Dispose(); $square.Dispose()
}

# One square icon. Rounded corners for browser tabs; square for iPhones, which round them themselves.
function New-Icon([int] $Size, [bool] $Rounded) {
    $bitmap, $graphics = New-Canvas $Size $Size
    $graphics.Clear([System.Drawing.Color]::Transparent)
    $radius = if ($Rounded) { $Size * 0.2 } else { 0 }
    Draw-Monogram $graphics 0 0 $Size $radius
    $graphics.Dispose()
    return $bitmap
}

function Save-Png([int] $Size, [bool] $Rounded, [string] $Path) {
    $bitmap = New-Icon $Size $Rounded
    $bitmap.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
}

# favicon.ico: one file holding several sizes. Each size is stored as PNG data,
# behind a small header that lists them (the ICO format allows this).
function Save-Ico([int[]] $Sizes, [string] $Path) {
    $frames = foreach ($size in $Sizes) {
        $bitmap = New-Icon $size $true
        $stream = New-Object System.IO.MemoryStream
        $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
        [pscustomobject]@{ Size = $size; Bytes = $stream.ToArray() }
        $stream.Dispose(); $bitmap.Dispose()
    }

    $file = New-Object System.IO.MemoryStream
    $writer = New-Object System.IO.BinaryWriter $file
    $writer.Write([UInt16]0); $writer.Write([UInt16]1); $writer.Write([UInt16]$frames.Count)   # header
    $offset = 6 + 16 * $frames.Count
    foreach ($frame in $frames) {                                                                # one entry per size
        $writer.Write([byte]$frame.Size); $writer.Write([byte]$frame.Size)
        $writer.Write([byte]0); $writer.Write([byte]0)
        $writer.Write([UInt16]1); $writer.Write([UInt16]32)
        $writer.Write([UInt32]$frame.Bytes.Length); $writer.Write([UInt32]$offset)
        $offset += $frame.Bytes.Length
    }
    foreach ($frame in $frames) { $writer.Write($frame.Bytes) }                                  # the images
    $writer.Flush()
    [System.IO.File]::WriteAllBytes($Path, $file.ToArray())
    $writer.Dispose()
}

# The preview card: paper background, monogram, name, role, tagline and website.
function Save-SocialImage([string] $Path) {
    $width = 1200; $height = 630; $left = 96
    $bitmap, $graphics = New-Canvas $width $height
    $graphics.Clear($paper)

    Draw-Monogram $graphics $left 92 72 14

    $px = [System.Drawing.GraphicsUnit]::Pixel
    $nameFont    = New-Object System.Drawing.Font $serif, 96, ([System.Drawing.FontStyle]::Bold), $px
    $roleFont    = New-Object System.Drawing.Font 'Segoe UI Semibold', 42, ([System.Drawing.FontStyle]::Regular), $px
    $taglineFont = New-Object System.Drawing.Font $sans, 32, ([System.Drawing.FontStyle]::Regular), $px
    $siteFont    = New-Object System.Drawing.Font 'Segoe UI Semibold', 30, ([System.Drawing.FontStyle]::Regular), $px

    $inkBrush = New-Object System.Drawing.SolidBrush $ink
    $accentBrush = New-Object System.Drawing.SolidBrush $terracotta
    $mutedBrush = New-Object System.Drawing.SolidBrush $muted

    # "Typographic" layout draws text without the extra space GDI+ normally adds on the left,
    # so the text lines up with the square above it.
    $layout = [System.Drawing.StringFormat]::GenericTypographic
    $graphics.DrawString($details.name, $nameFont, $inkBrush, $left, 228, $layout)
    $graphics.DrawString($details.role, $roleFont, $accentBrush, $left, 352, $layout)
    $graphics.DrawString($Tagline, $taglineFont, $mutedBrush, $left, 414, $layout)

    # A thin line above the website
    $pen = New-Object System.Drawing.Pen $border, 2
    $graphics.DrawLine($pen, $left, 500, ($width - $left), 500)
    $graphics.DrawString($website, $siteFont, $mutedBrush, $left, 530, $layout)

    $jpeg = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }
    $quality = New-Object System.Drawing.Imaging.EncoderParameters 1
    $quality.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), 90L
    $bitmap.Save($Path, $jpeg, $quality)

    foreach ($item in $pen, $inkBrush, $accentBrush, $mutedBrush, $nameFont, $roleFont, $taglineFont, $siteFont, $graphics, $bitmap) {
        $item.Dispose()
    }
}

# --------------------------------------------------------------------- Draw
Save-Ico @(16, 32, 48) (Join-Path $wwwroot 'favicon.ico')
Save-Png 32 $true (Join-Path $imgDir 'favicon-32.png')
Save-Png 180 $false (Join-Path $imgDir 'apple-touch-icon.png')
Save-Png 192 $true (Join-Path $imgDir 'icon-192.png')
Save-Png 512 $true (Join-Path $imgDir 'icon-512.png')
Save-SocialImage (Join-Path $imgDir 'og-image.jpg')

Write-Host 'Done. Created:' -ForegroundColor Green
foreach ($name in 'favicon.ico', 'img\favicon-32.png', 'img\apple-touch-icon.png', 'img\icon-192.png', 'img\icon-512.png', 'img\og-image.jpg') {
    $file = Get-Item (Join-Path $wwwroot $name)
    Write-Host ('  wwwroot\{0,-26} {1,6:N1} KB' -f $name, ($file.Length / 1KB))
}

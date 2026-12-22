<#
.SYNOPSIS
    Draws the site's icons, its social preview image and two LinkedIn banners.

.DESCRIPTION
    Creates these files in src/Portfolio.Web/wwwroot:

      favicon.ico               16, 32 and 48 px (browser tabs and bookmarks)
      img/favicon-32.png        32 px
      img/apple-touch-icon.png  180 px (iPhone home screen)
      img/icon-192.png          192 px (Android home screen, see site.webmanifest)
      img/icon-512.png          512 px
      img/og-image.jpg          1200 x 630 px (the preview card when someone shares your link)

    And these in docs/brand, which aren't part of the site:

      linkedin-banner.png       1584 x 396 px, the night picture (upload it to LinkedIn yourself)
      linkedin-banner-day.png   the same strip in the day colours

    The icon is a navy square with the first letter of your name.
    The preview image is the night version of the picture at the top of the home page
    (img/scene.svg) with your name, role and website from Data/profile.json on it,
    so run this again after you change them, or after you redraw the picture.

    The icons are drawn with System.Drawing, which comes with Windows PowerShell 5.1.
    The preview image and the banners are small web pages that Microsoft Edge (or Google
    Chrome) turns into pictures, the same way tools/export-cv.ps1 makes the CV PDFs.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\tools\make-images.ps1

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\tools\make-images.ps1 -Tagline "C# | Blazor | Azure"
#>
[CmdletBinding()]
param(
    # The small line under your role on the preview image.
    [string] $Tagline = ('ASP.NET Core  {0}  SQL Server  {0}  IT support' -f [char]0x00B7),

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
# The same colours as wwwroot/css/site.css (section 1): --accent and --on-accent.
$accent     = [System.Drawing.ColorTranslator]::FromHtml('#254473')
$onAccent   = [System.Drawing.ColorTranslator]::FromHtml('#f3f5f9')

$serif = 'Palatino Linotype'    # the heading font Windows visitors see on the site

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

# The navy square with the letter, drawn at (X, Y) and Size pixels wide.
# The letter is drawn as a shape, so it can be centred exactly.
function Draw-Monogram($Graphics, [float] $X, [float] $Y, [float] $Size, [float] $CornerRadius) {
    $square = New-RoundedRect $X $Y $Size $Size $CornerRadius
    $brush = New-Object System.Drawing.SolidBrush $accent
    $Graphics.FillPath($brush, $square)

    $family = New-Object System.Drawing.FontFamily $serif
    $letterPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $letterPath.AddString($Letter, $family, [int][System.Drawing.FontStyle]::Bold, $Size * 0.84,
        (New-Object System.Drawing.PointF 0, 0), [System.Drawing.StringFormat]::GenericTypographic)

    $bounds = $letterPath.GetBounds()
    $move = New-Object System.Drawing.Drawing2D.Matrix
    $move.Translate($X + ($Size - $bounds.Width) / 2 - $bounds.X, $Y + ($Size - $bounds.Height) / 2 - $bounds.Y)
    $letterPath.Transform($move)

    $brush.Color = $onAccent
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

# ------------------------------------------------ Pictures made from web pages
# The preview image and the LinkedIn banners are small web pages that the browser opens
# without a window and saves as a picture.
$browser = @(
    "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe",
    "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe",
    "$env:ProgramFiles\Google\Chrome\Application\chrome.exe",
    "${env:ProgramFiles(x86)}\Google\Chrome\Application\chrome.exe",
    "$env:LOCALAPPDATA\Google\Chrome\Application\chrome.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $browser) { throw 'Could not find Microsoft Edge or Google Chrome.' }

$scene = ([System.Uri](Join-Path $imgDir 'scene.svg')).AbsoluteUri   # file:///C:/.../scene.svg
$work  = Join-Path $env:TEMP 'portfolio-make-images'                 # a throwaway folder

# Text from profile.json goes into the pages, so "&" or "<" in it must be written as HTML
function Encode([string] $Text) { [System.Net.WebUtility]::HtmlEncode($Text) }

# Saves a web page (given as HTML text) as a PNG picture of Width x Height pixels.
# -Dark asks for the dark colours, so scene.svg draws its night version.
function Save-PagePicture([string] $Html, [int] $Width, [int] $Height, [string] $Path, [switch] $Dark) {
    New-Item -ItemType Directory -Force $work | Out-Null
    $pagePath = Join-Path $work 'page.html'
    [System.IO.File]::WriteAllText($pagePath, $Html, (New-Object System.Text.UTF8Encoding $false))
    Remove-Item $Path -ErrorAction SilentlyContinue

    $scheme  = if ($Dark) { 0 } else { 1 }                                # 0 means dark, 1 means light
    $browserProfile = Join-Path $work ('browser-' + [guid]::NewGuid().ToString('N'))   # a fresh browser profile each time
    $arguments = @(
        '--headless=new', '--disable-gpu', '--hide-scrollbars', '--no-first-run', '--no-default-browser-check',
        "`"--user-data-dir=$browserProfile`"", "--window-size=$Width,$Height", '--force-device-scale-factor=1',
        "--blink-settings=preferredColorScheme=$scheme", '--virtual-time-budget=3000',
        "`"--screenshot=$Path`"", ([System.Uri]$pagePath).AbsoluteUri
    )
    $shot = Start-Process $browser -ArgumentList $arguments -PassThru -WindowStyle Hidden
    if (-not $shot.WaitForExit(60000)) { $shot.Kill(); throw "The browser took too long to draw $Path." }
    if (-not (Test-Path $Path)) { throw "The browser finished, but didn't save $Path." }
}

# The preview card: the night version of img/scene.svg with your name, role, tagline and
# website on it, at 1200 x 630.
function Save-SocialImage([string] $Path) {
    # The colours are the dark-mode ones from site.css: --bg, --text, --accent and --text-muted.
    $page = @"
<!DOCTYPE html>
<html><head><meta charset="utf-8"><style>
  html, body { margin: 0; width: 1200px; height: 630px; overflow: hidden; background: #151b2c; }
  img { position: absolute; inset: 0; width: 100%; height: 100%; object-fit: cover; object-position: 100% 100%; }
  .text { position: absolute; left: 88px; top: 112px; color: #d5d8e2; }
  h1 { margin: 0; font: 700 96px/1.05 "$serif", Georgia, serif; }
  .role { margin: 24px 0 0; color: #9fb3e0; font: 600 42px "Segoe UI", sans-serif; }
  .tagline { margin: 16px 0 0; color: #a0a7b8; font: 30px "Segoe UI", sans-serif; }
  .site { position: absolute; left: 88px; bottom: 44px; margin: 0; color: #c3c8da; font: 600 28px "Segoe UI", sans-serif; }
</style></head><body>
  <img src="$scene" alt="">
  <div class="text">
    <h1>$(Encode $details.name)</h1>
    <p class="role">$(Encode $details.role)</p>
    <p class="tagline">$(Encode $Tagline)</p>
  </div>
  <p class="site">$(Encode $website)</p>
</body></html>
"@
    $png = Join-Path $work 'og-image.png'
    Save-PagePicture $page 1200 630 $png -Dark

    # Save it as a JPEG, which is much smaller than the PNG the browser made
    $image = [System.Drawing.Image]::FromFile($png)
    $jpeg = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }
    $quality = New-Object System.Drawing.Imaging.EncoderParameters 1
    $quality.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), 90L
    $image.Save($Path, $jpeg, $quality)
    $image.Dispose()
}

# A LinkedIn banner: just the picture, cropped to a strip at the size LinkedIn asks for.
# object-position picks the strip: "50% 0%" would be the top of the picture and "50% 100%"
# the bottom. 80% keeps the peaks, the lake and the trees.
function Save-Banner([string] $Path, [switch] $Dark) {
    $page = @"
<!DOCTYPE html>
<html><head><meta charset="utf-8"><style>
  html, body { margin: 0; width: 1584px; height: 396px; overflow: hidden; }
  img { display: block; width: 100%; height: 100%; object-fit: cover; object-position: 50% 80%; }
</style></head><body><img src="$scene" alt=""></body></html>
"@
    Save-PagePicture $page 1584 396 $Path -Dark:$Dark
}

# --------------------------------------------------------------------- Draw
Save-Ico @(16, 32, 48) (Join-Path $wwwroot 'favicon.ico')
Save-Png 32 $true (Join-Path $imgDir 'favicon-32.png')
Save-Png 180 $false (Join-Path $imgDir 'apple-touch-icon.png')
Save-Png 192 $true (Join-Path $imgDir 'icon-192.png')
Save-Png 512 $true (Join-Path $imgDir 'icon-512.png')
Save-SocialImage (Join-Path $imgDir 'og-image.jpg')

# The LinkedIn banners aren't part of the site, so they go in docs/brand. Upload one yourself.
$brandDir = Join-Path $repoRoot 'docs\brand'
New-Item -ItemType Directory -Force $brandDir | Out-Null
Save-Banner (Join-Path $brandDir 'linkedin-banner.png') -Dark
Save-Banner (Join-Path $brandDir 'linkedin-banner-day.png')

Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue

Write-Host 'Done. Created:' -ForegroundColor Green
$created = @(
    'src\Portfolio.Web\wwwroot\favicon.ico', 'src\Portfolio.Web\wwwroot\img\favicon-32.png',
    'src\Portfolio.Web\wwwroot\img\apple-touch-icon.png', 'src\Portfolio.Web\wwwroot\img\icon-192.png',
    'src\Portfolio.Web\wwwroot\img\icon-512.png', 'src\Portfolio.Web\wwwroot\img\og-image.jpg',
    'docs\brand\linkedin-banner.png', 'docs\brand\linkedin-banner-day.png'
)
foreach ($name in $created) {
    $file = Get-Item (Join-Path $repoRoot $name)
    Write-Host ('  {0,-52} {1,6:N1} KB' -f $name, ($file.Length / 1KB))
}

<#
.SYNOPSIS
    Saves the /cv page (and its other versions) as the downloadable CV PDFs.

.DESCRIPTION
    1. Starts the site on this computer (http://127.0.0.1:5287).
    2. Opens /cv in Microsoft Edge (or Google Chrome) without showing a window and
       prints it to PDF, just like pressing Ctrl+P and choosing "Save as PDF".
    3. Saves the PDF where "cvUrl" in Data/profile.json points,
       e.g. src/Portfolio.Web/wwwroot/files/tokelo-mashiane-cv.pdf.
       Does the same for every CV version with a "pdfUrl" (e.g. /cv/it-support).
    4. Stops the site again.

    Run it after changing anything that appears on the CV (profile.json or projects.json),
    then publish and upload the site as usual. It builds the site in Release mode, like
    publish.ps1, so it works even while the site is running in Visual Studio or
    "dotnet watch" (those use Debug mode, which keeps its own files locked).

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\tools\export-cv.ps1
#>
[CmdletBinding()]
param(
    # The port the site uses while the PDFs are made. Change it if 5287 is already in use.
    [int] $Port = 5287
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path $PSScriptRoot -Parent
$webRoot  = Join-Path $repoRoot 'src\Portfolio.Web'
$siteUrl  = "http://127.0.0.1:$Port"

function Stop-WithError([string] $Message) {
    Write-Host $Message -ForegroundColor Red
    exit 1
}

# ------------------------------------- 1. Which PDFs, and where do they go?
$json = Get-Content (Join-Path $webRoot 'Data\profile.json') -Raw -Encoding UTF8
$json = $json -replace '(?m)^\s*//.*$', ''        # ConvertFrom-Json can't read // comments...
$json = $json -replace ',(\s*[}\]])', '$1'        # ...or a comma before } or ]
$details = $json | ConvertFrom-Json

# The main CV, then every version that has a PDF: each is a page and the file to save it in.
$exports = @()
if ($details.cvUrl) {
    $exports += [pscustomobject]@{ Page = '/cv'; File = $details.cvUrl }
}
foreach ($version in @($details.cv.versions)) {
    if ($version.pdfUrl) {
        $exports += [pscustomobject]@{ Page = "/cv/$($version.slug)"; File = $version.pdfUrl }
    }
}
if ($exports.Count -eq 0) {
    Stop-WithError 'profile.json has no "cvUrl". Add one first, e.g. "cvUrl": "files/my-cv.pdf".'
}

# ---------------------------------------------------- 2. Find a browser
$browser = @(
    "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe",
    "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe",
    "$env:ProgramFiles\Google\Chrome\Application\chrome.exe",
    "${env:ProgramFiles(x86)}\Google\Chrome\Application\chrome.exe",
    "$env:LOCALAPPDATA\Google\Chrome\Application\chrome.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $browser) { Stop-WithError 'Could not find Microsoft Edge or Google Chrome.' }

# --------------------------------------------------- 3. Start the site
Write-Host "Starting the site on $siteUrl (the first run builds it, so give it a moment)..." -ForegroundColor Cyan

$logFile = Join-Path $env:TEMP 'portfolio-export-cv.log'
$errorLog = Join-Path $env:TEMP 'portfolio-export-cv.errors.log'
$browserProfile = Join-Path $env:TEMP 'portfolio-export-cv-browser'   # a throwaway browser profile
$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
$env:ASPNETCORE_ENVIRONMENT = 'Development'

# The quotes inside the strings matter: the folder names contain spaces.
$site = Start-Process dotnet -PassThru -NoNewWindow `
    -ArgumentList 'run', '--project', "`"$webRoot`"", '--configuration', 'Release', '--no-launch-profile', '--urls', $siteUrl `
    -RedirectStandardOutput $logFile -RedirectStandardError $errorLog

try {
    # Ask for /cv once a second until the site answers (up to 2 minutes).
    $ready = $false
    for ($i = 0; $i -lt 120 -and -not $site.HasExited; $i++) {
        try {
            $response = Invoke-WebRequest "$siteUrl/cv" -UseBasicParsing -TimeoutSec 2
            if ($response.StatusCode -eq 200) { $ready = $true; break }
        }
        catch {
            Start-Sleep -Seconds 1
        }
    }
    if (-not $ready) {
        Stop-WithError "The site didn't start. Is it already running somewhere? Details: $logFile and $errorLog"
    }

    # ------------------------------------- 4. Print each page to a PDF
    foreach ($export in $exports) {
        $pdfPath = Join-Path $webRoot ('wwwroot\' + ($export.File -replace '/', '\'))
        New-Item -ItemType Directory -Force (Split-Path $pdfPath -Parent) | Out-Null

        Write-Host "Saving $($export.Page) as a PDF with $(Split-Path $browser -Leaf)..." -ForegroundColor Cyan
        $before = if (Test-Path $pdfPath) { (Get-Item $pdfPath).LastWriteTimeUtc } else { [datetime]::MinValue }

        $arguments = @(
            '--headless=new', '--disable-gpu', '--no-first-run', '--no-default-browser-check',
            "`"--user-data-dir=$browserProfile`"",
            '--no-pdf-header-footer', '--print-to-pdf-no-header',     # no date, title or page address on the paper
            "`"--print-to-pdf=$pdfPath`"",
            "$siteUrl$($export.Page)"
        )
        $print = Start-Process $browser -ArgumentList $arguments -PassThru -WindowStyle Hidden
        if (-not $print.WaitForExit(60000)) {
            $print.Kill()
            Stop-WithError 'The browser took too long to make the PDF.'
        }

        if (-not (Test-Path $pdfPath) -or (Get-Item $pdfPath).LastWriteTimeUtc -le $before) {
            Stop-WithError "The browser finished, but no new PDF was saved for $($export.Page)."
        }

        $relativePath = $pdfPath.Substring($repoRoot.Length + 1)
        Write-Host ('  Saved {0} ({1:N0} KB).' -f $relativePath, ((Get-Item $pdfPath).Length / 1KB)) -ForegroundColor Green
    }

    Write-Host 'Done. Open the PDFs to check them, then publish and upload the site as usual.' -ForegroundColor Green
}
finally {
    # ----------------------------------------------- 5. Stop the site
    # /T also stops the site's own process, which "dotnet run" started.
    if (-not $site.HasExited) { & taskkill /PID $site.Id /T /F | Out-Null }
    $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
    Remove-Item $browserProfile -Recurse -Force -ErrorAction SilentlyContinue
}

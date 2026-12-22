<#
.SYNOPSIS
    Saves the beginner's guide, docs/how-this-site-works.html, as a PDF.

.DESCRIPTION
    The guide is written in HTML so it can have colours, boxes and highlighted code.
    This script opens it in Microsoft Edge (or Google Chrome) without a window and
    prints it to docs/how-this-site-works.pdf, with a bookmark for each part.

    Run it after editing the guide. Unlike export-cv.ps1, it doesn't need the site
    to be running: the guide is a plain file.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\tools\export-guide.ps1
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path $PSScriptRoot -Parent
$source   = Join-Path $repoRoot 'docs\how-this-site-works.html'
$pdfPath  = Join-Path $repoRoot 'docs\how-this-site-works.pdf'

function Stop-WithError([string] $Message) {
    Write-Host $Message -ForegroundColor Red
    exit 1
}

# ---------------------------------------------------- 1. Find a browser
$browser = @(
    "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe",
    "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe",
    "$env:ProgramFiles\Google\Chrome\Application\chrome.exe",
    "${env:ProgramFiles(x86)}\Google\Chrome\Application\chrome.exe",
    "$env:LOCALAPPDATA\Google\Chrome\Application\chrome.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $browser) { Stop-WithError 'Could not find Microsoft Edge or Google Chrome.' }

# ---------------------------------------------------- 2. Print the guide to a PDF
Write-Host "Saving the guide as a PDF with $(Split-Path $browser -Leaf)..." -ForegroundColor Cyan

# A throwaway browser profile, so a browser you have open doesn't get in the way
$browserProfile = Join-Path $env:TEMP ('portfolio-export-guide-' + [guid]::NewGuid().ToString('N'))
$before = if (Test-Path $pdfPath) { (Get-Item $pdfPath).LastWriteTimeUtc } else { [datetime]::MinValue }

$arguments = @(
    '--headless=new', '--disable-gpu', '--no-first-run', '--no-default-browser-check',
    "`"--user-data-dir=$browserProfile`"",
    '--blink-settings=preferredColorScheme=1',              # light mode: the cover shows the day picture
    '--no-pdf-header-footer', '--print-to-pdf-no-header',   # no date or file name on the paper
    '--generate-pdf-document-outline',                      # bookmarks from the headings
    "`"--print-to-pdf=$pdfPath`"",
    ([System.Uri] $source).AbsoluteUri                      # the file as a file:/// address
)

try {
    $print = Start-Process $browser -ArgumentList $arguments -PassThru -WindowStyle Hidden
    if (-not $print.WaitForExit(120000)) {
        $print.Kill()
        Stop-WithError 'The browser took too long to make the PDF.'
    }
}
finally {
    Remove-Item $browserProfile -Recurse -Force -ErrorAction SilentlyContinue
}

if (-not (Test-Path $pdfPath) -or (Get-Item $pdfPath).LastWriteTimeUtc -le $before) {
    Stop-WithError 'The browser finished, but no new PDF was saved.'
}

Write-Host ('Saved docs\how-this-site-works.pdf ({0:N0} KB).' -f ((Get-Item $pdfPath).Length / 1KB)) -ForegroundColor Green

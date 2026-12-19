<#
.SYNOPSIS
    Tests the portfolio and builds it into the "publish" folder, ready to upload over FTP.

.DESCRIPTION
    1. Runs the tests. If any fail, it stops there, so a broken site never gets uploaded.
    2. Deletes the old "publish" folder, so no leftover files sneak into the upload.
    3. Runs "dotnet publish" in Release mode.

    Then upload everything INSIDE the publish folder to your site's root folder.
    docs/DEPLOYMENT.md has the step-by-step guide.

.PARAMETER Runtime
    Leave it out for a normal build, which needs .NET 10 on the server (about 1 MB).
    Pass win-x64 or win-x86 for a "self-contained" build that carries its own copy of .NET
    (roughly 100 MB). Use that when the host doesn't have .NET 10.

.PARAMETER SkipTests
    Builds without running the tests first. Handy in a hurry, but don't make a habit of it.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\publish.ps1

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\publish.ps1 -Runtime win-x86
#>

# param() lists the options this script accepts.
# ValidateSet only allows the listed values, so a typo like "win64" is caught straight away.
[CmdletBinding()]
param(
    [ValidateSet('win-x64', 'win-x86')]
    [string] $Runtime,

    [switch] $SkipTests
)

# Stop at the first PowerShell error instead of carrying on regardless.
$ErrorActionPreference = 'Stop'

# $PSScriptRoot is the folder this script lives in (the repository root),
# so the script works no matter which folder you run it from.
$solution = Join-Path $PSScriptRoot 'Portfolio.sln'
$project  = Join-Path $PSScriptRoot 'src\Portfolio.Web\Portfolio.Web.csproj'
$output   = Join-Path $PSScriptRoot 'publish'

# Prints a step heading, so the output is easy to follow.
function Write-Step([string] $message) {
    Write-Host ''
    Write-Host "==> $message" -ForegroundColor Cyan
}

# Stops the whole script with a friendly red message.
function Stop-WithError([string] $message) {
    Write-Host ''
    Write-Host $message -ForegroundColor Red
    exit 1
}

# --- 1. Tests -----------------------------------------------------------------
if ($SkipTests) {
    Write-Step 'Skipping the tests (-SkipTests).'
}
else {
    Write-Step 'Running the tests...'
    dotnet test $solution --configuration Release

    # $LASTEXITCODE is the exit code of the last program that ran. 0 means it worked.
    if ($LASTEXITCODE -ne 0) {
        Stop-WithError 'Tests failed, so nothing was published. Fix them and run the script again.'
    }
}

# --- 2. Clean -----------------------------------------------------------------
if (Test-Path $output) {
    Write-Step 'Deleting the old publish folder...'
    Remove-Item $output -Recurse -Force
}

# --- 3. Publish ---------------------------------------------------------------
# Collect the arguments for "dotnet publish" in an array, then pass them all at once.
$publishArgs = @('publish', $project, '--configuration', 'Release', '--output', $output)

if ($Runtime) {
    Write-Step "Publishing a self-contained build for $Runtime..."
    $publishArgs += @('--runtime', $Runtime, '--self-contained', 'true')
}
else {
    Write-Step 'Publishing (the server needs .NET 10)...'
}

dotnet @publishArgs
if ($LASTEXITCODE -ne 0) {
    Stop-WithError 'dotnet publish failed. Scroll up to find the error.'
}

# --- 4. Summary ---------------------------------------------------------------
$files  = Get-ChildItem $output -Recurse -File
$sizeMb = [math]::Round(($files | Measure-Object -Property Length -Sum).Sum / 1MB, 1)

Write-Host ''
Write-Host "Done! $($files.Count) files ($sizeMb MB) are ready in:" -ForegroundColor Green
Write-Host "  $output"
Write-Host ''
Write-Host 'Next: upload everything INSIDE that folder to your site root.'
Write-Host 'Updating a live site? Upload deploy\app_offline.htm first, and delete it when you are done.'
Write-Host 'Step-by-step guide: docs\DEPLOYMENT.md'

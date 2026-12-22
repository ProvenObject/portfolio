<#
.SYNOPSIS
    Draws wwwroot/img/scene.svg, the picture at the top of the home page.

.DESCRIPTION
    An original landscape: misty mountains over a lake, with pine trees and, at night,
    stars. It's made of simple shapes (paths, ellipses and gradients), so it stays sharp
    on every screen and is only a few KB.

    The random parts (mountain outlines, trees, stars, ripples on the lake) come from a
    random number generator started with -Seed, so the same seed always draws the same
    picture. Try another seed for different mountains and trees.

    The colours are in the <style> block near the end of this script: a "day" set for
    light mode and a "night" set for dark mode. You can also change them straight in
    scene.svg, but running this script again replaces that file, so copy any colour
    changes into this script too. Then run make-images.ps1, whose preview image uses it.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\tools\make-scene.ps1

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\tools\make-scene.ps1 -Seed 7
#>
[CmdletBinding()]
param(
    # Which random picture to draw. 11 is the one on the site.
    [int] $Seed = 11,

    # Where to save it. Leave it out to replace the site's picture.
    [string] $Out
)
$ErrorActionPreference = 'Stop'

# $PSScriptRoot (this script's folder) is only ready from here on, so the default is set here
if (-not $Out) {
    $Out = Join-Path (Split-Path $PSScriptRoot -Parent) 'src\Portfolio.Web\wwwroot\img\scene.svg'
}
$inv = [System.Globalization.CultureInfo]::InvariantCulture   # writes 1.5 with a dot, even on computers set up for 1,5
$script:rng = New-Object System.Random $Seed

# Small helpers: a random number between a and b, a number written for SVG (one decimal place),
# and a point. (Rand, not R: in PowerShell "r" already means "run a command from history".)
function Rand([double] $a, [double] $b) { $a + ($b - $a) * $script:rng.NextDouble() }
function N([double] $v) { [Math]::Round($v, 1).ToString($inv) }
function Pt([double] $x, [double] $y) { [pscustomobject]@{ X = $x; Y = $y } }

# Midpoint displacement: adds natural-looking detail between hand-placed control points.
function Add-Detail($points, [int] $depth, [double] $rough) {
    $list = New-Object System.Collections.Generic.List[object]
    foreach ($p in $points) { $list.Add($p) }
    for ($d = 0; $d -lt $depth; $d++) {
        $next = New-Object System.Collections.Generic.List[object]
        for ($i = 0; $i -lt $list.Count - 1; $i++) {
            $a = $list[$i]; $b = $list[$i + 1]
            $len = $b.X - $a.X
            $next.Add($a)
            $next.Add((Pt (($a.X + $b.X) / 2 + (Rand -0.1 0.1) * $len) (($a.Y + $b.Y) / 2 + (Rand -0.5 0.5) * $len * $rough)))
        }
        $next.Add($list[$list.Count - 1])
        $list = $next
    }
    return ,$list
}

# "M x,y x,y ..." for an open line, or closed down to the bottom of the picture.
function To-Line($points) {
    $parts = foreach ($p in $points) { "$(N $p.X),$(N $p.Y)" }
    'M' + ($parts -join ' ')
}
function To-Shape($points, [double] $bottom = 900) {
    (To-Line $points) + " $(N $points[$points.Count - 1].X),$bottom $(N $points[0].X),$bottom Z"
}
function To-Polygon($points) { (To-Line $points) + ' Z' }

$shore = 704   # the lake's far edge: mountains end here

# ------------------------------------------------------------------ Mountains
$far = Add-Detail @(
    (Pt -20 652), (Pt 160 636), (Pt 340 646), (Pt 520 620), (Pt 700 630), (Pt 860 604),
    (Pt 1000 614), (Pt 1120 574), (Pt 1220 586), (Pt 1320 558), (Pt 1440 572), (Pt 1560 550), (Pt 1620 562)
) 4 0.32

$mid = Add-Detail @(
    (Pt -20 700), (Pt 140 692), (Pt 300 698), (Pt 460 684), (Pt 600 690), (Pt 740 668), (Pt 860 676),
    (Pt 960 646), (Pt 1060 586), (Pt 1112 606), (Pt 1180 524), (Pt 1252 592), (Pt 1322 612),
    (Pt 1420 552), (Pt 1500 598), (Pt 1570 584), (Pt 1620 600)
) 4 0.42

# The summit nearest each x: the highest point (smallest y) within 45 px.
function Find-Summit($points, [double] $x) {
    $best = -1
    for ($i = 0; $i -lt $points.Count; $i++) {
        if ([Math]::Abs($points[$i].X - $x) -le 45 -and ($best -lt 0 -or $points[$i].Y -lt $points[$best].Y)) { $best = $i }
    }
    $best
}

# A ridge from a summit down to the shore, wandering a little.
function New-Ridge($top, [double] $bottomY, [double] $lean) {
    $steps = 7
    $pts = for ($k = 0; $k -le $steps; $k++) {
        $t = $k / $steps
        $jitter = if ($k -eq 0 -or $k -eq $steps) { 0 } else { Rand -11 11 }
        Pt ($top.X + $lean * $t + $jitter) ($top.Y + ($bottomY - $top.Y) * $t)
    }
    $pts
}

# A jagged snow line between two points, with drips.
function New-SnowLine($from, $to, [int] $count) {
    $pts = for ($k = 1; $k -lt $count; $k++) {
        $t = $k / $count
        $drip = if ($k % 2 -eq 0) { Rand 6 16 } else { Rand -8 -2 }
        Pt ($from.X + ($to.X - $from.X) * $t + (Rand -3 3)) ($from.Y + ($to.Y - $from.Y) * $t + $drip)
    }
    $pts
}

$litFaces = @(); $snowLit = @(); $snowShade = @()
foreach ($peak in @(@{ X = 1060; Lean = 48 }, @{ X = 1180; Lean = 62 }, @{ X = 1420; Lean = 56 }, @{ X = 740; Lean = 18 }, @{ X = 960; Lean = 26 })) {
    $s = Find-Summit $mid $peak.X
    $top = $mid[$s]
    $height = $shore - $top.Y
    if ($height -lt 20) { continue }
    $ridge = New-Ridge $top ($shore + 4) $peak.Lean

    # Lit face: the slope left of the summit, down to the valley, then back up the ridge.
    $left = New-Object System.Collections.Generic.List[object]
    $lowest = $top.Y
    for ($i = $s; $i -ge 0; $i--) {
        $p = $mid[$i]
        if ($p.Y -gt $lowest) { $lowest = $p.Y }
        if ($p.Y -lt $lowest - 10 -or ($top.X - $p.X) -gt 230) { break }
        $left.Add($p)
    }
    $end = $left[$left.Count - 1]
    # From the valley, a second ridge runs down to the shore, halfway towards the main one
    $foot = Pt ($end.X + ($ridge[$ridge.Count - 1].X - $end.X) * 0.45) ($shore + 4)
    $face = $left.ToArray() + @((Pt (($end.X + $foot.X) / 2 + (Rand -6 6)) (($end.Y + $foot.Y) / 2)), $foot) + @($ridge[($ridge.Count - 1)..1])
    $litFaces += To-Polygon $face

    if ($height -lt 70) { continue }   # only the tall peaks have snow
    $snowDepth = $height * 0.34
    # Snow on the lit side
    $edge = @($left | Where-Object { $_.Y -le $top.Y + $snowDepth })
    $edgeEnd = $edge[$edge.Count - 1]
    $ridgeSnow = Pt ($top.X + $peak.Lean * 0.3) ($top.Y + $snowDepth * (Rand 0.85 1.1))
    $snowLit += To-Polygon (@($edge) + @(New-SnowLine $edgeEnd $ridgeSnow 6) + @($ridgeSnow))
    # Snow on the shaded side, right of the ridge
    $right = New-Object System.Collections.Generic.List[object]
    for ($i = $s; $i -lt $mid.Count; $i++) {
        if ($mid[$i].Y -gt $top.Y + $snowDepth * 0.8 -or ($mid[$i].X - $top.X) -gt 160) { break }
        $right.Add($mid[$i])
    }
    if ($right.Count -ge 2) {
        $rightEnd = $right[$right.Count - 1]
        $snowShade += To-Polygon (@($ridgeSnow) + @(New-SnowLine $ridgeSnow $rightEnd 5) + @($rightEnd) + @($right[($right.Count - 1)..0]))
    }
}

# ------------------------------------------------------------------ Near hills and trees
function Get-NearY([double] $x) { 788 - 0.018 * $x + 9 * [Math]::Sin($x / 140 + 0.6) + 5 * [Math]::Sin($x / 53 + 2.2) }
$near = for ($x = -20; $x -le 1620; $x += 10) { Pt $x (Get-NearY $x) }

function New-Pine([double] $x, [double] $base, [double] $h) {
    $w = $h * (Rand 0.3 0.38)
    $shape = @(
        @(0, -1), @(0.40, -0.66), @(0.15, -0.68), @(0.70, -0.37), @(0.26, -0.39), @(1.0, -0.07),
        @(0.07, -0.07), @(0.07, 0.04), @(-0.07, 0.04), @(-0.07, -0.07), @(-1.0, -0.07),
        @(-0.26, -0.39), @(-0.70, -0.37), @(-0.15, -0.68), @(-0.40, -0.66)
    )
    $pts = foreach ($s in $shape) {
        $j = if ([Math]::Abs($s[0]) -ge 0.4) { Rand 0.9 1.1 } else { 1 }
        Pt ($x + $s[0] * $w * $j) ($base + $s[1] * $h)
    }
    To-Polygon $pts
}

$treeList = @()
foreach ($group in @(
        @{ From = -10; To = 250; Count = 11; Min = 38; Max = 96 },
        @{ From = 1210; To = 1610; Count = 19; Min = 46; Max = 138 },
        @{ From = 560; To = 660; Count = 3; Min = 22; Max = 38 })) {
    for ($k = 0; $k -lt $group.Count; $k++) {
        $x = Rand $group.From $group.To
        $treeList += [pscustomobject]@{ X = $x; H = (Rand $group.Min $group.Max) }
    }
}
$trees = foreach ($t in ($treeList | Sort-Object H)) { New-Pine $t.X ((Get-NearY $t.X) + (Rand 4 12)) $t.H }

# ------------------------------------------------------------------ Stars
$stars = for ($k = 0; $k -lt 110; $k++) {
    $x = Rand 0 1600
    $y = 560 * [Math]::Pow($script:rng.NextDouble(), 1.6)
    $r = if ($script:rng.NextDouble() -lt 0.07) { Rand 1.5 2 } else { Rand 0.5 1.3 }
    "<circle cx=`"$(N $x)`" cy=`"$(N $y)`" r=`"$(N $r)`" opacity=`"$(N (Rand 0.3 1))`"/>"
}

# ------------------------------------------------------------------ Ripples on the lake
$ripples = for ($k = 0; $k -lt 18; $k++) {
    $x = Rand 380 1560; $y = Rand ($shore + 8) 784; $len = Rand 30 190
    "<path d=`"M$(N $x),$(N $y)h$(N $len)`" stroke-width=`"$(N (Rand 1 2))`" opacity=`"$(N (Rand 0.25 0.6))`"/>"
}

$mirror = "matrix(1 0 0 -0.5 0 $(N ($shore * 1.5)))"   # flips the picture upside down at the shore, half height

$svg = @"
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1600 900" width="1600" height="900">
<!--
  The picture at the top of the home page: misty mountains over a lake, with pine trees
  and, at night, stars. An original drawing made of simple shapes, so it stays sharp on
  every screen and is only a few KB.

  It has two sets of colours, below: "day" for light mode and "night" for dark mode.
  The page picks one by itself, like the rest of the site.

  The top of the sky and the bottom of the picture are the page background colour
  (the variable named bg in wwwroot/css/site.css), so the picture blends into the page. If you change
  that colour, change .sky-1 and .ground here too. (XML comments like this one can't contain two hyphens in a row.)
-->
<style>
  /* Day: a misty morning (light mode) */
  .sky-1      { stop-color: #eceef2; }   /* = --bg */
  .sky-2      { stop-color: #e2e6ef; }
  .sky-3      { stop-color: #d5dbea; }
  .sky-4      { stop-color: #e7e8f1; }
  .haze       { stop-color: #f7f7fa; }
  .stars      { fill: #ffffff; opacity: 0; }   /* no stars by day */
  .far        { fill: #b9c0d4; }
  .mist       { fill: #f4f5f9; }
  .mid        { fill: #8e97b3; }
  .mid-lit    { fill: #a8afc7; }
  .snow       { fill: #f1f2f7; }
  .snow-shade { fill: #c9cee0; }
  .lake-1     { stop-color: #e3e6f0; }
  .lake-2     { stop-color: #c3cadc; }
  .ripple     { stroke: #f7f8fb; }
  .near       { fill: #7a839f; }
  .trees      { fill: #5f6886; }
  .ground     { stop-color: #eceef2; }   /* = --bg */

  /* Night: a clear dusk with stars (dark mode) */
  @media (prefers-color-scheme: dark) {
    .sky-1      { stop-color: #151b2c; }   /* = --bg */
    .sky-2      { stop-color: #1b2445; }
    .sky-3      { stop-color: #2b3768; }
    .sky-4      { stop-color: #6f71a5; }
    .haze       { stop-color: #b7b0d2; }
    .stars      { fill: #ebe9f7; opacity: .9; }
    .far        { fill: #5d6090; }
    .mist       { fill: #a8a3c9; }
    .mid        { fill: #283152; }
    .mid-lit    { fill: #3d4670; }
    .snow       { fill: #c2bdda; }
    .snow-shade { fill: #7f7da6; }
    .lake-1     { stop-color: #6c6c9c; }
    .lake-2     { stop-color: #283260; }
    .ripple     { stroke: #b9b3d6; }
    .near       { fill: #171e33; }
    .trees      { fill: #10162a; }
    .ground     { stop-color: #151b2c; }   /* = --bg */
  }
</style>
<defs>
  <linearGradient id="sky-fill" gradientUnits="userSpaceOnUse" x1="0" y1="0" x2="0" y2="720">
    <stop offset="0" class="sky-1"/><stop offset=".5" class="sky-2"/><stop offset=".82" class="sky-3"/><stop offset="1" class="sky-4"/>
  </linearGradient>
  <radialGradient id="haze-fill" gradientUnits="userSpaceOnUse" cx="1290" cy="615" r="780" gradientTransform="translate(1290 615) scale(1 .32) translate(-1290 -615)">
    <stop offset="0" class="haze" stop-opacity=".75"/><stop offset=".5" class="haze" stop-opacity=".25"/><stop offset="1" class="haze" stop-opacity="0"/>
  </radialGradient>
  <linearGradient id="lake-fill" gradientUnits="userSpaceOnUse" x1="0" y1="$shore" x2="0" y2="812">
    <stop offset="0" class="lake-1"/><stop offset="1" class="lake-2"/>
  </linearGradient>
  <linearGradient id="ground-fill" gradientUnits="userSpaceOnUse" x1="0" y1="790" x2="0" y2="900">
    <stop offset="0" class="ground" stop-opacity="0"/><stop offset=".85" class="ground"/>
  </linearGradient>
  <clipPath id="lake-clip"><rect x="-20" y="$shore" width="1640" height="120"/></clipPath>
  <filter id="soft" x="-10%" y="-150%" width="120%" height="400%"><feGaussianBlur stdDeviation="12"/></filter>
  <filter id="blur" x="-5%" y="-20%" width="110%" height="140%"><feGaussianBlur stdDeviation="2.5"/></filter>
</defs>

<!-- Sky, haze on the horizon and stars -->
<rect width="1600" height="900" fill="url(#sky-fill)"/>
<rect width="1600" height="760" fill="url(#haze-fill)"/>
<g class="stars">
  $($stars -join "`n  ")
</g>

<!-- Far mountains, then mist -->
<path id="far-range" class="far" d="$(To-Shape $far)"/>
<g class="mist" filter="url(#soft)" opacity=".6">
  <ellipse cx="760" cy="626" rx="900" ry="22"/>
  <ellipse cx="1330" cy="596" rx="420" ry="16"/>
</g>

<!-- Main mountains: lit slopes and snow -->
<g id="mid-range">
  <path class="mid" d="$(To-Shape $mid)"/>
  <g class="mid-lit">
    $(($litFaces | ForEach-Object { "<path d=`"$_`"/>" }) -join "`n    ")
  </g>
  <g class="snow-shade">
    $(($snowShade | ForEach-Object { "<path d=`"$_`"/>" }) -join "`n    ")
  </g>
  <g class="snow">
    $(($snowLit | ForEach-Object { "<path d=`"$_`"/>" }) -join "`n    ")
  </g>
</g>

<!-- The lake, with the far mountains mirrored in it -->
<rect x="-20" y="$shore" width="1640" height="120" fill="url(#lake-fill)"/>
<g clip-path="url(#lake-clip)">
  <g filter="url(#blur)" opacity=".35">
    <use href="#far-range" transform="$mirror"/>
  </g>
  <g class="ripple" fill="none" stroke-linecap="round">
    $($ripples -join "`n    ")
  </g>
</g>
<g class="mist" filter="url(#soft)" opacity=".7">
  <ellipse cx="640" cy="$($shore + 2)" rx="780" ry="12"/>
  <ellipse cx="1380" cy="$($shore + 4)" rx="360" ry="10"/>
</g>

<!-- Near hills and pine trees -->
<path class="near" d="$(To-Shape $near)"/>
<g class="trees">
  $(($trees | ForEach-Object { "<path d=`"$_`"/>" }) -join "`n  ")
</g>

<!-- Fades into the page at the bottom -->
<rect y="790" width="1600" height="110" fill="url(#ground-fill)"/>
</svg>
"@

[System.IO.File]::WriteAllText($Out, $svg, (New-Object System.Text.UTF8Encoding $false))
"Wrote $Out ($([Math]::Round((Get-Item $Out).Length / 1KB, 1)) KB)"

#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Renders every documentation demo tape under samples/docs/ and copies the results
    into docs/VcrSharp.Docs/Content/demos/ for embedding via <VcrTape>.

.DESCRIPTION
    The canonical docs render pipeline (it replaces the old bash render-docs-samples.sh).

    Steps:
      1. Builds VcrSharp.Cli AND the vcrdemo sample app (samples/Demo) once, in Debug,
         so every subsequent `dotnet run --no-build` is fast and safe. The docs tapes
         drive vcrdemo through the `demo` macro in samples/docs/vcr.toml.
      2. Runs the `snap` / `capture` one-off commands (no tape file).
      3. Renders every *.tape in samples/docs/, with three special cases:
           - tapes starting with "_"      are private and skipped
           - themes-gallery.tape          is rendered once per built-in theme
           - landing.tape                 produces the hero, moved to the Content root
      4. Copies the rendered SVG/PNG/GIF/MP4/WebM into Content/demos/.

    FFmpeg formats (.gif/.mp4/.webm) require FFmpeg on PATH. Tapes that declare any such
    Output are skipped when FFmpeg is missing or -SkipRaster is passed; everything else
    (SVG, PNG) renders with no external tools.

.PARAMETER SkipRaster
    Skip every tape that produces an FFmpeg format (.gif/.mp4/.webm). Use this for a
    zero-dependency, SVG+PNG-only docs build.

.PARAMETER SkipThemes
    Skip the per-theme gallery loop (the slowest part).

.EXAMPLE
    ./scripts/render-docs-samples.ps1
    ./scripts/render-docs-samples.ps1 -SkipRaster
#>
[CmdletBinding()]
param(
    [switch]$SkipRaster,
    [switch]$SkipThemes
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repo    = Split-Path $PSScriptRoot -Parent
$cli     = Join-Path $repo 'src/VcrSharp.Cli'
$demo    = Join-Path $repo 'samples/Demo'
$samples = Join-Path $repo 'samples/docs'
$content = Join-Path $repo 'docs/VcrSharp.Docs/Content'
$demos   = Join-Path $content 'demos'

$haveFfmpeg   = [bool](Get-Command ffmpeg -ErrorAction SilentlyContinue)
$renderRaster = -not $SkipRaster -and $haveFfmpeg

if ($SkipRaster) {
    Write-Host '>>> -SkipRaster: FFmpeg-format tapes (.gif/.mp4/.webm) will be skipped.' -ForegroundColor Yellow
} elseif (-not $haveFfmpeg) {
    Write-Host '>>> FFmpeg not found on PATH: FFmpeg-format tapes will be skipped (SVG/PNG still render).' -ForegroundColor Yellow
}

# --- Build once -------------------------------------------------------------
Write-Host '>>> Building VcrSharp.Cli and vcrdemo (Debug)...' -ForegroundColor Cyan
dotnet build $cli  --nologo -v quiet
dotnet build $demo --nologo -v quiet

New-Item -ItemType Directory -Force -Path $demos | Out-Null
Push-Location $samples
try {
    # Run vcr from the prebuilt CLI without rebuilding.
    function Invoke-Vcr {
        dotnet run --project $cli --no-build -- @args
        if ($LASTEXITCODE -ne 0) { throw "vcr failed (exit $LASTEXITCODE): $($args -join ' ')" }
    }

    # Does a tape declare any FFmpeg-format output?
    function Test-RasterTape([string]$path) {
        return (Get-Content -Raw $path) -match '(?im)^\s*Output\s+["'']?[^"''\r\n]*\.(gif|mp4|webm)\b'
    }

    # --- One-off snap / capture (no tape) -----------------------------------
    Write-Host '>>> snap (static SVG of a command''s final output)' -ForegroundColor Cyan
    # Bound the list so the Format-Table header and every row fit the default 24-row viewport
    # (the full *.tape set overflows it, scrolling the header off and decapitating the figure).
    Invoke-Vcr snap "Get-ChildItem *.tape | Select-Object -First 10 | Format-Table Name, Length -AutoSize" `
        -o quick-snap.svg --theme 'One Dark' --transparent-background --disable-cursor

    Write-Host '>>> capture (animated SVG of a command start-to-finish)' -ForegroundColor Cyan
    Invoke-Vcr capture 'ping 127.0.0.1' -o quick-capture.svg --theme 'One Dark' --transparent-background

    # --- Per-theme gallery --------------------------------------------------
    if (-not $SkipThemes -and (Test-Path 'themes-gallery.tape')) {
        $themes = 'Default','Dracula','Monokai','Nord','Solarized Dark','Solarized Light',
                  'One Dark','Gruvbox Dark','Tokyo Night','Catppuccin Mocha'
        foreach ($t in $themes) {
            $slug = $t -replace ' ','-'
            Write-Host ">>> themes-gallery.tape ($t -> themes-$slug.svg)" -ForegroundColor Cyan
            Invoke-Vcr themes-gallery.tape --set "Theme=$t" -o "themes-$slug.svg"
        }
    }

    # --- Landing hero (lives in the Content root, not demos/) ---------------
    if (Test-Path 'landing.tape') {
        Write-Host '>>> landing.tape (-> Content/vcr-install.svg)' -ForegroundColor Cyan
        Invoke-Vcr landing.tape
        Move-Item -Force 'vcr-install.svg' (Join-Path $content 'vcr-install.svg')
    }

    # --- Every other single-shot tape ---------------------------------------
    foreach ($tape in Get-ChildItem -File -Filter '*.tape' | Sort-Object Name) {
        $name = $tape.Name
        if ($name -like '_*')             { continue }  # private
        if ($name -eq 'themes-gallery.tape') { continue }  # handled above
        if ($name -eq 'landing.tape')     { continue }  # handled above

        if ((Test-RasterTape $tape.FullName) -and -not $renderRaster) {
            Write-Host ">>> $name (skipped: FFmpeg format)" -ForegroundColor DarkGray
            continue
        }

        Write-Host ">>> $name" -ForegroundColor Cyan
        Invoke-Vcr $name
    }

    # --- Collect rendered assets into demos/ --------------------------------
    $assetExt = '.svg', '.png', '.gif', '.mp4', '.webm'
    foreach ($asset in Get-ChildItem -File | Where-Object { $assetExt -contains $_.Extension }) {
        switch -Wildcard ($asset.Name) {
            '_*'                 { continue }  # private recordings we don't ship
            'themes-gallery.svg' { continue }  # placeholder from the Output line
            default {
                Move-Item -Force $asset.FullName (Join-Path $demos $asset.Name)
                Write-Host "    -> demos/$($asset.Name)" -ForegroundColor DarkGray
            }
        }
    }

    # Clean up the placeholders we skipped.
    Remove-Item -Force -ErrorAction SilentlyContinue '_*.svg','themes-gallery.svg'
}
finally {
    Pop-Location
}

Write-Host 'Done.' -ForegroundColor Green

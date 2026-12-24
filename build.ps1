<#
Builds the single-file installer that gets attached to a GitHub release.

The game is not needed: the mod assembly compiles against the declarations in stubs\.
The fonts need Python with the packages in fonts\requirements.txt.

    .\build.ps1
    .\build.ps1 -SkipFonts        # reuse the fonts already in Installer\assets
#>
[CmdletBinding()]
param(
    [switch]$SkipFonts
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$assets = Join-Path $root "Installer\assets"

New-Item -ItemType Directory -Force -Path $assets | Out-Null

if (-not $SkipFonts) {
    Write-Host "`n== fonts =="
    python (Join-Path $root "fonts\build_fonts.py") $assets
    if ($LASTEXITCODE -ne 0) { throw "font build failed" }
}

Write-Host "`n== translation =="
$previousGameDir = $env:GEOMETRY_ARENA_DIR
$env:GEOMETRY_ARENA_DIR = ""
try {
    python (Join-Path $root "translation\tools.py") build
    if ($LASTEXITCODE -ne 0) { throw "translation build failed" }
} finally {
    $env:GEOMETRY_ARENA_DIR = $previousGameDir
}

Write-Host "`n== mod assembly =="
dotnet build (Join-Path $root "GeometryArenaJP.csproj") -c Release
if ($LASTEXITCODE -ne 0) { throw "mod build failed" }
Copy-Item (Join-Path $root "bin\Release\GeometryArenaJP.dll") $assets -Force

Write-Host "`n== installer =="
$dist = Join-Path $root "dist"
New-Item -ItemType Directory -Force -Path $dist | Out-Null
dotnet publish (Join-Path $root "Installer\Installer.csproj") -c Release -o $dist
if ($LASTEXITCODE -ne 0) { throw "installer build failed" }

$exe = Get-Item (Join-Path $dist "GeometryArenaJP-Installer.exe")
Write-Host "`nBuilt $($exe.FullName) ($([math]::Round($exe.Length / 1MB, 1)) MB)"

<#
Builds the single-file installer that gets attached to a GitHub release.

The mod assembly compiles against the game's own Unity assemblies, so a copy of Geometry Arena has
to be present. Point -GameDir at it, or let the script find it the same way the installer does.

    .\build.ps1
    .\build.ps1 -GameDir "D:\SteamLibrary\steamapps\common\Geometry Arena"
    .\build.ps1 -SkipFonts        # reuse the fonts already in Installer\assets
#>
[CmdletBinding()]
param(
    [string]$GameDir,
    [switch]$SkipFonts
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$assets = Join-Path $root "Installer\assets"

function Find-GameDir {
    $steam = (Get-ItemProperty "HKCU:\Software\Valve\Steam" -ErrorAction SilentlyContinue).SteamPath
    if (-not $steam) { return $null }
    $libraries = @($steam)
    $vdf = Join-Path $steam "steamapps\libraryfolders.vdf"
    if (Test-Path $vdf) {
        $libraries += ([regex]::Matches((Get-Content $vdf -Raw -Encoding UTF8), '"path"\s*"([^"]+)"') |
            ForEach-Object { $_.Groups[1].Value -replace '\\\\', '\' })
    }
    foreach ($library in $libraries) {
        $candidate = Join-Path $library "steamapps\common\Geometry Arena"
        if (Test-Path (Join-Path $candidate "Geometry Arena.exe")) { return $candidate }
    }
    return $null
}

if (-not $GameDir) { $GameDir = Find-GameDir }
if (-not $GameDir -or -not (Test-Path (Join-Path $GameDir "Geometry Arena.exe"))) {
    throw "Geometry Arena が見つかりません。-GameDir で指定してください。"
}
Write-Host "Game: $GameDir"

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
# The csproj reads GameDir to locate UnityEngine.dll and friends.
dotnet build (Join-Path $root "GeometryArenaJP.csproj") -c Release -p:GameDir=$GameDir
if ($LASTEXITCODE -ne 0) { throw "mod build failed" }
Copy-Item (Join-Path $root "bin\Release\GeometryArenaJP.dll") $assets -Force

Write-Host "`n== installer =="
$dist = Join-Path $root "dist"
New-Item -ItemType Directory -Force -Path $dist | Out-Null
dotnet publish (Join-Path $root "Installer\Installer.csproj") -c Release -o $dist
if ($LASTEXITCODE -ne 0) { throw "installer build failed" }

$exe = Get-Item (Join-Path $dist "GeometryArenaJP-Installer.exe")
Write-Host "`nBuilt $($exe.FullName) ($([math]::Round($exe.Length / 1MB, 1)) MB)"

#requires -Version 3.0
<#
    Agency Fee Calculator - build script
    Uses the C# compiler that ships with .NET Framework; no Python/PyInstaller needed.
    Usage: powershell -ExecutionPolicy Bypass -File .\build.ps1
#>
param(
    [switch]$SkipSelfTest
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path $root "src"
$dist = Join-Path $root "dist"
$build = Join-Path $root ".build"
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if (-not (Test-Path -LiteralPath $csc)) {
    throw "C# compiler not found: $csc"
}
if (-not (Test-Path -LiteralPath $src)) {
    throw "Source directory not found: $src"
}

New-Item -ItemType Directory -Force -Path $dist | Out-Null
New-Item -ItemType Directory -Force -Path $build | Out-Null

$references = @(
    "/reference:System.dll",
    "/reference:System.Core.dll",
    "/reference:System.Drawing.dll",
    "/reference:System.Windows.Forms.dll",
    "/reference:System.Xml.dll"
)

$prodSources = Get-ChildItem -LiteralPath $src -Filter "*.cs" |
    Where-Object { $_.Name -ne "SelfTest.cs" -and $_.Name -ne "Snapshot.cs" } |
    ForEach-Object { $_.FullName }

$coreSources = @(
    (Join-Path $src "FeeCalculator.cs"),
    (Join-Path $src "ChineseMoney.cs"),
    (Join-Path $src "SelfTest.cs")
)

if (-not $SkipSelfTest) {
    Write-Host "[1/2] Compiling and running calculation self-test ..." -ForegroundColor Cyan
    $testExe = Join-Path $build "selftest.exe"
    $testArgs = @(
        "/nologo", "/target:exe", "/optimize+", "/codepage:65001",
        "/out:$testExe"
    ) + $coreSources
    & $csc $testArgs
    if ($LASTEXITCODE -ne 0) { throw "Self-test compilation failed." }

    & $testExe
    if ($LASTEXITCODE -ne 0) { throw "Calculation self-test failed; build stopped." }
} else {
    Write-Host "[1/2] Self-test skipped." -ForegroundColor Yellow
}

Write-Host "[2/2] Building Windows desktop application ..." -ForegroundColor Cyan
# Construct the Chinese output file name from Unicode code points so this
# build script itself stays ASCII-only (and works without a UTF-8 BOM).
$namePoints = @(0x62DB, 0x6807, 0x4EE3, 0x7406, 0x670D, 0x52A1, 0x8D39, 0x8BA1, 0x7B97, 0x5668)
$exeName = -join ($namePoints | ForEach-Object { [char]$_ })
$exe = Join-Path $dist ($exeName + ".exe")
$icon = Join-Path $src "app.ico"
if (-not (Test-Path -LiteralPath $icon)) {
    $iconBase64 = Join-Path $src "app.ico.b64"
    if (-not (Test-Path -LiteralPath $iconBase64)) {
        throw "Application icon not found: $icon"
    }
    $icon = Join-Path $build "app.ico"
    $iconBytes = [Convert]::FromBase64String((Get-Content -LiteralPath $iconBase64 -Raw))
    [IO.File]::WriteAllBytes($icon, $iconBytes)
}
$manifest = Join-Path $src "app.manifest"

$appArgs = @(
    "/nologo", "/target:winexe", "/optimize+", "/codepage:65001",
    "/out:$exe",
    "/win32icon:$icon",
    "/win32manifest:$manifest",
    "/resource:$icon,app.ico"
) + $references + $prodSources

& $csc $appArgs
if ($LASTEXITCODE -ne 0) { throw "Application compilation failed." }
if (-not (Test-Path -LiteralPath $exe)) { throw "EXE was not generated: $exe" }

$file = Get-Item -LiteralPath $exe
$hash = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash
Write-Host ""
Write-Host "Build succeeded" -ForegroundColor Green
Write-Host "  Output: $exe"
Write-Host "  Size:   $([math]::Round($file.Length / 1KB, 1)) KB"
Write-Host "  SHA256: $hash"

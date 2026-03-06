param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
$dotnet = "C:\Program Files\dotnet\dotnet.exe"

$isccCandidates = @(
    "C:\Users\nehabar\AppData\Local\Programs\Inno Setup 6\ISCC.exe",
    "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
    "C:\Program Files\Inno Setup 6\ISCC.exe"
)
$iscc = $isccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1

$env:DOTNET_CLI_HOME = Join-Path $root ".dotnet"
$env:NUGET_PACKAGES = Join-Path $root ".nuget\packages"

$project = Join-Path $root "src\PhotoDedupOrganizer.UI\PhotoDedupOrganizer.UI.csproj"
$nugetConfig = Join-Path $root "NuGet.config"
$publishDir = Join-Path $root "publish\$Runtime"
$iss = Join-Path $root "installer\PhotoDedupOrganizer.iss"

Write-Host "[1/3] Build and publish app..."
& $dotnet publish $project `
    -c $Configuration `
    --self-contained false `
    -p:PublishSingleFile=false `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -p:RestoreConfigFile=$nugetConfig `
    -p:RestorePackagesPath=$env:NUGET_PACKAGES `
    -o $publishDir

if (-not $iscc) {
    throw "ISCC not found. Checked: $($isccCandidates -join ', ')"
}

Write-Host "[2/3] Build installer with $iscc ..."
Push-Location (Join-Path $root "installer")
try {
    & $iscc $iss
}
finally {
    Pop-Location
}

Write-Host "[3/3] Done. Installer: $root\installer\output\PhotoDedupOrganizer-Setup.exe"

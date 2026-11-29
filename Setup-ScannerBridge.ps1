# Quick setup for the scanner bridge.
$ErrorActionPreference = 'Stop'
$projectPath = $PSScriptRoot
$bridgePath = Join-Path $projectPath 'ScannerBridge'
$dllSource = Join-Path $projectPath 'CitizenAssistance\CitizenAssistance\bin'
$bridgeOutput = Join-Path $bridgePath 'bin\Debug'

Write-Host '=== Scanner Bridge Quick Setup ===' -ForegroundColor Cyan
if (-not (Test-Path (Join-Path $bridgePath 'ScannerBridge.csproj'))) {
    throw "ScannerBridge project was not found at $bridgePath"
}

New-Item -ItemType Directory -Path $bridgeOutput -Force | Out-Null
$dlls = @('libzkfpcsharp.dll', 'libzkfp.dll', 'libzksensorcore.dll', 'ZKFPCap.dll', 'zkfputil.dll')
foreach ($dll in $dlls) {
    $source = Join-Path $dllSource $dll
    if (Test-Path $source) {
        Copy-Item -LiteralPath $source -Destination $bridgeOutput -Force
        Write-Host "Copied $dll" -ForegroundColor Green
    } else {
        Write-Host "Optional DLL not found: $dll" -ForegroundColor Yellow
    }
}

$msbuild = Get-Command msbuild.exe -ErrorAction SilentlyContinue
if (-not $msbuild) {
    $candidates = @(
        'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe',
        'C:\Program Files (x86)\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe',
        'C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe'
    )
    $msbuildPath = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
} else {
    $msbuildPath = $msbuild.Source
}

if (-not $msbuildPath) {
    Write-Host 'MSBuild was not found. Open CitizenAssistance.sln in Visual Studio and build the solution.' -ForegroundColor Yellow
    exit 0
}

& $msbuildPath (Join-Path $bridgePath 'ScannerBridge.csproj') /p:Configuration=Debug /p:Platform=AnyCPU /t:Build /v:minimal
if ($LASTEXITCODE -ne 0) { throw 'ScannerBridge build failed.' }
Write-Host 'ScannerBridge setup and build completed.' -ForegroundColor Green

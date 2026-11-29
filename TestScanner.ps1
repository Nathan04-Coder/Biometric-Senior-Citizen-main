# Simple Scanner Test Script
Write-Host "=== ZKTeco Scanner Diagnostic Tool ===" -ForegroundColor Cyan
Write-Host ""

# Check if scanner is connected
Write-Host "1. Checking USB devices..." -ForegroundColor Yellow
$scanner = Get-PnpDevice | Where-Object {$_.FriendlyName -like "*SLK*"}
if ($scanner) {
    Write-Host "   [OK] Scanner found: $($scanner.FriendlyName)" -ForegroundColor Green
    Write-Host "   Status: $($scanner.Status)" -ForegroundColor Green
} else {
    Write-Host "   [FAIL] No SLK scanner found in Device Manager" -ForegroundColor Red
    exit
}

# Check if DLLs exist
Write-Host ""
Write-Host "2. Checking ZKTeco DLL files..." -ForegroundColor Yellow
$dllPath = Join-Path $PSScriptRoot "CitizenAssistance\CitizenAssistance\bin"
$requiredDlls = @("libzkfp.dll", "zkfinger10.dll", "ZKFPCap.dll", "zkfpslibLow.dll", "libzkfpcsharp.dll")

foreach ($dll in $requiredDlls) {
    $fullPath = Join-Path $dllPath $dll
    if (Test-Path $fullPath) {
        $size = (Get-Item $fullPath).Length / 1KB
        Write-Host "   [OK] $dll ($([math]::Round($size, 2)) KB)" -ForegroundColor Green
    } else {
        Write-Host "   [FAIL] $dll is MISSING!" -ForegroundColor Red
    }
}

# Try to test with ScannerBridge
Write-Host ""
Write-Host "3. Testing scanner communication..." -ForegroundColor Yellow
Write-Host "   Starting ScannerBridge..." -ForegroundColor Gray

$bridgePath = Join-Path $PSScriptRoot "ScannerBridge\bin\Debug\ScannerBridge.exe"
$process = Start-Process -FilePath $bridgePath -WorkingDirectory (Split-Path $bridgePath) -PassThru -WindowStyle Normal

Start-Sleep -Seconds 3

Write-Host "   Testing scanner API..." -ForegroundColor Gray
try {
    $response = Invoke-RestMethod -Uri "http://localhost:8765/test" -Method GET -TimeoutSec 10
    
    if ($response.success) {
        Write-Host "   [OK] Scanner is working!" -ForegroundColor Green
        Write-Host "   Message: $($response.message)" -ForegroundColor Green
        Write-Host "   Device Count: $($response.deviceCount)" -ForegroundColor Green
    } else {
        Write-Host "   [FAIL] Scanner test failed" -ForegroundColor Red
        Write-Host "   Message: $($response.message)" -ForegroundColor Red
        Write-Host "   Step: $($response.step)" -ForegroundColor Red
    }
} catch {
    Write-Host "   [FAIL] Could not connect to ScannerBridge" -ForegroundColor Red
    Write-Host "   Error: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host ""
Write-Host "Press any key to stop ScannerBridge and exit..."
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")

Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
Write-Host "Done." -ForegroundColor Cyan

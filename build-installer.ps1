$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc  = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path $csc)) { throw "csc.exe (.NET Framework 4.0/4.5+) not found" }

$sma = Get-ChildItem "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Management.Automation" -Recurse -Filter System.Management.Automation.dll -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $sma) {
    # Check fallback locations
    $smaPath = Join-Path $root 'bin\System.Management.Automation.dll'
    if (Test-Path $smaPath) {
        $sma = Get-Item $smaPath
    } else {
        throw 'System.Management.Automation.dll (Windows PowerShell 5.1) not found in GAC or bin.'
    }
}

$bin = Join-Path $root 'bin'
New-Item -ItemType Directory -Force $bin | Out-Null
Copy-Item $sma.FullName $bin -Force

Write-Host "=== 1/4 Compiling Standalone Outlook Connection Simulator ===" -ForegroundColor Cyan
& "$root\build-simulator.ps1"
if ($LASTEXITCODE -ne 0) { throw "Compilation of OutlookConnectionSimulator.exe failed!" }

Write-Host "=== 2/4 Compiling ExchangeTroubleshooter.exe ===" -ForegroundColor Cyan
$srcFiles = Get-ChildItem "$root\src" -Recurse -Filter "*.cs" | Where-Object { 
    $_.FullName -notmatch '\\Installer\\' -and $_.FullName -notmatch '\\OutlookSimulator\\' 
} | ForEach-Object { $_.FullName }
& $csc /nologo /target:winexe /platform:anycpu /optimize+ "/out:$bin\ExchangeTroubleshooter.exe" `
  /r:System.dll /r:System.Core.dll /r:System.Data.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
  /r:System.DirectoryServices.dll /r:System.Xml.dll /r:System.Xml.Linq.dll "/r:$($sma.FullName)" $srcFiles

if ($LASTEXITCODE -ne 0) { throw "Compilation of ExchangeTroubleshooter.exe failed!" }
Write-Host "Compiled: $bin\ExchangeTroubleshooter.exe" -ForegroundColor Green
Copy-Item "$bin\ExchangeTroubleshooter.exe" "$root\ExchangeTroubleshooter.exe" -Force

Write-Host "=== 3/4 Creating Payload Archive ===" -ForegroundColor Cyan
Add-Type -AssemblyName 'System.IO.Compression.FileSystem'
$payloadZip = Join-Path $bin 'payload.zip'
if (Test-Path $payloadZip) { Remove-Item $payloadZip -Force }

$tempPayloadDir = Join-Path $bin 'temp_payload'
if (Test-Path $tempPayloadDir) { Remove-Item $tempPayloadDir -Recurse -Force }
New-Item -ItemType Directory -Force $tempPayloadDir | Out-Null

Copy-Item "$bin\ExchangeTroubleshooter.exe" $tempPayloadDir -Force
Copy-Item "$bin\OutlookConnectionSimulator.exe" $tempPayloadDir -Force
Copy-Item "$bin\System.Management.Automation.dll" $tempPayloadDir -Force
if (Test-Path "$root\README.txt") {
    Copy-Item "$root\README.txt" $tempPayloadDir -Force
}

[System.IO.Compression.ZipFile]::CreateFromDirectory($tempPayloadDir, $payloadZip)
Remove-Item $tempPayloadDir -Recurse -Force
Write-Host "Created payload archive: $payloadZip ($( (Get-Item $payloadZip).Length / 1KB ) KB)" -ForegroundColor Green

Write-Host "=== 4/4 Compiling Self-Extracting Installer (ExchangeTroubleshooter_Setup.exe) ===" -ForegroundColor Cyan
$setupExe = Join-Path $root 'ExchangeTroubleshooter_Setup.exe'
$installerSrc = Join-Path $root 'src\Installer\SetupProgram.cs'

& $csc /nologo /target:winexe /platform:anycpu /optimize+ "/out:$setupExe" `
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
  /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
  "/resource:$payloadZip,payload.zip" "$installerSrc"

if ($LASTEXITCODE -ne 0) { throw "Compilation of ExchangeTroubleshooter_Setup.exe failed!" }

Remove-Item $payloadZip -Force
Write-Host "=================================================================" -ForegroundColor Green
Write-Host "SUCCESS! Self-Extracting Installation built successfully at:" -ForegroundColor Green
Write-Host "  $setupExe" -ForegroundColor Yellow
Write-Host "File size: $((Get-Item $setupExe).Length / 1KB) KB" -ForegroundColor Green
Write-Host "=================================================================" -ForegroundColor Green

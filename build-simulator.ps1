$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path $csc)) { throw "csc.exe (.NET Framework 4.0/4.5+) not found" }

$bin = Join-Path $root 'bin'
New-Item -ItemType Directory -Force $bin | Out-Null

$outExeRoot = Join-Path $root 'OutlookConnectionSimulator.exe'
$outExeBin  = Join-Path $bin  'OutlookConnectionSimulator.exe'

$simFiles = Get-ChildItem "$root\src\OutlookSimulator" -Filter "*.cs" | ForEach-Object { $_.FullName }

Write-Host "=== Compiling Standalone Outlook Connection Simulator ===" -ForegroundColor Cyan
& $csc /nologo /target:winexe /platform:anycpu /optimize+ "/out:$outExeRoot" `
  /r:System.dll /r:System.Core.dll /r:System.Data.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
  /r:System.DirectoryServices.dll /r:System.Xml.dll /r:System.Xml.Linq.dll $simFiles

if ($LASTEXITCODE -ne 0) { throw "Compilation of OutlookConnectionSimulator.exe failed!" }

Copy-Item $outExeRoot $outExeBin -Force

Write-Host "=================================================================" -ForegroundColor Green
Write-Host "SUCCESS! Standalone Outlook Simulator built successfully at:" -ForegroundColor Green
Write-Host "  $outExeRoot" -ForegroundColor Yellow
Write-Host "File size: $((Get-Item $outExeRoot).Length / 1KB) KB" -ForegroundColor Green
Write-Host "=================================================================" -ForegroundColor Green

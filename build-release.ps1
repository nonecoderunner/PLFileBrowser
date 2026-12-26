$ErrorActionPreference = "Stop"

$ProjectDir = $PSScriptRoot
$ReleaseDir = Join-Path $ProjectDir "Release"
$TempZip    = Join-Path $env:TEMP "PLFileBrowser-win-x64.zip"
$FinalZip   = Join-Path $ReleaseDir "PLFileBrowser-win-x64.zip"

Write-Host "1. Cleaning old Release folder..." -ForegroundColor Cyan
if (Test-Path $ReleaseDir) { Remove-Item $ReleaseDir -Recurse -Force }
if (Test-Path $TempZip)    { Remove-Item $TempZip -Force }

Write-Host "2. Building and publishing without .pdb files..." -ForegroundColor Cyan
dotnet publish $ProjectDir -c Release -o $ReleaseDir -p:DebugType=none --nologo

Write-Host "3. Removing any leftover .pdb files and copying README docs..." -ForegroundColor Cyan
Get-ChildItem -Path $ReleaseDir -Filter "*.pdb" -Recurse | Remove-Item -Force
foreach ($doc in @("README.md", "README.sv.md")) {
    $docPath = Join-Path $ProjectDir $doc
    if (Test-Path $docPath) { Copy-Item $docPath -Destination $ReleaseDir -Force }
}

Write-Host "4. Compressing into Release\PLFileBrowser-win-x64.zip..." -ForegroundColor Cyan
Compress-Archive -Path "$ReleaseDir\*" -DestinationPath $TempZip -Force
Move-Item -Path $TempZip -Destination $FinalZip -Force

Write-Host "`nDone! Ready-to-share release created at:" -ForegroundColor Green
Write-Host "  Folder: $ReleaseDir"
Write-Host "  Zip:    $FinalZip"

# Comprime la última build de Windows en un .zip para pasarle al supervisor.
# Queda en builds\Litoral-<versión>-<fecha>.zip (no se sube a GitHub).
# Uso: powershell -ExecutionPolicy Bypass -File tools\publish-build.ps1
. (Join-Path $PSScriptRoot 'unity-common.ps1')

if (-not (Test-Path $GameExe)) { throw "No hay build. Correr primero tools\build-windows.ps1" }

$versionFile = Join-Path $WindowsBuildPath 'version.txt'
$version = if (Test-Path $versionFile) { (Get-Content $versionFile -Raw).Trim() } else { 'sin-version' }
$zip = Join-Path $BuildsPath ("Litoral-{0}-{1}.zip" -f $version, (Get-Date -Format 'yyyy-MM-dd'))
if (Test-Path $zip) { Remove-Item $zip }

# Los archivos de depuración no hacen falta para jugar.
$items = Get-ChildItem $WindowsBuildPath | Where-Object { $_.Name -notlike '*_BurstDebugInformation_DoNotShip' -and $_.Name -notlike '*_BackUpThisFolder_ButDontShipItWithYourGame' }
Compress-Archive -Path $items.FullName -DestinationPath $zip
$mb = [math]::Round((Get-Item $zip).Length / 1MB, 1)
Write-Host "Listo: $zip ($mb MB). Para jugar: descomprimir y abrir Litoral.exe." -ForegroundColor Green

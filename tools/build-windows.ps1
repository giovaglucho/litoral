# Compila el juego para Windows en builds\windows\Litoral.exe.
# Uso: powershell -ExecutionPolicy Bypass -File tools\build-windows.ps1 [-Run]
#   -Run  al terminar, abre el juego.
param([switch]$Run)
. (Join-Path $PSScriptRoot 'unity-common.ps1')

Write-Host "Compilando para Windows en $WindowsBuildPath ..." -ForegroundColor Cyan
$started = Get-Date
Invoke-Unity -LogName 'build-windows' -Arguments @(
    '-quit', '-buildTarget', 'Win64',
    '-executeMethod', 'Litoral.Editor.WindowsBuild.Build',
    '-buildOutput', "`"$WindowsBuildPath`""
) | Out-Null

if (-not (Test-Path $GameExe)) { throw "La build no generó $GameExe" }
$minutes = [math]::Round(((Get-Date) - $started).TotalMinutes, 1)
Write-Host "Build lista ($minutes min): $GameExe" -ForegroundColor Green

if ($Run) { & (Join-Path $PSScriptRoot 'run-windows.ps1') }

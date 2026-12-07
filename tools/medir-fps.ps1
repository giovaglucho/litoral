# Mide los FPS de la prueba de arte (H1.2): abre el juego, la cámara da una vuelta por la esquina (70 s)
# sin límite de FPS, guarda el resultado en resultado-fps.txt al lado del juego y lo muestra.
# Uso: powershell -ExecutionPolicy Bypass -File tools\medir-fps.ps1 [-Ancho 1920] [-Alto 1080] [-Ventana]
param(
    [int]$Ancho = 1920,
    [int]$Alto = 1080,
    [switch]$Ventana
)
. (Join-Path $PSScriptRoot 'unity-common.ps1')

if (-not (Test-Path $GameExe)) { throw "No hay build. Correr primero tools\build-windows.ps1" }
$resultado = Join-Path $WindowsBuildPath 'resultado-fps.txt'
if (Test-Path $resultado) { Remove-Item $resultado }
$pantalla = if ($Ventana) { '0' } else { '1' }
Write-Host "Midiendo a ${Ancho}x${Alto} (unos 75 segundos, no toques nada)..." -ForegroundColor Cyan
$proceso = Start-Process -FilePath $GameExe -WorkingDirectory $WindowsBuildPath -PassThru -ArgumentList @(
    '-benchmark', '-screen-width', $Ancho, '-screen-height', $Alto, '-screen-fullscreen', $pantalla,
    '-logFile', "`"$(Join-Path $BuildsPath 'medir-fps.log')`"")
if (-not $proceso.WaitForExit(180000)) { $proceso.Kill(); throw 'El juego no terminó la medición en 3 minutos.' }
if (-not (Test-Path $resultado)) { throw "No se generó $resultado. Log: $(Join-Path $BuildsPath 'medir-fps.log')" }
Get-Content $resultado -Encoding UTF8 | Write-Host

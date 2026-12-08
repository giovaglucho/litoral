# Mide el movimiento a pie jugando la build (MB.3): trote, frenada, correr (adelante, de costado, para atrás),
# agachado, arrancar dándose vuelta, vuelta de golpe y saltos. Deja en builds\movimiento\:
#   <Etiqueta>.json (valores medidos), <Etiqueta>.csv (posición tick a tick) y <Etiqueta>.mp4 (video de las pruebas).
# Con -Hoja arma además builds\movimiento\hoja.png comparando antes y después (necesita los dos).
# Uso: powershell -ExecutionPolicy Bypass -File tools\medir-movimiento.ps1 -Etiqueta antes|despues [-Hoja]
param([Parameter(Mandatory = $true)][string]$Etiqueta, [switch]$Hoja)
. (Join-Path $PSScriptRoot 'unity-common.ps1')

if (-not (Test-Path $GameExe)) { throw "No hay build. Correr primero tools\build-windows.ps1" }
$ffmpeg = (Get-Command ffmpeg -ErrorAction SilentlyContinue).Source
if (-not $ffmpeg) { throw 'No encontré ffmpeg (se instala con: winget install Gyan.FFmpeg).' }

$salida = Join-Path $BuildsPath 'movimiento'
New-Item -ItemType Directory -Force $salida | Out-Null
$frames = Join-Path $BuildsPath 'movimiento-cuadros'
if (Test-Path $frames) { Remove-Item -Recurse -Force $frames }
New-Item -ItemType Directory -Force $frames | Out-Null
$log = Join-Path $BuildsPath 'ultima-medicion.log'

Write-Host 'Midiendo el movimiento (el juego se abre y se cierra solo)...' -ForegroundColor Cyan
$arguments = @('-prueba-movimiento', "`"$frames`"", '-sin-policia', '-logFile', "`"$log`"", '-screen-width', '1280', '-screen-height', '720', '-screen-fullscreen', '0')
$process = Start-Process -FilePath $GameExe -ArgumentList $arguments -PassThru
if (-not $process.WaitForExit(300000)) { $process.Kill(); throw "La medición no terminó en 5 minutos. Log: $log" }
if (-not (Test-Path (Join-Path $frames 'medicion.json'))) { throw "La prueba no escribió la medición. Log: $log" }

Copy-Item (Join-Path $frames 'medicion.json') (Join-Path $salida "$Etiqueta.json") -Force
Copy-Item (Join-Path $frames 'muestras.csv') (Join-Path $salida "$Etiqueta.csv") -Force
$video = Join-Path $salida "$Etiqueta.mp4"
& $ffmpeg -loglevel error -y -framerate 30 -i (Join-Path $frames 'cuadro_%05d.jpg') -vf 'scale=trunc(iw/2)*2:trunc(ih/2)*2' -c:v libx264 -pix_fmt yuv420p -crf 20 $video
if ($LASTEXITCODE -ne 0) { throw 'ffmpeg falló.' }
Remove-Item -Recurse -Force $frames
Get-Content (Join-Path $salida "$Etiqueta.json") | Write-Host
Write-Host "Video: $video" -ForegroundColor Green

if ($Hoja) {
    python (Join-Path $PSScriptRoot 'movimiento_hoja.py') $salida
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo armar la hoja.' }
}

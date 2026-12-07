# Barrio de prueba H2.1: importa el modelo del barrio (tools/modelar.ps1 -Que barrio), arma la escena Barrio
# (río, Puente con el Paso de salida, jugador) y saca capturas desde el editor. Quedan en builds\barrio\.
# Uso: powershell -ExecutionPolicy Bypass -File tools\prueba-barrio.ps1
. (Join-Path $PSScriptRoot 'unity-common.ps1')

$capturas = Join-Path $BuildsPath 'barrio'
New-Item -ItemType Directory -Force -Path $capturas | Out-Null
Invoke-Unity -LogName 'prueba-barrio' -Arguments @(
    '-quit', '-executeMethod', 'Litoral.Editor.Urp.NeighborhoodSceneBuilder.BuildAndCapture',
    '-capturas', "`"$capturas`""
) | Out-Null
Get-Content (Join-Path $LogsPath 'prueba-barrio.log') | Where-Object { $_ -like '`[Litoral`]*' } | ForEach-Object { Write-Host "  $_" }
Write-Host "Capturas en $capturas" -ForegroundColor Green

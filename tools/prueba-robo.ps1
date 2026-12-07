# Prueba de robo H1.3: arma la escena PruebaRobo (kiosco, panel de alarma, empleado, policía) y saca
# capturas desde el editor (sin compilar el juego). Las capturas quedan en builds\robo\.
# Uso: powershell -ExecutionPolicy Bypass -File tools\prueba-robo.ps1
. (Join-Path $PSScriptRoot 'unity-common.ps1')

$capturas = Join-Path $BuildsPath 'robo'
New-Item -ItemType Directory -Force -Path $capturas | Out-Null
Invoke-Unity -LogName 'prueba-robo' -Arguments @(
    '-quit', '-executeMethod', 'Litoral.Editor.Urp.RobberyTestSceneBuilder.BuildAndCapture',
    '-capturas', "`"$capturas`""
) | Out-Null
Get-Content (Join-Path $LogsPath 'prueba-robo.log') | Where-Object { $_ -like '`[Litoral`]*' } | ForEach-Object { Write-Host "  $_" }
Write-Host "Capturas en $capturas" -ForegroundColor Green

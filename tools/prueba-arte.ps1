# Prueba de arte H1.2: importa el arte propio en Unity, arma la escena PruebaArte y saca capturas
# desde el editor (sin compilar el juego). Las capturas quedan en builds\arte\unity\.
# Uso: powershell -ExecutionPolicy Bypass -File tools\prueba-arte.ps1
. (Join-Path $PSScriptRoot 'unity-common.ps1')

$capturas = Join-Path $BuildsPath 'arte\unity'
New-Item -ItemType Directory -Force -Path $capturas | Out-Null
Invoke-Unity -LogName 'prueba-arte' -Arguments @(
    '-quit', '-executeMethod', 'Litoral.Editor.Urp.ArtTestSceneBuilder.BuildAndCapture',
    '-capturas', "`"$capturas`""
) | Out-Null
Get-Content (Join-Path $LogsPath 'prueba-arte.log') | Where-Object { $_ -like '`[Litoral`]*' } | ForEach-Object { Write-Host "  $_" }
Write-Host "Capturas en $capturas" -ForegroundColor Green

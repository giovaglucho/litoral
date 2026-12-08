# Auditoría del mapa (MB.2): recorre a pie todo lo alcanzable del barrio y marca dónde la cámara oculta al personaje
# o se mete en una pared, los pasos más angostos que 2,4 m, lo que se atraviesa y las marcas a las que no se llega.
# Necesita la escena Barrio generada (tools/prueba-barrio.ps1). Sale en builds\auditoria\ (mapa de calor y JSON).
# Uso: powershell -ExecutionPolicy Bypass -File tools\auditar-mapa.ps1 [-Salida <carpeta>]
param([string]$Salida = '', [string]$Sonda = '', [string]$Ocultar = '', [string]$Lugar = '')
. (Join-Path $PSScriptRoot 'unity-common.ps1')

if (-not $Salida) { $Salida = Join-Path $BuildsPath $(if ($Lugar -eq 'parador') { 'auditoria-parador' } else { 'auditoria' }) }
New-Item -ItemType Directory -Force -Path $Salida | Out-Null
$Salida = (Resolve-Path $Salida).Path
$argumentos = @('-quit', '-executeMethod', 'Litoral.Editor.Urp.MapAudit.Run', '-salida', "`"$Salida`"")
if ($Sonda) { $argumentos += @('-sonda', $Sonda) }   # x,z: anota en el log qué frena el recorrido ahí
if ($Lugar) { $argumentos += @('-lugar', $Lugar) }   # parador: recorre el Parador (H3.2) en vez del barrio
if ($Ocultar) { $argumentos += @('-ocultar', $Ocultar) }   # distancia a la que se oculta el personaje (para comparar con la cámara vieja)
Invoke-Unity -LogName 'auditar-mapa' -Arguments $argumentos | Out-Null
Get-Content (Join-Path $LogsPath 'auditar-mapa.log') | Where-Object { $_ -like '`[Litoral`]*' } | ForEach-Object { Write-Host "  $_" }
& python (Join-Path $PSScriptRoot 'auditoria_hoja.py') $Salida
Write-Host "Auditoría en $Salida" -ForegroundColor Green

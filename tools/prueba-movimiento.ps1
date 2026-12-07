# Prueba H1.2 (descartable): genera la costanera con el personaje en 3ra persona y compila la build Web.
# Uso: powershell -ExecutionPolicy Bypass -File tools\prueba-movimiento.ps1 [-Serve]
param([switch]$Serve)
. (Join-Path $PSScriptRoot 'unity-common.ps1')

Write-Host 'Generando la prueba de movimiento...' -ForegroundColor Cyan
Invoke-Unity -LogName 'movimiento' -Arguments @('-quit', '-executeMethod', 'Litoral.Editor.Urp.Pruebas.MovementTestBuilder.Build') | Out-Null

& (Join-Path $PSScriptRoot 'build-web.ps1') -Serve:$Serve

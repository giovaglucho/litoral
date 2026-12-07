# Prueba H1.1 (descartable): genera la escena de la costanera y compila la build Web.
# Uso: powershell -ExecutionPolicy Bypass -File tools\prueba-costanera.ps1 [-Serve]
param([switch]$Serve)
. (Join-Path $PSScriptRoot 'unity-common.ps1')

Write-Host 'Generando la escena de la costanera...' -ForegroundColor Cyan
Invoke-Unity -LogName 'costanera' -Arguments @('-quit', '-executeMethod', 'Litoral.Editor.Urp.Pruebas.CostaneraBuilder.Build') | Out-Null

& (Join-Path $PSScriptRoot 'build-web.ps1') -Serve:$Serve

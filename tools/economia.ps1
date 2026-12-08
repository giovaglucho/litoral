# Planilla de economía: juega miles de golpes al kiosco y contenedores de basura con los datos actuales y anota
# cuánto deja cada uno por nivel de fama (builds\economia\<etiqueta>.json). Con -Hoja arma la hoja comparativa
# (builds\economia\hoja.png) a partir de antes.json y despues.json (necesita Python con matplotlib).
# Uso: powershell -ExecutionPolicy Bypass -File tools\economia.ps1 -Etiqueta antes|despues [-Hoja]
param(
    [string] $Etiqueta = 'actual',
    [switch] $Hoja
)
. (Join-Path $PSScriptRoot 'unity-common.ps1')

Invoke-Unity -LogName 'economia' -Arguments @(
    '-quit', '-nographics', '-executeMethod', 'Litoral.Editor.EconomyReport.Run', '-etiqueta', $Etiqueta
) | Out-Null
Get-Content (Join-Path $LogsPath 'economia.log') | Where-Object { $_ -like '`[Litoral`]*' } | ForEach-Object { Write-Host "  $_" }

if ($Hoja) {
    $carpeta = Join-Path $BuildsPath 'economia'
    python (Join-Path $PSScriptRoot 'economia_hoja.py') $carpeta
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo armar la hoja' }
    Write-Host "Hoja en $(Join-Path $carpeta 'hoja.png')" -ForegroundColor Green
}

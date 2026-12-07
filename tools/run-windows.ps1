# Abre la última build de Windows.
# Uso: powershell -ExecutionPolicy Bypass -File tools\run-windows.ps1 [-Captura <archivo.png>]
#   -Captura  el juego guarda una captura a los 3 segundos y se cierra solo (para pruebas).
param([string]$Captura)
. (Join-Path $PSScriptRoot 'unity-common.ps1')

if (-not (Test-Path $GameExe)) { throw "No hay build. Correr primero tools\build-windows.ps1" }

if ($Captura) {
    $Captura = [System.IO.Path]::GetFullPath($Captura)
    if (Test-Path $Captura) { Remove-Item $Captura }
    $log = Join-Path $BuildsPath 'ultima-prueba.log'
    $process = Start-Process -FilePath $GameExe -ArgumentList @('-captura', "`"$Captura`"", '-logFile', "`"$log`"") -PassThru
    if (-not $process.WaitForExit(60000)) { $process.Kill(); throw 'El juego no se cerró solo en 60 s.' }
    if (-not (Test-Path $Captura)) { throw "El juego no guardó la captura. Log: $log" }
    Write-Host "Captura: $Captura" -ForegroundColor Green
} else {
    Start-Process -FilePath $GameExe -WorkingDirectory $WindowsBuildPath | Out-Null
    Write-Host 'Juego abierto.' -ForegroundColor Green
}

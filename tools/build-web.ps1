# Compila la build Web en game\Build\Web.
# Uso: powershell -ExecutionPolicy Bypass -File tools\build-web.ps1 [-Serve]
#   -Serve  al terminar, levanta el servidor local y abre el navegador.
param([switch]$Serve)
. (Join-Path $PSScriptRoot 'unity-common.ps1')

$output = Join-Path $ProjectPath 'Build\Web'
Write-Host "Compilando build Web en $output ..." -ForegroundColor Cyan
$started = Get-Date
Invoke-Unity -LogName 'build-web' -Arguments @(
    '-quit', '-buildTarget', 'WebGL',
    '-executeMethod', 'Litoral.Editor.WebBuild.Build',
    '-buildOutput', "`"$output`""
) | Out-Null

if (-not (Test-Path (Join-Path $output 'index.html'))) { throw "La build no generó index.html en $output" }
$minutes = [math]::Round(((Get-Date) - $started).TotalMinutes, 1)
Write-Host "Build Web lista ($minutes min)." -ForegroundColor Green

if ($Serve) { & (Join-Path $PSScriptRoot 'serve-web.ps1') -Root $output }

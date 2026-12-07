# Crea y prepara el proyecto Unity en game/ sin abrir el editor.
# Unity arma los archivos del proyecto a partir de Assets/ y Packages/manifest.json,
# instala los paquetes, configura URP y el ejecutable, y genera la escena de arranque.
# Uso: powershell -ExecutionPolicy Bypass -File tools\setup-project.ps1
. (Join-Path $PSScriptRoot 'unity-common.ps1')

Write-Host "Unity: $(Find-UnityEditor)" -ForegroundColor Cyan
Write-Host 'Creando el proyecto, instalando paquetes y generando la escena...' -ForegroundColor Cyan
Invoke-Unity -LogName 'setup' -Arguments @(
    '-quit', '-buildTarget', 'Win64',
    '-executeMethod', 'Litoral.Editor.Urp.ProjectConfigurator.Run'
) | Out-Null
Write-Host 'Proyecto listo.' -ForegroundColor Green

# Crea/prepara el proyecto Unity en game/ sin abrir el editor:
#  1) Unity crea los archivos del proyecto e instala URP y Test Framework.
#  2) Configura URP y genera la escena Boot.
# Uso: powershell -ExecutionPolicy Bypass -File tools\setup-project.ps1
. (Join-Path $PSScriptRoot 'unity-common.ps1')

Write-Host "Unity: $(Find-UnityEditor)" -ForegroundColor Cyan

Write-Host '[1/2] Creando proyecto e instalando paquetes...' -ForegroundColor Cyan
Invoke-Unity -LogName 'setup-packages' -Arguments @('-executeMethod', 'Litoral.Editor.PackageInstaller.Run') | Out-Null

Write-Host '[2/2] Configurando URP y generando la escena...' -ForegroundColor Cyan
Invoke-Unity -LogName 'setup-configure' -Arguments @('-quit', '-executeMethod', 'Litoral.Editor.Urp.ProjectConfigurator.Run') | Out-Null

Write-Host 'Proyecto listo.' -ForegroundColor Green

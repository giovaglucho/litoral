# Permite que otras computadoras de la red de casa abran la build servida por tools\serve-web.ps1 -Lan.
# Hace dos cambios en Windows (pide permiso de administrador una sola vez):
#   1) reserva la dirección http://+:<Puerto>/ para el servidor de PowerShell;
#   2) abre ese puerto TCP en el firewall, solo para redes del perfil indicado.
# Uso: powershell -ExecutionPolicy Bypass -File tools\habilitar-red.ps1 [-Port 8080] [-NetworkProfile Private] [-Remove]
#   -Remove  deshace los dos cambios.
param(
    [int]$Port = 8080,
    [ValidateSet('Private', 'Public', 'Domain')] [string]$NetworkProfile = 'Private',
    [switch]$Remove
)
$ErrorActionPreference = 'Stop'
$ruleName = "Litoral build web (puerto $Port)"

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    $arguments = @('-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"", '-Port', $Port, '-NetworkProfile', $NetworkProfile)
    if ($Remove) { $arguments += '-Remove' }
    $process = Start-Process powershell -Verb RunAs -ArgumentList $arguments -Wait -PassThru
    exit $process.ExitCode
}

$url = "http://+:$Port/"
if ($Remove) {
    netsh http delete urlacl url=$url | Out-Null
    Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue | Remove-NetFirewallRule
    Write-Host 'Acceso desde la red deshabilitado.'
    exit 0
}

# WD = "Todos" (el SID no depende del idioma de Windows).
netsh http delete urlacl url=$url 2>$null | Out-Null
netsh http add urlacl url=$url sddl='D:(A;;GX;;;WD)' | Out-Null
if ($LASTEXITCODE -ne 0) { throw "No se pudo reservar $url" }

Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue | Remove-NetFirewallRule
New-NetFirewallRule -DisplayName $ruleName -Direction Inbound -Protocol TCP -LocalPort $Port -Profile $NetworkProfile -Action Allow | Out-Null
Write-Host "Listo: puerto $Port abierto para redes '$NetworkProfile'."

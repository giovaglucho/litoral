# Funciones para correr Blender sin ventana desde los scripts de tools/. No se ejecuta solo.
# Se usa la versión portátil oficial (la de la Microsoft Store no acepta scripts por consola).
$ErrorActionPreference = 'Stop'

$script:BlenderVersion = '5.3.0'
$script:RepoRoot   = Split-Path -Parent $PSScriptRoot
$script:BlenderScripts = Join-Path $PSScriptRoot 'blender'

function Find-Blender {
    if ($env:LITORAL_BLENDER -and (Test-Path $env:LITORAL_BLENDER)) { return $env:LITORAL_BLENDER }
    $carpeta = "blender-$BlenderVersion-windows-x64\blender.exe"
    $candidatos = @(
        (Join-Path (Split-Path -Parent $RepoRoot) "herramientas\$carpeta"),
        (Join-Path $env:ProgramFiles "Blender Foundation\Blender $($BlenderVersion.Substring(0,3))\blender.exe")
    )
    foreach ($p in $candidatos) { if (Test-Path $p) { return $p } }
    throw "No encontré Blender $BlenderVersion portátil. Bajalo de https://download.blender.org/release/ a D:\Code\herramientas o definí LITORAL_BLENDER."
}

function Invoke-Blender {
    param(
        [Parameter(Mandatory)] [string]   $Script,
        [string[]] $Arguments = @(),
        # Con complementos instalados (MPFB para el personaje); si no, Blender arranca de fábrica
        [switch]   $ConComplementos
    )
    $blender = Find-Blender
    $ruta = Join-Path $BlenderScripts $Script
    $logs = Join-Path $RepoRoot 'builds\logs'
    New-Item -ItemType Directory -Force -Path $logs | Out-Null
    $log = Join-Path $logs ("blender-" + [IO.Path]::GetFileNameWithoutExtension($Script) + ".log")
    Write-Host "  Blender $Script $($Arguments -join ' ')" -ForegroundColor DarkGray
    # Blender escribe avisos en stderr; no son errores
    $ErrorActionPreference = 'Continue'
    [string[]] $inicio = if ($ConComplementos) { @() } else { @("--factory-startup") }
    & $blender --background @inicio --python-exit-code 1 --python $ruta -- @Arguments *> $log
    $codigo = $LASTEXITCODE
    $ErrorActionPreference = 'Stop'
    Get-Content $log | Where-Object { $_ -like 'LITORAL*' } | ForEach-Object { Write-Host "  $_" }
    if ($codigo -ne 0) {
        Get-Content $log -Tail 30 | Write-Host
        throw "Blender terminó con código $codigo ($Script). Log: $log"
    }
}

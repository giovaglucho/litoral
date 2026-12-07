# Genera modelos y renders con Blender por script (sin abrir ventanas).
#   modelar.ps1 -Que auto  -> auto de gama baja: texturas horneadas y FBX en game/Assets/Litoral/Art/Propio/Vehiculos/,
#                             fotos de control en builds/arte/auto/
#   modelar.ps1 -Que esquina -> esquina de la Ciudad: texturas, carteles y FBX en game/Assets/Litoral/Art/Propio/Ciudad/Esquina/,
#                               fotos de control en builds/arte/esquina/
#   modelar.ps1 -Que personaje -> personaje vestido (cuerpo MPFB + ropa propia), fotos en builds/arte/personaje/
param(
    [ValidateSet('auto', 'esquina', 'personaje')] [string] $Que = 'auto'
)
. (Join-Path $PSScriptRoot 'blender-common.ps1')

$salida = Join-Path $RepoRoot "builds\arte\$Que"
New-Item -ItemType Directory -Force -Path $salida | Out-Null

switch ($Que) {
    'auto'    { Invoke-Blender -Script 'auto.py' -Arguments @($salida) }
    'esquina' { Invoke-Blender -Script 'ciudad.py' -Arguments @($salida) }
    'personaje' { Invoke-Blender -Script 'personaje.py' -Arguments @($salida) -ConComplementos }
}

# Hoja de contactos con las vistas (necesita ffmpeg)
$ffmpeg = Get-Command ffmpeg -ErrorAction SilentlyContinue
if ($ffmpeg -and (Test-Path (Join-Path $salida 'vista-01.png'))) {
    $hoja = Join-Path $salida "$Que-vistas.jpg"
    & $ffmpeg.Source -y -loglevel error -i (Join-Path $salida 'vista-%02d.png') -vf 'scale=640:-1,tile=2x4' -frames:v 1 -q:v 3 $hoja
    Write-Host "Hoja de vistas: $hoja" -ForegroundColor Green
}
Write-Host "Listo: $salida" -ForegroundColor Green

# Genera modelos y renders con Blender por script (sin abrir ventanas).
#   modelar.ps1 -Que auto  -> auto de gama baja: texturas horneadas y FBX en game/Assets/Litoral/Art/Propio/Vehiculos/,
#                             fotos de control en builds/arte/auto/
#   modelar.ps1 -Que esquina -> esquina de la Ciudad: texturas, carteles y FBX en game/Assets/Litoral/Art/Propio/Ciudad/Esquina/,
#                               fotos de control en builds/arte/esquina/
#   modelar.ps1 -Que personaje -> personaje vestido (cuerpo MPFB + ropa propia), fotos en builds/arte/personaje/
#   modelar.ps1 -Que barrio  -> barrio de prueba (H2.1) en game/Assets/Litoral/Art/Propio/Ciudad/Barrio/, fotos en builds/arte/barrio/
#                               (usa las texturas de la esquina: generarla antes)
#   modelar.ps1 -Que furgon  -> furgón del reducidor (H2.4) en game/Assets/Litoral/Art/Propio/Vehiculos/Furgon/,
#                               fotos de control en builds/arte/furgon/
#   modelar.ps1 -Que parador -> El Parador (H3.2) en game/Assets/Litoral/Art/Propio/Cordon/Parador/, fotos en builds/arte/parador/
#   modelar.ps1 -Que iconos -> íconos de los objetos (fotos 3/4 con fondo transparente) en builds/arte/iconos/
#   modelar.ps1 -Que contenedor -> contenedor de basura verde en game/Assets/Litoral/Art/Propio/Ciudad/Contenedor/,
#                               fotos de control en builds/arte/contenedor/
param(
    [ValidateSet('auto', 'esquina', 'personaje', 'barrio', 'furgon', 'contenedor', 'parador', 'iconos')] [string] $Que = 'auto',
    # Solo para -Que iconos: qué objetos renderizar (sin nada, todos)
    [string[]] $Solo = @()
)
. (Join-Path $PSScriptRoot 'blender-common.ps1')

$salida = Join-Path $RepoRoot "builds\arte\$Que"
New-Item -ItemType Directory -Force -Path $salida | Out-Null

switch ($Que) {
    'auto'    { Invoke-Blender -Script 'auto.py' -Arguments @($salida) }
    'esquina' { Invoke-Blender -Script 'ciudad.py' -Arguments @($salida) }
    'barrio'  { Invoke-Blender -Script 'barrio.py' -Arguments @($salida) }
    'furgon'  { Invoke-Blender -Script 'furgon.py' -Arguments @($salida) }
    'contenedor' { Invoke-Blender -Script 'contenedor.py' -Arguments @($salida) }
    'parador' { Invoke-Blender -Script 'parador.py' -Arguments @($salida) }
    'iconos'  { Invoke-Blender -Script 'iconos.py' -Arguments (@($salida) + $Solo) }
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

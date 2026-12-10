# Prepara las capturas y los videos de la web de historial (sitio/medios) a partir de builds\ (necesita ffmpeg).
# Las imágenes salen en JPG de 1280 de ancho; los videos, comprimidos a 960 x 540 para que la web cargue rápido.
# Para sumar un hito: agregar sus archivos a la lista de abajo, correr este script y cargar el hito en sitio/datos.js.
# Uso: powershell -ExecutionPolicy Bypass -File tools\sitio-medios.ps1 [-Todo]   (sin -Todo, solo lo que falta)
param([switch]$Todo)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$builds = Join-Path $root 'builds'
$destino = Join-Path $root 'sitio\medios'
$ffmpeg = (Get-Command ffmpeg -ErrorAction SilentlyContinue).Source
if (-not $ffmpeg) { throw 'No encuentro ffmpeg.' }
New-Item -ItemType Directory -Force $destino | Out-Null

# Origen (dentro de builds\) -> nombre en la web. "video.mp4@12" = cuadro del video a los 12 s.
$lista = [ordered]@{
    'captura-h0.png'                          = 'h0-ventana.jpg'
    'captura-h1-1.png'                        = 'h1-1-movimiento.jpg'
    'demo-movimiento.mp4'                     = 'h1-1-movimiento.mp4'
    'arte/auto/vista-01.png'                  = 'h1-2-auto.jpg'
    'arte/esquina/01-esquina-kiosco.png'      = 'h1-2-esquina.jpg'
    'arte/esquina/02-por-la-vereda.png'       = 'h1-2-vereda.jpg'
    'arte/personaje/personaje-vistas.jpg'     = 'h1-2-personaje.jpg'
    'robo/02-frente-del-kiosco.png'           = 'h1-3-kiosco.jpg'
    'robo/05-manos-arriba.png'                = 'h1-3-manos-arriba.jpg'
    'robo/06-policia.png'                     = 'h1-3-policia.jpg'
    'demo-robo.mp4'                           = 'h1-3-robo.mp4'
    'arte/barrio/08-plano.png'                = 'h2-1-plano.jpg'
    'barrio/01-llegando-por-el-puente.png'    = 'h2-1-puente.jpg'
    'barrio/04-la-peatonal.png'               = 'h2-1-peatonal.jpg'
    'barrio/08-el-monumento.png'              = 'h2-1-monumento.jpg'
    'barrio/10-de-arriba.png'                 = 'h2-1-de-arriba.jpg'
    'arte/personaje/detalle-pasamontanas.png' = 'h2-2-pasamontanas.jpg'
    'demo-roles.mp4@8'                        = 'h2-2-entrada.jpg'
    'demo-roles.mp4'                          = 'h2-2-roles.mp4'
    'barrio/11-kiosco-frente.png'             = 'h2-3-frente.jpg'
    'barrio/12-kiosco-salon.png'              = 'h2-3-salon.jpg'
    'barrio/14-kiosco-deposito.png'           = 'h2-3-deposito.jpg'
    'demo-golpe.mp4'                          = 'h2-3-golpe.mp4'
    'demo-arresto.mp4'                        = 'h2-3-arresto.mp4'
    'arte/furgon/vista-01.png'                = 'h2-4-furgon.jpg'
    'barrio/16-reducidor-1.png'               = 'h2-4-reducidor.jpg'
    'barrio/20-reducidor-mesa.png'            = 'h2-4-mesa.jpg'
    'demo-reducidor.mp4@15'                   = 'h2-4-mochila.jpg'
    'demo-reducidor.mp4'                      = 'h2-4-reducidor.mp4'
    'fama/cuadro-4.png'                       = 'h2-5-nivel.jpg'
    'fama/cuadro-17.png'                      = 'h2-5-extra.jpg'
    'fama/cuadro-78.png'                      = 'h2-5-precio.jpg'
    'demo-fama.mp4'                           = 'h2-5-fama.mp4'
    'demo-policia.mp4@35.5'                   = 'h2-6-te-vio.jpg'
    'demo-policia.mp4@50'                     = 'h2-6-perdieron.jpg'
    'demo-policia.mp4@71'                     = 'h2-6-dejaron.jpg'
    'demo-policia.mp4'                        = 'h2-6-policia.mp4'
    'demo-rendicion.mp4@36.6'                 = 'h2-7-manos-arriba.jpg'
    'demo-rendicion.mp4@42.2'                 = 'h2-7-esposando.jpg'
    'demo-rendicion.mp4@46'                   = 'h2-7-parte.jpg'
    'demo-rendicion.mp4'                      = 'h2-7-rendicion.mp4'
    'demo-policia.mp4@30'                     = 'h2-8-alarma.jpg'
    'demo-policia.mp4@40'                     = 'h2-8-persecucion.jpg'
    'demo-reducidor.mp4@84'                   = 'h2-8-reducidor.jpg'
    'demo-policia.mp4@0'                      = 'h2-8-pantalla.mp4'  # @0: la misma fuente que h2-6, regrabada con la pantalla nueva
    'barrio/22-banco-entrando.png'            = 'h3-1-entrada.jpg'
    'barrio/23-banco-salon.png'               = 'h3-1-salon.jpg'
    'barrio/25-banco-cajeros.png'             = 'h3-1-cajeros.jpg'
    'demo-banco.mp4@18'                       = 'h3-1-ventanilla.jpg'
    'demo-banco.mp4'                          = 'h3-1-banco.mp4'
    # Sesión 14: ajustes del GDD 3.0 (videos regrabados; los de arriba quedan como estaban)
    'demo-fama.mp4@2.5'                       = 'g3-fama-arranca-4.jpg'
    'demo-fama.mp4@5.5'                       = 'g3-fama-5.jpg'
    'demo-fama.mp4@80.5'                      = 'g3-fama-precio.jpg'
    'demo-fama.mp4@1'                         = 'g3-fama.mp4'
    'demo-banco.mp4@16.5'                     = 'g3-banco-pregunta.jpg'
    'demo-banco.mp4@19.5'                     = 'g3-banco-abierta.jpg'
    'demo-banco.mp4@26.5'                     = 'g3-banco-cajero.jpg'
    'demo-banco.mp4@1'                        = 'g3-banco.mp4'
    # Sesión 14: mapa, búsqueda, códex, basura y opciones
    'novedades/foto-mapa.png'                 = 'g3-mapa.jpg'
    'novedades/foto-mapa-gps.png'             = 'g3-mapa-gps.jpg'
    'novedades/foto-gps.png'                  = 'g3-gps.jpg'
    'novedades/foto-denunciado.png'           = 'g3-denunciado.jpg'
    'novedades/foto-cerco.png'                = 'g3-cerco.jpg'
    'novedades/foto-cerco-paso.png'           = 'g3-cerco-paso.jpg'
    'novedades/foto-codex.png'                = 'g3-codex.jpg'
    'novedades/foto-codex-consejos.png'       = 'g3-codex-consejos.jpg'
    'novedades/foto-basura-revisando.png'     = 'g3-basura-revisando.jpg'
    'novedades/foto-basura.png'               = 'g3-basura.jpg'
    'novedades/foto-paquete.png'              = 'g3-paquete.jpg'
    'novedades/foto-menu.png'                 = 'g3-menu.jpg'
    'novedades/foto-opciones.png'             = 'g3-opciones.jpg'
    'demo-novedades.mp4'                      = 'g3-novedades.mp4'
    # Sesión 15: equilibrio de la economía
    'economia/hoja.png'                       = 'g3-economia-hoja.jpg'
    'demo-economia.mp4@16.5'                  = 'g3-economia-vitrina.jpg'
    'demo-economia.mp4@77.6'                  = 'g3-economia-reducidor.jpg'
    'demo-economia.mp4@87'                    = 'g3-economia-plata.jpg'
    'demo-economia.mp4'                       = 'g3-economia.mp4'
    # Sesión 15: cámara nueva (MB.2) y auditoría del mapa
    'camara-comparacion.jpg'                  = 'g3-camara-comparacion.jpg'
    'auditoria/hoja.png'                      = 'g3-auditoria.jpg'
    'camara/foto-pasillo-costado-1.png'       = 'g3-camara-pasillo.jpg'
    'camara/foto-calle-arriba.png'            = 'g3-camara-arriba.jpg'
    'camara/foto-baranda.png'                 = 'g3-camara-baranda.jpg'
    'demo-camara.mp4'                         = 'g3-camara.mp4'
    # Sesión 16: moverse, saltar y actuar (MB.3)
    'movimiento/hoja.png'                     = 'g3-movimiento-hoja.jpg'
    'demo-golpe.mp4@52.5'                     = 'g3-revelado.jpg'
    'demo-golpe.mp4@58'                       = 'g3-efectivo.jpg'
    'movimiento/despues.mp4'                  = 'g3-movimiento.mp4'
    'vidrio.mp4'                              = 'g3-vidrio.mp4'
    'demo-golpe.mp4@1'                        = 'g3-golpe.mp4'
    # Sesión 17: HUD limpio (MB.4)
    'hud-despues/hoja-antes-despues.jpg'      = 'g3-hud-hoja.jpg'
    'hud-despues/persecucion-te-vio.png'      = 'g3-hud-persecucion.jpg'
    'hud-despues/rendicion-manos.png'         = 'g3-hud-rendicion.jpg'
    'demo-hud.mp4'                            = 'g3-hud.mp4'
    # Sesión 18: el Parador, parte A (H3.2)
    'parador-parte-a/hoja-lugar.jpg'          = 'h3-2-lugar.jpg'
    'barrio/27-parador-desde-la-ruta.png'     = 'h3-2-ruta.jpg'
    'demo-parador.mp4@24'                     = 'h3-2-lavar.jpg'
    'demo-parador.mp4@51'                     = 'h3-2-destino.jpg'
    'demo-parador.mp4'                        = 'h3-2-parador.mp4'
    # Sesión 18: el Parador, parte B
    'parador-parte-b/hoja.jpg'                = 'h3-2-mercado-hoja.jpg'
    'demo-mercado.mp4@83'                     = 'h3-2-ruleta.jpg'
    'demo-mercado.mp4'                        = 'h3-2-mercado.mp4'
    # Sesión 18: el Parador, parte C
    'parador-parte-c/hoja.jpg'                = 'h3-2-mision-hoja.jpg'
    'demo-mision.mp4@142'                     = 'h3-2-mision.jpg'
    'demo-mision.mp4'                         = 'h3-2-mision.mp4'
    # Sesión 19: todo con E y la rueda (tarea 1) y Cacho y lo decidido (tarea 2)
    'sesion19/hoja.jpg'                       = 'h3-2-cacho-hoja.jpg'
    'sesion19/mercado.jpg'                    = 'h3-2-cacho-mercado.jpg'
    'sesion19/ruleta.jpg'                     = 'h3-2-cacho-ruleta.jpg'
    'sesion19/puerta.jpg'                     = 'h3-2-ganzua-puerta.jpg'
    'sesion19/rendido.jpg'                    = 'h3-2-rendido.jpg'
    'demo-cacho.mp4'                          = 'h3-2-cacho.mp4'
    'demo-ganzua.mp4'                         = 'h3-2-ganzua.mp4'
    'demo-arresto-equipo.mp4'                 = 'h3-2-arresto-equipo.mp4'
    # Sesión 19: la plata como objeto y la ruleta con fichas (tarea 3)
    'demo-fichas.mp4@31'                      = 'h3-2-fichas-cambio.jpg'
    'demo-fichas.mp4@80'                      = 'h3-2-fichas-gano.jpg'
    'demo-fichas.mp4@96'                      = 'h3-2-plata-pilas.jpg'
    'demo-plata-mesa.mp4@45.5'                = 'h3-2-plata-mesa.jpg'
    'demo-cajero-lleno.mp4@17'                = 'h3-2-cajero-lleno.jpg'
    'demo-fichas.mp4'                         = 'h3-2-fichas.mp4'
    'demo-plata-mesa.mp4'                     = 'h3-2-plata-mesa.mp4'
    'demo-cajero-lleno.mp4'                   = 'h3-2-cajero-lleno.mp4'
    'arte/iconos/resumen-a1-a9.jpg'           = 'f5-iconos-cambios.jpg'
    'arte/iconos/hoja-vehiculos.jpg'          = 'f5-iconos-vehiculos.jpg'
    'arte/iconos/hoja-armas.jpg'              = 'f5-iconos-armas.jpg'
    'arte/iconos/juego-lingote.jpg'           = 'f5-lingote.jpg'
    # Sesión 21: F1, la prueba de red
    'red/f1-red.mp4@18'                       = 'f1-red.jpg'
    'red/f1-red.mp4'                          = 'f1-red.mp4'
    # Sesión 21: F2, el servidor manda
    'red/f2a-entrada.png'                     = 'f2-entrada.jpg'
    'red/f2a.mp4'                             = 'f2-entrar.mp4'
    'f2b-ganzua.mp4@54'                       = 'f2-denunciado.jpg'
    'f2b-ganzua.mp4'                          = 'f2-sin-policia-ia.mp4'
    'red/f2c-resumen.jpg'                     = 'f2-golpe-en-red-foto.jpg'
    'red/f2c.mp4'                             = 'f2-golpe-en-red.mp4'
    'red/f2d-resumen.jpg'                     = 'f2-grabacion-foto.jpg'
    'red/f2d.mp4'                             = 'f2-grabacion.mp4'
    # Sesiones 22: F3, vecino, ladrón y policía
    'red/f3a.mp4@14'                          = 'f3-choques.jpg'
    'red/f3a.mp4'                             = 'f3-choques.mp4'
    'red/f3b.mp4@30'                          = 'f3-policia.jpg'
    'red/f3b.mp4'                             = 'f3-policia.mp4'
    'red/f3c.mp4@40'                          = 'f3-arresto.jpg'
    'red/f3c.mp4'                             = 'f3-arresto.mp4'
    'red/f3d.mp4@60'                          = 'f3-coima.jpg'
    'red/f3d.mp4'                             = 'f3-coima.mp4'
    'red/f3e.mp4@14'                          = 'f3-grupos.jpg'
    'red/f3e.mp4'                             = 'f3-grupos.mp4'
    'red/f3f.mp4@50'                          = 'f3-final.jpg'
    'red/f3f.mp4'                             = 'f3-final.mp4'
}

foreach ($origen in $lista.Keys) {
    $salida = Join-Path $destino $lista[$origen]
    if ((Test-Path $salida) -and -not $Todo) { continue }
    $archivo, $segundo = $origen -split '@'
    $entrada = Join-Path $builds $archivo
    if (-not (Test-Path $entrada)) { Write-Warning "Falta $entrada"; continue }
    if ($salida.EndsWith('.mp4')) {
        & $ffmpeg -loglevel error -y -i $entrada -vf 'scale=960:-2' -c:v libx264 -preset slow -crf 30 -pix_fmt yuv420p -an -movflags +faststart $salida
        # Portada del video (un cuadro a los 6 s)
        & $ffmpeg -loglevel error -y -ss 6 -i $entrada -frames:v 1 -vf 'scale=960:-2' -q:v 4 ($salida -replace '\.mp4$', '.jpg')
    }
    elseif ($segundo) {
        & $ffmpeg -loglevel error -y -ss $segundo -i $entrada -frames:v 1 -vf "scale='min(1280,iw)':-2" -q:v 4 $salida
    }
    else {
        & $ffmpeg -loglevel error -y -i $entrada -vf "scale='min(1280,iw)':-2" -q:v 4 $salida
    }
    if ($LASTEXITCODE -ne 0) { throw "ffmpeg falló con $origen" }
    Write-Host "  $($lista[$origen])"
}
$mb = [math]::Round(((Get-ChildItem $destino | Measure-Object Length -Sum).Sum) / 1MB, 1)
Write-Host "Medios de la web listos en $destino ($mb MB)." -ForegroundColor Green

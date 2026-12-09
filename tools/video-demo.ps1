# Graba la demo de la prueba de movimiento y arma un video .mp4 (necesita ffmpeg).
# El juego se abre solo, recorre la pista y se cierra; cada frame se guarda y después se arma el video.
# Con -Robo graba en cambio la demo del robo al kiosco (builds\demo-robo.mp4) y con -Roles la de
# vecino y ladrón en el barrio (builds\demo-roles.mp4) y con -Golpe el golpe chico al kiosco (builds\demo-golpe.mp4; con -Arresto, un golpe que termina en arresto;
# con -Reducidor, un golpe con la mochila en grilla y la venta al reducidor: builds\demo-reducidor.mp4;
# con -Fama, el mismo golpe arrancando en fama 4 (solo) y subiendo a 5, con un objeto extra y +50 % en la venta: builds\demo-fama.mp4;
# con -Policia, la policía IA atiende el aviso, lo persigue y lo pierde: builds\demo-policia.mp4;
# con -Rendicion, se rinde, lo esposan, ve el parte en blanco y negro y reaparece: builds\demo-rendicion.mp4).
# Con -Banco, el Banco Ribereño (H3.1, GDD 3.0): abre la cuenta como vecino (E, confirma con E, paga $ 5.000) y la cuenta queda en $ 0: builds\demo-banco.mp4.
# Con -Novedades, las novedades del GDD 3.0 (menú de Esc y opciones, contenedor de basura, mapa grande con GPS, cerco en el Paso
# y códex): builds\demo-novedades.mp4, y las fotos fijas en builds\novedades\.
# Con -Camara, la cámara (MB.2): calle (arriba, abajo, vuelta, salto), baranda del Puente, pasillo y salón del kiosco:
# builds\demo-camara.mp4, y las fotos fijas en builds\camara\.
# Con -Pruebas, las herramientas de prueba (MB.1): doble clic en el mapa para teletransportarse y vuelo con V: builds\demo-pruebas.mp4.
# Con -Parador, El Parador (H3.2): arranca ahí, le lava plata a Cacho, guarda en el escondite, viaja a la Ciudad y vuelve: builds\demo-parador.mp4.
# Con -Mercado, el Parador parte B: compra en la computadora (mochila mediana y ganzúas) y juega tres tiros de ruleta: builds\demo-mercado.mp4.
# Con -Cacho (sesión 19), el menú de Cacho (Mercado negro, Envíos, Escondite, Hablar), el mercado desde Cacho con ganzúas a la
# mochila y una tirada de la ruleta con cuenta regresiva: builds\demo-cacho.mp4.
# Con -Golpe -Ganzua, golpe con 3 ganzúas y la mochila mediana: puerta y caja con ganzúa, vitrina rota, se rinde y conserva el
# equipo: builds\demo-ganzua.mp4. Con -Golpe -Arresto -ConEquipo, el arresto sin rendirse llevando la mochila mediana: la pierde
# (builds\demo-arresto-equipo.mp4).
# Con -Mascaras <carpeta> guarda cada 4 s qué parte de la pantalla tapa el HUD (blanco); al final anota el área en reposo y en acción.
# Con -Fichas (sesión 19, tarea 3), la plata en pilas y la ruleta con fichas: Cambiar, Jugar, gana en fichas y las vuelve a
# cambiar por efectivo: builds\demo-fichas.mp4. Con -Golpe -Plata, el reducidor con la mochila llena: la plata que no entra queda
# en la mesa hasta hacer lugar: builds\demo-plata-mesa.mp4. Con -Banco -Lleno, el cajero completa la pila y después "no entra":
# builds\demo-cajero-lleno.mp4.
# Con -Mision, el Parador parte C: la misión guiada "Vida nueva" entera, de Cacho a Cacho (con dos cortes a la vista): builds\demo-mision.mp4.
# Las demás demos se graban con -sin-mision (sin el panel de la misión guiada).
# Uso: powershell -ExecutionPolicy Bypass -File tools\video-demo.ps1 [-Robo | -Pruebas | -Roles | -Banco [-Lleno] | -Parador | -Mercado | -Cacho | -Fichas | -Mision | -Novedades | -Camara | -Golpe [-Arresto [-ConEquipo] | -Ganzua | -Plata | -Reducidor | -Fama | -Policia | -Rendicion]] [-Semilla N] [-Salida builds\demo-movimiento.mp4]
param([string]$Salida, [switch]$Robo, [switch]$Pruebas, [switch]$Roles, [switch]$Banco, [switch]$Parador, [switch]$Mercado, [switch]$Cacho, [switch]$Fichas, [switch]$Plata, [switch]$Lleno, [switch]$Ganzua, [switch]$ConEquipo, [switch]$Mision, [switch]$Novedades, [switch]$Camara, [switch]$Golpe, [switch]$Arresto, [switch]$Reducidor, [switch]$Fama, [switch]$Policia, [switch]$Rendicion, [int]$Semilla = 1, [string]$Mascaras)
. (Join-Path $PSScriptRoot 'unity-common.ps1')

if (-not (Test-Path $GameExe)) { throw "No hay build. Correr primero tools\build-windows.ps1" }
if (-not $Salida) { $Salida = Join-Path $BuildsPath $(if ($Robo) { 'demo-robo.mp4' } elseif ($Pruebas) { 'demo-pruebas.mp4' } elseif ($Camara) { 'demo-camara.mp4' } elseif ($Novedades) { 'demo-novedades.mp4' } elseif ($Banco -and $Lleno) { 'demo-cajero-lleno.mp4' } elseif ($Banco) { 'demo-banco.mp4' } elseif ($Parador) { 'demo-parador.mp4' } elseif ($Mercado) { 'demo-mercado.mp4' } elseif ($Cacho) { 'demo-cacho.mp4' } elseif ($Fichas) { 'demo-fichas.mp4' } elseif ($Mision) { 'demo-mision.mp4' } elseif ($Roles) { 'demo-roles.mp4' } elseif ($Golpe -and $Ganzua) { 'demo-ganzua.mp4' } elseif ($Golpe -and $Plata) { 'demo-plata-mesa.mp4' } elseif ($Golpe -and $Arresto -and $ConEquipo) { 'demo-arresto-equipo.mp4' } elseif ($Golpe -and $Arresto) { 'demo-arresto.mp4' } elseif ($Golpe -and $Fama) { 'demo-fama.mp4' } elseif ($Golpe -and $Policia) { 'demo-policia.mp4' } elseif ($Golpe -and $Rendicion) { 'demo-rendicion.mp4' } elseif ($Golpe -and $Reducidor) { 'demo-reducidor.mp4' } elseif ($Golpe) { 'demo-golpe.mp4' } else { 'demo-movimiento.mp4' }) }
$Salida = [System.IO.Path]::GetFullPath($Salida)
$ffmpeg = (Get-Command ffmpeg -ErrorAction SilentlyContinue).Source
if (-not $ffmpeg) { throw 'No encontré ffmpeg (se instala con: winget install Gyan.FFmpeg).' }

$frames = Join-Path $BuildsPath 'demo-cuadros'
if (Test-Path $frames) { Remove-Item -Recurse -Force $frames }
New-Item -ItemType Directory -Force $frames | Out-Null
$log = Join-Path $BuildsPath 'ultima-demo.log'

Write-Host 'Grabando la demo (el juego se abre y se cierra solo)...' -ForegroundColor Cyan
$flag = if ($Robo) { '-demo-robo' } elseif ($Pruebas) { '-demo-pruebas' } elseif ($Camara) { '-demo-camara' } elseif ($Novedades) { '-demo-novedades' } elseif ($Banco) { '-demo-banco' } elseif ($Parador) { '-demo-parador' } elseif ($Mercado) { '-demo-mercado' } elseif ($Cacho) { '-demo-cacho' } elseif ($Fichas) { '-demo-fichas' } elseif ($Mision) { '-demo-mision' } elseif ($Roles) { '-demo-roles' } elseif ($Golpe) { '-demo-golpe' } else { '-demo' }
$arguments = @($flag, "`"$frames`"", $(if ($Plata) { '-plata -sin-policia' } elseif ($Lleno) { '-cajero-lleno -sin-policia' } elseif ($Ganzua) { "-ganzua -semilla-policia $Semilla" } elseif ($Arresto -and $ConEquipo) { "-arresto -con-equipo -semilla-policia $Semilla" } elseif ($Arresto) { "-arresto -semilla-policia $Semilla" } elseif ($Fama) { '-reducidor -fama-puntos 1019 -semilla 1 -sin-policia' } elseif ($Policia) { "-policia -semilla-policia $Semilla" } elseif ($Rendicion) { "-rendicion -semilla-policia $Semilla" } elseif ($Reducidor) { '-reducidor -sin-policia' } elseif ($Novedades) { "-semilla-policia $Semilla -semilla $Semilla" } elseif ($Pruebas) { '-modo-prueba -sin-policia' } elseif ($Mision) { '-mision -sin-policia' } elseif ($Golpe -or $Banco -or $Camara -or $Parador -or $Mercado -or $Cacho -or $Fichas) { '-sin-policia' } else { '-nada' }), $(if ($Mision) { '' } else { '-sin-mision' }), '-registro-policia', $(if ($Mascaras) { "-mascaras-area `"$([System.IO.Path]::GetFullPath($Mascaras))`"" } else { '' }), '-logFile', "`"$log`"", '-screen-width', '1280', '-screen-height', '720', '-screen-fullscreen', '0')
$arguments = @($arguments | Where-Object { $_ -ne '' })
Write-Host "  $flag $($arguments[2])" -ForegroundColor DarkGray
$process = Start-Process -FilePath $GameExe -ArgumentList $arguments -PassThru
if (-not $process.WaitForExit(300000)) { $process.Kill(); throw "La demo no terminó en 5 minutos. Log: $log" }

$count = (Get-ChildItem $frames -Filter '*.jpg').Count
if ($count -eq 0) { throw "La demo no guardó cuadros. Log: $log" }
Write-Host "$count cuadros. Armando el video..." -ForegroundColor Cyan

& $ffmpeg -loglevel error -y -framerate 30 -i (Join-Path $frames 'cuadro_%05d.jpg') -vf 'scale=trunc(iw/2)*2:trunc(ih/2)*2' -c:v libx264 -pix_fmt yuv420p -crf 20 $Salida
if ($LASTEXITCODE -ne 0) { throw 'ffmpeg falló.' }
$fotos = Get-ChildItem $frames -Filter 'foto-*.png'
if ($fotos) {
    $destinoFotos = Join-Path $BuildsPath $(if ($Camara) { 'camara' } else { 'novedades' })
    New-Item -ItemType Directory -Force $destinoFotos | Out-Null
    $fotos | Copy-Item -Destination $destinoFotos -Force
    Write-Host "Fotos fijas: $destinoFotos ($($fotos.Count))" -ForegroundColor Green
}
Remove-Item -Recurse -Force $frames
# Cuánto tapa la pantalla de juego (docs/direccion-de-arte.md §9.2)
Select-String -Path $log -Pattern '\[HUD\] Área' | ForEach-Object { Write-Host $_.Line.Trim() -ForegroundColor Yellow }
$mb = [math]::Round((Get-Item $Salida).Length / 1MB, 1)
Write-Host "Video listo: $Salida ($mb MB, $([math]::Round($count / 30, 1)) s)" -ForegroundColor Green

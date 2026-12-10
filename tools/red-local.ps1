# Prueba de red (F1, F2) en esta PC: abre el servidor (sin ventana) y varias ventanas del juego conectadas, ordenadas en grilla.
# Uso: powershell -ExecutionPolicy Bypass -File tools\red-local.ps1 [-Clientes 2] [-Titere recorrido[,vaiven,...]]
#        [-Latencia 150] [-Perdida 2] [-Segundos 60] [-Grabar builds\red\red.mp4] [-Medir] [-Numeros] [-Puente]
#   -Clientes  ventanas que maneja una persona (teclado y mouse; se juega en la ventana que tiene el foco). Cada una
#              abre la pantalla de entrada: se pone un nombre y se entra (aparece en el Parador).
#   -Titere    una ventana más por cada guion (de fábrica: ladron, vecino, recorrido, vaiven, saltos, choque-a, choque-b,
#              quieto, poli-a, poli-b, poli-c, agente, lalo, beto, caro, sosa, tano, vera, nico, ruth, lupe; o un archivo de
#              texto). Entran solos con el nombre "Títere <guion>". Con "golpe" el títere da el golpe chico al kiosco
#              (F2 parte C) y con "mirar" un vecino lo mira desde la calle; los dos viajan al kiosco al entrar.
#              También puede ser una grabación de controles (F2 parte D): el títere repite lo que hizo esa ventana.
#   -GrabarControles  cada ventana guarda sus controles en builds\red\controles-ventanaN.txt (para repetirlos con -Titere).
#   -Semilla   fija el azar del servidor (el botín del kiosco): con la misma semilla, una grabación se repite igual.
#   -Numeros   muestra en cada ventana el recuadro con los números de la red (también con F8).
#   -Puente    arranca en el Puente en vez del Parador (como en F1).
#   -SinChoques  los jugadores se atraviesan como antes de F3 (para comparar).
#   -BotinPrueba  efectivo con que entra cada uno (F3 parte C: para ver el secuestro de la mochila al caer preso).
#   -MochilaPrueba  mochila comprada con que entra cada uno, "6x4" (F3 parte C: rendido la conserva, reducido la pierde).
#   -CuentaPrueba  saldo en la cuenta del banco de cada uno (F3 parte D: para ofrecer coima).
#   -BarreraPrueba  segundos que la barrera del Paso queda baja (F3 parte D; el real es 60).
#   -VisitaPrueba   segundos de visita a la Ciudad hasta el rastrillaje (F3 parte E; el real es 40 min).
#   -GrupoGolpe     el títere del golpe espera en la vereda hasta estar en un grupo de N (F3 parte E).
#   -FugaEscapa     el títere "fuga" no se rinde cuando le gritan "¡rendite!": sale corriendo (F3 parte F).
#   -CupoPolicia  achica el cupo de la comisaría (el real es 4) para probar "no hay cupo" con pocas ventanas.
#   -Latencia  ida y vuelta simulada en ms en cada cliente; -Perdida  porcentaje de paquetes perdidos.
#   -Segundos  cierra todo solo después de ese tiempo (si no, se cierra al cerrar todas las ventanas).
#   -Grabar    graba la pantalla con las ventanas (necesita ffmpeg y -Segundos).
#   -Medir     al terminar, lee los logs: demora de un salto de una ventana a otra, ancho de banda y correcciones.
# Escucha solo dentro de esta PC: Windows no pide permiso del firewall.
param(
    [int]$Clientes = 2,
    [string[]]$Titere = @(),
    [int]$Latencia = 0,
    [double]$Perdida = 0,
    [int]$Segundos = 0,
    [string]$Grabar,
    [switch]$Medir,
    [switch]$Numeros,
    [switch]$Puente,
    [switch]$SinChoques,
    [switch]$GrabarControles,
    [int]$Semilla = 0,
    [int]$CupoPolicia = 0,
    [int]$BotinPrueba = 0,
    [string]$MochilaPrueba,
    [int]$CuentaPrueba = -1,
    [int]$BarreraPrueba = 0,
    [int]$VisitaPrueba = 0,
    [int]$GrupoGolpe = 0,
    [switch]$FugaEscapa,
    [int]$Puerto = 7777
)
. (Join-Path $PSScriptRoot 'unity-common.ps1')
if (-not (Test-Path $GameExe)) { throw "No hay build. Correr primero tools\build-windows.ps1" }

Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class RedVentanas {
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int w, int h, uint flags);
    [DllImport("user32.dll")] public static extern bool SetWindowText(IntPtr hWnd, string text);
}
'@
[RedVentanas]::SetProcessDPIAware() | Out-Null
Add-Type -AssemblyName System.Windows.Forms
$area = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea # sin la barra de tareas
$screenW = $area.Width
$screenH = $area.Height

$Titere = @($Titere | ForEach-Object { $_ -split ',' } | Where-Object { $_ } |
    ForEach-Object { if (Test-Path $_ -PathType Leaf) { (Resolve-Path $_).Path } else { $_ } })
$total = $Clientes + $Titere.Count
if ($total -lt 1) { throw 'Hace falta al menos una ventana (-Clientes o -Titere).' }
$cols = if ($total -le 1) { 1 } else { 2 }
$rows = [math]::Ceiling($total / $cols)
$w = [math]::Floor($screenW / $cols)
$h = [math]::Min([math]::Floor($screenH / $rows), [math]::Floor($w * 9 / 16))

$folder = Join-Path $BuildsPath 'red'
New-Item -ItemType Directory -Force $folder | Out-Null
Get-ChildItem $folder -Filter '*.log' | Remove-Item
$common = @('-sin-mision')
if ($Puente) { $common += '-inicio-puente' }
if ($SinChoques) { $common += '-sin-choques' }

$serverLog = Join-Path $folder 'servidor.log'
$serverArgs = @('-batchmode', '-nographics', '-servidor', '-puerto', $Puerto, '-logFile', "`"$serverLog`"") + $common
# Los títeres del golpe arrancan en el kiosco: el servidor los deja viajar a cualquier lado (solo para la prueba).
# Las grabaciones arrancan donde arrancó la ventana que grabó: también viajan.
if ($Titere | Where-Object { $_ -in @('golpe', 'mirar', 'alarma') -or (Test-Path $_ -PathType Leaf) }) { $serverArgs += '-viajes-libres' }
if ($Semilla -ne 0) { $serverArgs += @('-semilla', $Semilla) }
if ($CupoPolicia -gt 0) { $serverArgs += @('-cupo-policia', $CupoPolicia) }
# F3 parte B: los títeres policía saltan a la comisaría.
if ($Titere | Where-Object { $_ -like 'poli*' }) { $serverArgs += '-viajes-libres' }
# F3 parte C: los títeres del arresto saltan a la calle de la comisaría.
if ($Titere | Where-Object { $_ -in @('agente', 'lalo', 'beto', 'caro') }) { $serverArgs += '-viajes-libres' }
if ($BotinPrueba -gt 0) { $serverArgs += @('-botin-prueba', $BotinPrueba) }
if ($MochilaPrueba) { $serverArgs += @('-mochila-prueba', $MochilaPrueba) }
# F3 parte D: coima, refuerzo y barrera.
if ($Titere | Where-Object { $_ -in @('sosa', 'tano', 'vera') }) { $serverArgs += '-viajes-libres' }
if ($CuentaPrueba -ge 0) { $serverArgs += @('-cuenta-prueba', $CuentaPrueba) }
if ($BarreraPrueba -gt 0) { $serverArgs += @('-barrera-prueba', $BarreraPrueba) }
# F3 parte E: grupos, fama y rastrillaje.
if ($Titere | Where-Object { $_ -in @('nico', 'ruth', 'lupe') }) { $serverArgs += '-viajes-libres' }
if ($VisitaPrueba -gt 0) { $serverArgs += @('-visita-prueba', $VisitaPrueba) }
if ($GrupoGolpe -gt 0) { $common += @('-grupo-golpe', $GrupoGolpe) }
# F3 parte F: el golpe con la alarma, la persecución y el arresto (títeres "fuga" y "rios" o "ramos").
if ($Titere | Where-Object { $_ -in @('fuga', 'rios', 'ramos') }) { $serverArgs += '-viajes-libres' }
if ($FugaEscapa) { $common += '-fuga-escapa' }
$server = Start-Process -FilePath $GameExe -PassThru -WindowStyle Hidden -ArgumentList $serverArgs
$deadline = (Get-Date).AddSeconds(60)
while (-not ((Test-Path $serverLog) -and (Select-String -Path $serverLog -Pattern 'Servidor escuchando' -Quiet))) {
    if ($server.HasExited -or (Get-Date) -gt $deadline) { throw "El servidor no arrancó. Log: $serverLog" }
    Start-Sleep -Milliseconds 300
}
Write-Host "Servidor listo (puerto $Puerto)." -ForegroundColor Green

$clients = @()
for ($i = 0; $i -lt $total; $i++) {
    $log = Join-Path $folder ("cliente{0}.log" -f ($i + 1))
    $arguments = @('-conectar', "127.0.0.1:$Puerto", '-screen-fullscreen', '0', '-popupwindow',
        '-screen-width', $w, '-screen-height', $h, '-logFile', "`"$log`"") + $common
    $name = "Ventana $($i + 1)"
    if ($i -ge $Clientes) {
        $guion = $Titere[$i - $Clientes]
        $shown = if (Test-Path $guion -PathType Leaf) { [IO.Path]::GetFileNameWithoutExtension($guion) } else { $guion }
        $arguments += @('-titere', "`"$guion`"", '-nombre', "`"Títere $shown`"")
        $name += " (títere: $shown)"
    } else {
        $arguments += '-entrar'
    }
    if ($Numeros) { $arguments += '-red-numeros' }
    if ($GrabarControles) { $arguments += @('-grabar-controles', "`"$(Join-Path $folder ("controles-ventana{0}.txt" -f ($i + 1)))`"") }
    if ($Latencia -gt 0 -or $Perdida -gt 0) {
        $arguments += @('-latencia', $Latencia, '-perdida', $Perdida.ToString([Globalization.CultureInfo]::InvariantCulture))
    }
    $process = Start-Process -FilePath $GameExe -PassThru -ArgumentList $arguments
    $clients += [pscustomobject]@{ Process = $process; Name = $name; X = ($i % $cols) * $w; Y = [math]::Floor($i / $cols) * $h }
    Start-Sleep -Milliseconds 700 # que se conecten en orden (jugador 1, 2, 3…)
}

# Ordenar las ventanas en grilla (siempre arriba mientras dura la prueba).
$topmost = [IntPtr](-1)
foreach ($c in $clients) {
    $deadline = (Get-Date).AddSeconds(30)
    while ($c.Process.MainWindowHandle -eq 0 -and -not $c.Process.HasExited -and (Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds 200
        $c.Process.Refresh()
    }
    if ($c.Process.MainWindowHandle -ne 0) {
        [RedVentanas]::SetWindowPos($c.Process.MainWindowHandle, $topmost, $c.X, $c.Y, $w, $h, 0x0040) | Out-Null
        [RedVentanas]::SetWindowText($c.Process.MainWindowHandle, "Litoral - $($c.Name)") | Out-Null
    }
}
Write-Host "$total ventanas abiertas ($Clientes manejadas a mano, $($Titere.Count) títeres)." -ForegroundColor Green

$recorder = $null
if ($Grabar) {
    if ($Segundos -le 0) { throw '-Grabar necesita -Segundos.' }
    $ffmpeg = (Get-Command ffmpeg -ErrorAction SilentlyContinue).Source
    if (-not $ffmpeg) { throw 'No encontré ffmpeg (se instala con: winget install Gyan.FFmpeg).' }
    $Grabar = [System.IO.Path]::GetFullPath($Grabar)
    Start-Sleep -Seconds 4 # que carguen las escenas
    Set-Content -Path (Join-Path $folder 'ffmpeg-stdin.txt') -Value '' -Encoding ascii
    $areaW = [math]::Floor($cols * $w / 2) * 2
    $areaH = [math]::Floor($rows * $h / 2) * 2
    # Los lugares de la grilla que quedan sin ventana se tapan de negro (no se graba el escritorio).
    $filters = @()
    for ($i = $total; $i -lt $rows * $cols; $i++) {
        $filters += "drawbox=x=$(($i % $cols) * $w):y=$([math]::Floor($i / $cols) * $h):w=${w}:h=${h}:color=black:t=fill"
    }
    $vf = if ($filters.Count) { @('-vf', ($filters -join ',')) } else { @() }
    $recorder = Start-Process -FilePath $ffmpeg -PassThru -WindowStyle Hidden -RedirectStandardInput (Join-Path $folder 'ffmpeg-stdin.txt') `
        -RedirectStandardError (Join-Path $folder 'ffmpeg.log') -ArgumentList (@('-y', '-f', 'gdigrab', '-framerate', '30',
        '-offset_x', '0', '-offset_y', '0', '-video_size', "${areaW}x${areaH}", '-draw_mouse', '0', '-i', 'desktop',
        '-t', $Segundos) + $vf + @('-c:v', 'libx264', '-preset', 'veryfast', '-pix_fmt', 'yuv420p', '-crf', '22', "`"$Grabar`""))
}

if ($Segundos -gt 0) {
    if ($recorder) { $recorder.WaitForExit(($Segundos + 30) * 1000) | Out-Null } else { Start-Sleep -Seconds $Segundos }
    foreach ($c in $clients) { if (-not $c.Process.HasExited) { $c.Process.CloseMainWindow() | Out-Null } }
    Start-Sleep -Seconds 2
    foreach ($c in $clients) { if (-not $c.Process.HasExited) { $c.Process.Kill() } }
} else {
    Write-Host 'Cerrá las ventanas del juego para terminar (el servidor se cierra solo).'
    foreach ($c in $clients) { $c.Process.WaitForExit() }
}
Start-Sleep -Seconds 1
if (-not $server.HasExited) { $server.Kill() }
if ($Grabar) { Write-Host "Video: $Grabar" -ForegroundColor Green }

if ($Medir) {
    $culture = [Globalization.CultureInfo]::InvariantCulture
    $sent = @{}
    $delays = @()
    $logs = Get-ChildItem $folder -Filter 'cliente*.log'
    foreach ($log in $logs) {
        foreach ($m in (Select-String -Path $log.FullName -Pattern 'salto-propio jugador=(\d+) n=(\d+) t=([\d.]+)')) {
            $g = $m.Matches[0].Groups
            $sent["$($g[1].Value)/$($g[2].Value)"] = [double]::Parse($g[3].Value, $culture)
        }
    }
    foreach ($log in $logs) {
        foreach ($m in (Select-String -Path $log.FullName -Pattern 'salto-visto jugador=(\d+) n=(\d+) t=([\d.]+)')) {
            $g = $m.Matches[0].Groups
            $key = "$($g[1].Value)/$($g[2].Value)"
            if ($sent.ContainsKey($key)) {
                $d = ([double]::Parse($g[3].Value, $culture) - $sent[$key]) * 1000
                if ($d -gt 0 -and $d -lt 2000) { $delays += $d }
            }
        }
    }
    $result = [ordered]@{ latencia_simulada_ms = $Latencia; perdida_simulada = $Perdida; ventanas = $total }
    if ($delays.Count -gt 0) {
        $sorted = $delays | Sort-Object
        $result.saltos_medidos = $delays.Count
        $result.demora_salto_ms_promedio = [math]::Round(($delays | Measure-Object -Average).Average)
        $result.demora_salto_ms_min = [math]::Round($sorted[0])
        $result.demora_salto_ms_max = [math]::Round($sorted[-1])
    }
    $last = Select-String -Path $serverLog -Pattern '\[Red\] servidor: [1-9]' | Select-Object -Last 1
    if ($last) { $result.servidor = ($last.Line -replace '^.*\[Red\] ', '') }
    $result.clientes = @()
    foreach ($log in $logs) {
        $line = Select-String -Path $log.FullName -Pattern '\[Red\] cliente \d+:' | Select-Object -Last 1
        if ($line) { $result.clientes += ($line.Line -replace '^.*\[Red\] ', '') }
    }
    $json = $result | ConvertTo-Json -Depth 4
    $out = Join-Path $folder ("medicion-{0}ms.json" -f $Latencia)
    [System.IO.File]::WriteAllText($out, $json, [System.Text.UTF8Encoding]::new($false))
    Write-Host $json
    Write-Host "Medición: $out" -ForegroundColor Green
}

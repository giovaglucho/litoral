# Servidor local mínimo para probar la build Web y abrirla en el navegador.
# Uso: powershell -ExecutionPolicy Bypass -File tools\serve-web.ps1 [-Port 8080] [-Lan]
#   -Lan  también la sirve a otras computadoras de la red de casa
#         (requiere haber corrido una vez tools\habilitar-red.ps1).
param(
    [string]$Root = (Join-Path (Split-Path -Parent $PSScriptRoot) 'game\Build\Web'),
    [int]$Port = 8080,
    [switch]$Lan
)
$ErrorActionPreference = 'Stop'
if (-not (Test-Path (Join-Path $Root 'index.html'))) { throw "No hay build en $Root. Correr tools\build-web.ps1 primero." }
$Root = (Resolve-Path $Root).Path

$mime = @{
    '.html' = 'text/html; charset=utf-8'; '.js' = 'application/javascript'; '.css' = 'text/css'
    '.wasm' = 'application/wasm'; '.data' = 'application/octet-stream'; '.json' = 'application/json'
    '.png' = 'image/png'; '.ico' = 'image/x-icon'; '.svg' = 'image/svg+xml'
}

$listener = New-Object System.Net.HttpListener
$prefix = "http://localhost:$Port/"
$listener.Prefixes.Add($(if ($Lan) { "http://+:$Port/" } else { $prefix }))
try { $listener.Start() }
catch {
    if ($Lan) { throw "No se pudo abrir el puerto $Port a la red. Correr primero tools\habilitar-red.ps1." }
    throw
}
Write-Host "Sirviendo $Root en $prefix  (Ctrl+C para cortar)" -ForegroundColor Green
if ($Lan) {
    $ips = Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.PrefixOrigin -in 'Dhcp', 'Manual' -and $_.InterfaceAlias -notlike 'vEthernet*' -and $_.IPAddress -notlike '169.254.*' }
    foreach ($ip in $ips) { Write-Host "Desde otra computadora de la red: http://$($ip.IPAddress):$Port/" -ForegroundColor Green }
}
Start-Process $prefix

try {
    while ($listener.IsListening) {
        $async = $listener.BeginGetContext($null, $null)
        while (-not $async.AsyncWaitHandle.WaitOne(500)) { }
        $context = $listener.EndGetContext($async)
        $relative = [Uri]::UnescapeDataString($context.Request.Url.AbsolutePath.TrimStart('/'))
        if ($relative -eq '') { $relative = 'index.html' }
        $file = [IO.Path]::GetFullPath((Join-Path $Root $relative))
        $response = $context.Response
        if ($file.StartsWith($Root) -and (Test-Path $file -PathType Leaf)) {
            $name = $file
            if ($name.EndsWith('.gz')) { $response.AddHeader('Content-Encoding', 'gzip'); $name = $name.Substring(0, $name.Length - 3) }
            elseif ($name.EndsWith('.br')) { $response.AddHeader('Content-Encoding', 'br'); $name = $name.Substring(0, $name.Length - 3) }
            $type = $mime[[IO.Path]::GetExtension($name).ToLower()]
            if (-not $type) { $type = 'application/octet-stream' }
            $response.ContentType = $type
            $bytes = [IO.File]::ReadAllBytes($file)
            $response.ContentLength64 = $bytes.Length
            $response.OutputStream.Write($bytes, 0, $bytes.Length)
        } else {
            $response.StatusCode = 404
        }
        $response.Close()
    }
} finally {
    $listener.Stop()
}

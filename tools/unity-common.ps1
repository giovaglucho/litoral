# Funciones compartidas por los scripts de tools/. No se ejecuta solo.
$ErrorActionPreference = 'Stop'

$script:UnityVersion = '6000.6.12f1'
$script:RepoRoot     = Split-Path -Parent $PSScriptRoot
$script:ProjectPath  = Join-Path $RepoRoot 'game'
$script:LogsPath     = Join-Path $ProjectPath 'Logs'
$script:BuildsPath   = Join-Path $RepoRoot 'builds'
$script:WindowsBuildPath = Join-Path $BuildsPath 'windows'
$script:GameExe      = Join-Path $WindowsBuildPath 'Litoral.exe'

function Find-UnityEditor {
    # 1) Variable de entorno explícita
    if ($env:LITORAL_UNITY -and (Test-Path $env:LITORAL_UNITY)) { return $env:LITORAL_UNITY }

    $relative = "Unity\Hub\Editor\$UnityVersion\Editor\Unity.exe"
    $candidates = @(
        (Join-Path $env:ProgramFiles $relative),
        (Join-Path $env:ProgramFiles "Unity $UnityVersion\Editor\Unity.exe")
    )

    # 2) Carpeta de instalación elegida en Unity Hub
    $hubConfig = Join-Path $env:APPDATA 'UnityHub\secondaryInstallPath.json'
    if (Test-Path $hubConfig) {
        $custom = (Get-Content $hubConfig -Raw | ConvertFrom-Json)
        if ($custom) { $candidates += (Join-Path $custom "$UnityVersion\Editor\Unity.exe") }
    }

    # 3) Ubicaciones típicas en otros discos
    foreach ($drive in (Get-PSDrive -PSProvider FileSystem).Root) {
        $candidates += (Join-Path $drive "Program Files\$relative")
        $candidates += (Join-Path $drive $relative)
    }

    foreach ($path in $candidates) {
        if ($path -and (Test-Path $path)) { return $path }
    }
    throw "No encontré Unity $UnityVersion. Definí LITORAL_UNITY con la ruta a Unity.exe."
}

function Invoke-Unity {
    param(
        [Parameter(Mandatory)] [string]   $LogName,
        [Parameter(Mandatory)] [string[]] $Arguments
    )
    $unity = Find-UnityEditor
    New-Item -ItemType Directory -Force -Path $LogsPath | Out-Null
    $log = Join-Path $LogsPath "$LogName.log"
    $allArgs = @('-batchmode', '-projectPath', "`"$ProjectPath`"", '-logFile', "`"$log`"") + $Arguments

    Write-Host "  Unity $($Arguments -join ' ')" -ForegroundColor DarkGray
    $process = Start-Process -FilePath $unity -ArgumentList $allArgs -Wait -PassThru -NoNewWindow
    if ($process.ExitCode -ne 0) {
        Write-Host "--- Últimas líneas de $log ---" -ForegroundColor Yellow
        if (Test-Path $log) { Get-Content $log -Tail 40 | Write-Host }
        throw "Unity terminó con código $($process.ExitCode) ($LogName). Log: $log"
    }
    return $log
}

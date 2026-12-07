# Publica la build Web en GitHub Pages (rama gh-pages, un solo commit que se reemplaza cada vez).
# Uso: powershell -ExecutionPolicy Bypass -File tools\publish-pages.ps1 [-Repo dueño/repo] [-SkipBuild]
#   -Repo       repositorio donde se publica (por defecto, este mismo).
#   -SkipBuild  publica la última build sin recompilar.
param(
    [string]$Repo = 'giovaglucho/litoral',
    [switch]$SkipBuild
)
. (Join-Path $PSScriptRoot 'unity-common.ps1')

$output = Join-Path $ProjectPath 'Build\WebPublicar'
if (-not $SkipBuild) {
    Write-Host "Compilando build Web comprimida en $output ..." -ForegroundColor Cyan
    Invoke-Unity -LogName 'build-web-publicar' -Arguments @(
        '-quit', '-buildTarget', 'WebGL',
        '-executeMethod', 'Litoral.Editor.WebBuild.Build',
        '-buildOutput', "`"$output`"", '-webPublish'
    ) | Out-Null
}
if (-not (Test-Path (Join-Path $output 'index.html'))) { throw "No hay build en $output" }

# Copia limpia en una carpeta temporal, con su propio repositorio git (sin LFS: Pages no sirve archivos LFS).
$staging = Join-Path ([IO.Path]::GetTempPath()) 'litoral-pages'
if (Test-Path $staging) { Remove-Item -Recurse -Force $staging }
Copy-Item -Recurse $output $staging
New-Item -ItemType File (Join-Path $staging '.nojekyll') | Out-Null

Push-Location $staging
try {
    git init -q -b gh-pages
    git add -A
    git -c core.autocrlf=false commit -q -m "Build web $(Get-Date -Format 'yyyy-MM-dd HH:mm')"
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo crear el commit de la build.' }
    git push --force "https://github.com/$Repo.git" gh-pages
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo subir la rama gh-pages.' }
} finally {
    Pop-Location
}
$owner, $name = $Repo.Split('/')
Write-Host "Publicado. Dirección: https://$owner.github.io/$name/ (puede tardar 1-2 minutos)." -ForegroundColor Green

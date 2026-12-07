# Corre los tests EditMode y muestra el resumen.
# Uso: powershell -ExecutionPolicy Bypass -File tools\test.ps1
. (Join-Path $PSScriptRoot 'unity-common.ps1')

$results = Join-Path $LogsPath 'test-results.xml'
if (Test-Path $results) { Remove-Item $results }

Write-Host 'Corriendo tests EditMode...' -ForegroundColor Cyan
try {
    # -runTests cierra Unity solo; no se usa -quit.
    Invoke-Unity -LogName 'tests' -Arguments @('-nographics', '-runTests', '-testPlatform', 'EditMode', '-testResults', "`"$results`"") | Out-Null
} catch {
    if (-not (Test-Path $results)) { throw }
}

if (-not (Test-Path $results)) { throw "No se generó $results" }
[xml]$xml = Get-Content $results
$run = $xml.'test-run'
foreach ($case in $xml.SelectNodes('//test-case')) {
    $color = if ($case.result -eq 'Passed') { 'Green' } else { 'Red' }
    Write-Host ("  [{0}] {1}" -f $case.result, $case.fullname) -ForegroundColor $color
}
Write-Host ("Total: {0}  OK: {1}  Fallidos: {2}" -f $run.total, $run.passed, $run.failed)
if ([int]$run.failed -gt 0 -or [int]$run.total -eq 0) { exit 1 }
Write-Host 'Tests en verde.' -ForegroundColor Green

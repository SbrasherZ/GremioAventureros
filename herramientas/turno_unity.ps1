param([string]$Who, [string]$Platform = 'EditMode', [string]$Filter = '', [string]$Name = 'pruebas')
# Waits for the shared Unity turn (see the night rules), runs one test pass, releases the turn.
$lock = 'E:\GremioAventureros\Juego\Temp\UnityLockfile'
$turn = 'E:\GremioAventureros\Juego\Logs\unity_turno.txt'
function Test-Busy { (Test-Path $lock) -or (Test-Path $turn) -or (Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { $_.CommandLine -notmatch 'serve' }) }
while (Test-Busy) { Start-Sleep 120 }
"$Who $(Get-Date -Format s)" | Out-File $turn -Encoding utf8
try {
    $args2 = @('-batchmode', '-projectPath', 'E:\GremioAventureros\Juego', '-runTests', '-testPlatform', $Platform,
        '-testResults', "E:\GremioAventureros\Juego\Logs\$Name.xml", '-logFile', "E:\GremioAventureros\Juego\Logs\$Name.log")
    if ($Filter) { $args2 += @('-testFilter', $Filter) }
    & 'C:\Program Files\Unity 6000.5.2f1\Editor\Unity.exe' @args2 | Out-Null
    "exit $LASTEXITCODE"
} finally { Remove-Item $turn -ErrorAction SilentlyContinue }
$x = "E:\GremioAventureros\Juego\Logs\$Name.xml"
if (Test-Path $x) { ([xml](Get-Content $x -Raw)).'test-run' | Select-Object result, total, passed, failed | Format-List }
else { Select-String -Path "E:\GremioAventureros\Juego\Logs\$Name.log" -Pattern 'error CS' | Select-Object -First 15 | ForEach-Object Line }

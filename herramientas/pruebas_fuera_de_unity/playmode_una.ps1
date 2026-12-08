param([string]$Fixture, [string]$Label = $Fixture, [int]$MinFreeMB = 300)
$log = "E:\GremioAventureros\Juego\Logs\limpieza_$Label.log"
$xml = "E:\GremioAventureros\Juego\Logs\limpieza_$Label.xml"
Remove-Item $xml -ErrorAction SilentlyContinue
$p = Start-Process -FilePath "C:\Program Files\Unity 6000.5.2f1\Editor\Unity.exe" -ArgumentList @('-batchmode','-projectPath','E:\GremioAventureros\Juego','-runTests','-testPlatform','PlayMode','-testFilter',$Fixture,'-testResults',$xml,'-logFile',$log) -PassThru
$minFree = 99999
while (-not $p.HasExited) {
  Start-Sleep 5
  $free = [int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1KB)
  if ($free -lt $minFree) { $minFree = $free }
  if ($free -lt $MinFreeMB) { taskkill /T /F /PID $p.Id | Out-Null; "MATADO por memoria: libre $free MB"; break }
}
"minimo libre: $minFree MB"
if (Test-Path $xml) { $r = [xml](Get-Content $xml -Raw); $t = $r.'test-run'; "$Label total=$($t.total) passed=$($t.passed) failed=$($t.failed) duration=$($t.duration)"; $r.SelectNodes("//test-case[@result='Failed']") | % { "FAIL " + $_.fullname + " :: " + ($_.failure.message.'#cdata-section' -replace '\s+',' ').Substring(0, [Math]::Min(300, ($_.failure.message.'#cdata-section' -replace '\s+',' ').Length)) } } else { "sin xml" ; Get-Content $log -Tail 15 }

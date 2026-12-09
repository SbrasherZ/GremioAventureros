# Films the arena's blows (ArenaGalleryTests.CaptureEveryBlow) for some fighters in a batch Unity run, keeping the shared
# Unity turn (herramientas/cola.py) renewed while it runs. Usage:
#   powershell -ExecutionPolicy Bypass -File herramientas/galeria_golpes.ps1 -Fighters "caballero,jefe" -Tag a -Who armas-pelea
# Result: Juego/Logs/playmode_golpes_<Tag>.xml/.log, the sheets in Juego/Logs/screenshots/combat/golpes/ and
# Juego/Logs/choques_<Tag>.txt (the clipping report). -Filter runs another PlayMode test the same way.
param([string]$Fighters, [string]$Tag, [string]$Who = "armas-pelea", [string]$Filter = "ArenaGalleryTests.CaptureEveryBlow", [int]$Skip = 0, [switch]$Front)
$ErrorActionPreference = 'Continue'
Set-Location E:\GremioAventureros
python herramientas/cola.py tomar unity $Who 20
while (Get-Process Unity -ErrorAction SilentlyContinue) { Start-Sleep 10; python herramientas/cola.py renovar unity $Who 20 | Out-Null }
if ((Test-Path Juego\Temp\UnityLockfile) -and -not (Get-Process Unity -ErrorAction SilentlyContinue)) { Remove-Item Juego\Temp\UnityLockfile -Force }
$env:GALLERY_FIGHTERS = $Fighters
$env:GALLERY_SKIP = "$Skip"
$env:GALLERY_FRONT = $(if ($Front) { "1" } else { "" })
$p = Start-Process -PassThru -FilePath "C:\Program Files\Unity 6000.5.2f1\Editor\Unity.exe" -ArgumentList @('-batchmode','-projectPath','E:\GremioAventureros\Juego','-runTests','-testPlatform','PlayMode','-testFilter',$Filter,'-testResults',"E:\GremioAventureros\Juego\Logs\playmode_golpes_$Tag.xml",'-logFile',"E:\GremioAventureros\Juego\Logs\playmode_golpes_$Tag.log")
while (-not $p.HasExited) { Start-Sleep 60; python herramientas/cola.py renovar unity $Who 20 | Out-Null }
python herramientas/cola.py soltar unity $Who
Copy-Item Juego\Logs\screenshots\combat\golpes\choques.txt "Juego\Logs\choques_$Tag.txt" -ErrorAction SilentlyContinue
"exit $($p.ExitCode)"

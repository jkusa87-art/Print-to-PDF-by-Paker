# Próba na prawdziwym Windows: cicha instalacja (tak instaluje Menedżer Paker), drukowanie i drukowanie przy wyłączonym programie.
param([string]$Setup)
$ErrorActionPreference = 'Stop'
$printer = 'Print to PDF by Paker'; $jobs = "$env:LOCALAPPDATA\Paker\PrintToPDF\jobs"
function WaitFor($what, $sec, [scriptblock]$test) {
  for ($i = 0; $i -lt $sec * 2; $i++) { if (& $test) { Write-Host "OK  $what (${i} x 0,5 s)"; return }; Start-Sleep -Milliseconds 500 }
  Get-Content "$env:ProgramData\Paker\PrintToPDF\install.log" -ErrorAction SilentlyContinue | Write-Host
  Get-ChildItem "$env:ProgramData\Paker\PrintToPDF\spool" -ErrorAction SilentlyContinue | Out-String | Write-Host
  Get-ScheduledTask -TaskPath '\Paker\' -ErrorAction SilentlyContinue | Get-ScheduledTaskInfo | Out-String | Write-Host
  Get-WinEvent -LogName 'Microsoft-Windows-PrintService/Operational' -MaxEvents 10 -ErrorAction SilentlyContinue | Format-Table Id, Message -Wrap | Out-String | Write-Host
  throw "Nie udalo sie: $what"
}
function Count { @(Get-ChildItem $jobs -Filter *.pdf -ErrorAction SilentlyContinue | Where-Object Length -gt 500).Count }
$p = Start-Process $Setup '/S' -PassThru -Wait
if ($p.ExitCode -ne 0) { throw "Instalator: $($p.ExitCode)" }
WaitFor 'drukarka zainstalowana' 20 { Get-Printer -Name $printer -ErrorAction SilentlyContinue }
WaitFor 'program dziala po cichej instalacji' 30 { Get-Process PakerPDF -ErrorAction SilentlyContinue }
$n = Count; 'Pierwszy wydruk' | Out-Printer -Name $printer
WaitFor 'wydruk odebrany' 60 { (Count) -gt $n }
Stop-Process -Name PakerPDF -Force; Start-Sleep 3
$n = Count; 'Drugi wydruk' | Out-Printer -Name $printer
WaitFor 'wydruk przy wylaczonym programie odebrany' 90 { (Count) -gt $n }
WaitFor 'program obudzony' 5 { Get-Process PakerPDF -ErrorAction SilentlyContinue }
Get-ChildItem $jobs | Format-Table Name, Length | Out-String | Write-Host

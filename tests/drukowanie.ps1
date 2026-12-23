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
# Okno z wydrukiem: każdy przycisk musi mieścić się w oknie
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$A = [System.Windows.Automation.AutomationElement]; $T = [System.Windows.Automation.TreeScope]
$own = New-Object System.Windows.Automation.PropertyCondition($A::ProcessIdProperty, (Get-Process PakerPDF | Select-Object -First 1).Id)
WaitFor 'okno z wydrukiem' 20 { $A::RootElement.FindFirst($T::Children, $own) }
Start-Sleep 2; $w = $A::RootElement.FindFirst($T::Children, $own)
foreach ($size in 0, 640) {
  if ($size) { $w.GetCurrentPattern([System.Windows.Automation.TransformPattern]::Pattern).Resize($size, 500); Start-Sleep 2 }
  $r = $w.Current.BoundingRectangle; Write-Host "Okno: $r"
  $buttons = $w.FindAll($T::Descendants, (New-Object System.Windows.Automation.PropertyCondition($A::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button)))
  $out = 0; foreach ($b in $buttons) { $q = $b.Current.BoundingRectangle; if ($q.IsEmpty) { continue }; Write-Host ("{0,-28} {1}" -f $b.Current.Name, $q); if ($q.Right -gt $r.Right + 1) { $out++ } }
  if ($buttons.Count -lt 6 -or $out) { throw "Przyciski poza oknem: $out z $($buttons.Count)" }
}
Write-Host 'OK  wszystkie przyciski w oknie'

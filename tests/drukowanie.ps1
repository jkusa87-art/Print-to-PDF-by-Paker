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
# Windows bez gotowego sterownika PDF; instalator ma go dołożyć i nie wolno mu użyć PowerShella (blokuje go Norton)
Get-Printer | Where-Object DriverName -eq 'Microsoft Print To PDF' | Remove-Printer
Restart-Service Spooler -Force; Start-Sleep 3
try { Remove-PrinterDriver -Name 'Microsoft Print To PDF' } catch { Write-Host "Sterownik zostaje: $_" }
Write-Host "Sterownik przed instalacja: $([bool](Get-PrinterDriver -Name 'Microsoft Print To PDF' -ErrorAction SilentlyContinue))"
Register-CimIndicationEvent -ClassName Win32_ProcessStartTrace -SourceIdentifier procesy | Out-Null
$p = Start-Process $Setup '/S' -PassThru -Wait
Start-Sleep 3
$names = @(Get-Event -SourceIdentifier procesy | ForEach-Object { $_.SourceEventArgs.NewEvent.ProcessName })
Unregister-Event procesy; Write-Host "Uruchomione przy instalacji: $(($names | Sort-Object -Unique) -join ', ')"
if ($names -notcontains 'PakerPDF.exe') { throw 'Podglad procesow nie dziala' }
if ($names -match '^(powershell|pwsh)') { throw 'Instalator uruchomil PowerShella' }
Write-Host 'OK  instalacja bez PowerShella'
Get-Content "$env:ProgramData\Paker\PrintToPDF\install.log" | Write-Host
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
function CheckWindow($w, $sizes) {
  foreach ($size in $sizes) {
    if ($size) { $w.GetCurrentPattern([System.Windows.Automation.TransformPattern]::Pattern).Resize($size, $size * 0.75); Start-Sleep 2 }
    $r = $w.Current.BoundingRectangle; Write-Host "Okno: $r"
    $buttons = $w.FindAll($T::Descendants, (New-Object System.Windows.Automation.PropertyCondition($A::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button)))
    $out = 0; foreach ($b in $buttons) { $q = $b.Current.BoundingRectangle; if ($q.IsEmpty) { continue }; Write-Host ("{0,-28} {1}" -f $b.Current.Name, $q); if ($q.Right -gt $r.Right + 1) { $out++ } }
    if ($buttons.Count -lt 6 -or $out) { throw "Przyciski poza oknem: $out z $($buttons.Count)" }
  }
}
CheckWindow $w 0, 640
Write-Host 'OK  wszystkie przyciski w oknie (100%)'

# To samo przy skalowaniu Windows 150%, częstym na laptopach
Stop-Process -Name PakerPDF -Force; Start-Sleep 1
Add-Type @"
using System; using System.Runtime.InteropServices;
public static class Dpi {
  [DllImport("user32.dll", SetLastError = true)] public static extern bool SystemParametersInfo(uint a, int b, IntPtr c, uint d);
  [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(long p, uint f);
  [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr m, int t, out uint x, out uint y);
  [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr c);
  public static uint Now() { uint x, y; GetDpiForMonitor(MonitorFromPoint(0, 1), 0, out x, out y); return x; }
}
"@
try { Set-DisplayResolution -Width 1920 -Height 1080 -Force } catch { Write-Host "Rozdzielczosc: $_" }
@'
Add-Type -Name U -Namespace W -MemberDefinition '[DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(System.IntPtr c); [DllImport("user32.dll")] public static extern System.IntPtr MonitorFromPoint(long p, uint f); [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(System.IntPtr m, int t, out uint x, out uint y);'
[W.U]::SetProcessDpiAwarenessContext([IntPtr](-4)) | Out-Null
$x = [uint32]0; $y = [uint32]0; [W.U]::GetDpiForMonitor([W.U]::MonitorFromPoint(0, 1), 0, [ref]$x, [ref]$y) | Out-Null; $x
'@ | Set-Content "$env:TEMP\dpi.ps1"
foreach ($i in 3, 2, 1) { [Dpi]::SystemParametersInfo(0x9F, $i, [IntPtr]::Zero, 1) | Out-Null; Start-Sleep 3
  $v = [int](& powershell -NoProfile -ExecutionPolicy Bypass -File "$env:TEMP\dpi.ps1" | Select-Object -Last 1)
  Write-Host "Skala nr ${i}: $v dpi"; if ($v -ge 144) { break } }
if ($v -lt 120) { throw "Nie udalo sie wlaczyc skalowania ($v dpi)" }
$n = Count; 'Trzeci wydruk' | Out-Printer -Name $printer
WaitFor 'wydruk przy skalowaniu odebrany' 90 { (Count) -gt $n }
$own = New-Object System.Windows.Automation.PropertyCondition($A::ProcessIdProperty, (Get-Process PakerPDF | Select-Object -First 1).Id)
WaitFor 'okno przy skalowaniu' 30 { $A::RootElement.FindFirst($T::Children, $own) }
Start-Sleep 2; CheckWindow ($A::RootElement.FindFirst($T::Children, $own)) @(0)
Write-Host "OK  wszystkie przyciski w oknie (skala $v dpi)"

# Odinstalowanie usuwa drukarkę, port i zadanie
[Dpi]::SystemParametersInfo(0x9F, 0, [IntPtr]::Zero, 1) | Out-Null
Start-Process 'C:\Program Files\Print to PDF by Paker\Odinstaluj.exe' '/S' -Wait
WaitFor 'drukarka usunieta' 60 { -not (Get-Printer -Name $printer -ErrorAction SilentlyContinue) }
WaitFor 'port usuniety' 20 { -not (Get-PrinterPort | Where-Object Name -like '*PrintToPDF-by-Paker*') }
WaitFor 'zadanie usuniete' 10 { -not (Get-ScheduledTask -TaskPath '\Paker\' -TaskName 'Print to PDF' -ErrorAction SilentlyContinue) }

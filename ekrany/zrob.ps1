# Robi ekrany prawdziwego programu w 14 językach do instrukcji „Jak to działa”: obraz okna i położenie elementów.
param([string]$Exe, [string]$Out)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing, System.Windows.Forms, UIAutomationClient, UIAutomationTypes
Add-Type 'using System; using System.Text; using System.Runtime.InteropServices; public static class W {
 [StructLayout(LayoutKind.Sequential)] public struct R { public int L,T,Rr,B; }
 [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")] public static extern bool SetCursorPos(int x,int y);
 [DllImport("user32.dll")] public static extern void mouse_event(uint f,uint x,uint y,uint d,UIntPtr e);
 [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h,int c);
 [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h,out uint p);
 [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h,int a,out R r,int s);
 public static R Rect(IntPtr h){ R r; DwmGetWindowAttribute(h,9,out r,16); return r; }
 public static void Click(int x,int y){ SetCursorPos(x,y); System.Threading.Thread.Sleep(120); mouse_event(2,0,0,0,UIntPtr.Zero); mouse_event(4,0,0,0,UIntPtr.Zero); } }'
[void][W]::SetProcessDPIAware()
$A = [System.Windows.Automation.AutomationElement]; $T = [System.Windows.Automation.TreeScope]
$idx = @{}
function Items($p) { @($A::RootElement.FindAll($T::Descendants, (New-Object System.Windows.Automation.PropertyCondition $A::ProcessIdProperty, $p.Id))) }
function Shot($p, $dir, $n) {
  [W]::SetCursorPos(1, 1) | Out-Null; Start-Sleep -Milliseconds 500
  $h = [W]::GetForegroundWindow(); $r = [W]::Rect($h); $w = $r.Rr - $r.L; $hh = $r.B - $r.T
  $m = New-Object System.Drawing.Bitmap $w, $hh; $g = [System.Drawing.Graphics]::FromImage($m); $g.CopyFromScreen($r.L, $r.T, 0, 0, $m.Size); $m.Save("$dir\$n.png"); $g.Dispose(); $m.Dispose()
  $e = Items $p | ForEach-Object { $c = $_.Current; $b = $c.BoundingRectangle; if ($b.IsEmpty) { ,@($c.Name, $c.ControlType.ProgrammaticName, 0, 0, 0, 0) } else { ,@($c.Name, $c.ControlType.ProgrammaticName, [int]($b.X - $r.L), [int]($b.Y - $r.T), [int]$b.Width, [int]$b.Height) } }
  ConvertTo-Json @{ w = $w; h = $hh; e = @($e) } -Depth 5 -Compress | Set-Content "$dir\$n.json" -Encoding utf8
}
function Press($p, $lang, $key, $name) {
  $all = Items $p
  if ($lang -eq 'pl') { $f = -1; for ($i = 0; $i -lt $all.Count; $i++) { if ($all[$i].Current.Name -eq $name -and $all[$i].Current.ControlType.ProgrammaticName -notmatch 'Window|TitleBar') { $f = $i } }
    if ($f -lt 0) { $all | ForEach-Object { Write-Host "UIA: $($_.Current.ControlType.ProgrammaticName) | $($_.Current.Name)" }; throw "Brak elementu: $name" }; $idx[$key] = $f }
  $b = $all[$idx[$key]].Current.BoundingRectangle; [W]::Click([int]($b.X + $b.Width / 2), [int]($b.Y + $b.Height / 2)); Start-Sleep -Milliseconds 1200
}
function Run($lang, $files) {
  New-Item -Force 'HKCU:\Software\Paker\PrintToPDF' | Out-Null
  Set-ItemProperty 'HKCU:\Software\Paker\PrintToPDF' Language $lang; Set-ItemProperty 'HKCU:\Software\Paker\PrintToPDF' Theme 1 -Type DWord
  $p = if ($files) { Start-Process $Exe -ArgumentList ($files | ForEach-Object { "`"$_`"" }) -PassThru } else { Start-Process $Exe -PassThru }
  for ($i = 0; $i -lt 40; $i++) { Start-Sleep -Milliseconds 500; $p.Refresh(); if ($p.MainWindowHandle -ne 0) { break } }
  Start-Sleep 3; $p.Refresh(); [void][W]::SetForegroundWindow($p.MainWindowHandle); Start-Sleep -Milliseconds 700
  $r = [W]::Rect([W]::GetForegroundWindow()); [W]::Click($r.L + 200, $r.T + 12); $p
}
function Stop1($p) { Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue; Start-Sleep -Milliseconds 700 }
$S = "$env:TEMP\s"; New-Item -ItemType Directory -Force $S | Out-Null; Copy-Item "$PSScriptRoot\probki\*" $S
$F = @('Holiday photo.jpg', 'Receipt.jpg', 'Report.pdf') | ForEach-Object { "$S\$_" }
$langs = 'pl','en','de','fr','es','it','pt','nl','cs','sk','uk','ru','tr','zh'
foreach ($l in $langs) { $d = "$Out\$l"; New-Item -ItemType Directory -Force $d | Out-Null; $p = Run $l $null; Shot $p $d 'brak'; Stop1 $p }
Start-Process $Exe '--install-printer' -Wait; Start-Sleep 2
foreach ($l in $langs) { $d = "$Out\$l"
  $p = Run $l $null; Shot $p $d 'puste'
  Press $p $l 'ust' 'Ustawienia'; Press $p $l 'prog' 'Ustawienia programu'; Shot $p $d 'ustawienia'; Stop1 $p
  $p = Run $l $F; Shot $p $d 'pliki'; Press $p $l 'poz' 'Report'; Shot $p $d 'zaznaczony'; Press $p $l 'gora' 'W górę'; Shot $p $d 'gora'; Stop1 $p
  Write-Host "$l gotowe" }

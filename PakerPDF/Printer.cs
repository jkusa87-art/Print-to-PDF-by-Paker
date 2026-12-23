using System.Diagnostics;
using System.Security;
using System.Security.AccessControl;
using System.Security.Principal;

namespace PakerPdf;

/// <summary>
/// Drukarka „Print to PDF by Paker”.
/// Używa wbudowanego w Windows sterownika „Microsoft Print To PDF”, ale zamiast okna „Zapisz jako”
/// zapisuje wydruk do pliku w folderze kolejki – stamtąd odbiera go program i pokazuje w swoim oknie.
/// Instalacja/usuwanie wymaga uprawnień administratora (robi to instalator).
/// </summary>
internal static class Printer
{
    public const string Name = "Print to PDF by Paker";
    public const string Driver = "Microsoft Print To PDF";

    public static string SpoolDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Paker", "PrintToPDF", "spool");

    /// <summary>Plik, do którego bufor wydruku Windows zapisuje każde zadanie (to jest „port” drukarki).</summary>
    public static string PortFile => Path.Combine(SpoolDir, "PrintToPDF-by-Paker.pdf");

    /// <summary>Znacznik zostawiany przez instalator: zadanie Windows ma teraz uruchomić program w tle.</summary>
    public static string StartMarker => Path.Combine(SpoolDir, "start");
    public const string TaskName = "Print to PDF";

    /// <summary>Czeka, aż na naszej drukarce pojawi się zadanie albo gotowy plik.</summary>
    public static bool WaitForPrintout(TimeSpan limit)
    {
        var end = DateTime.UtcNow + limit;
        do
        {
            if (File.Exists(PortFile) || PrintQueue.Jobs(Name).Count > 0) return true;
            Thread.Sleep(250);
        } while (DateTime.UtcNow < end);
        return false;
    }

    /// <summary>Zadanie Windows, które uruchamia program, gdy ktoś drukuje, a program nie działa. Bez uprawnień administratora.</summary>
    private static string TaskXml(string exe)
    {
        const string log = "Microsoft-Windows-PrintService/Operational";
        string query = $"<QueryList><Query Id=\"0\" Path=\"{log}\"><Select Path=\"{log}\">*[System[(EventID=800 or EventID=801 or EventID=307)]]</Select></Query></QueryList>";
        static string X(string s) => SecurityElement.Escape(s)!;
        return "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
            "<RegistrationInfo><Author>PakerSoft.com</Author><Description>Print to PDF by Paker</Description></RegistrationInfo>" +
            $"<Triggers><EventTrigger><Enabled>true</Enabled><Subscription>{X(query)}</Subscription></EventTrigger></Triggers>" +
            "<Principals><Principal id=\"Author\"><GroupId>S-1-5-32-545</GroupId><RunLevel>LeastPrivilege</RunLevel></Principal></Principals>" +
            "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>" +
            "<StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><AllowHardTerminate>false</AllowHardTerminate><AllowStartOnDemand>true</AllowStartOnDemand>" +
            "<Enabled>true</Enabled><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>5</Priority></Settings>" +
            $"<Actions Context=\"Author\"><Exec><Command>{X(exe)}</Command><Arguments>--wake</Arguments></Exec></Actions></Task>";
    }

    public static bool IsInstalled()
    {
        try
        {
            return System.Drawing.Printing.PrinterSettings.InstalledPrinters.Cast<string>()
                .Any(p => p.Equals(Name, StringComparison.OrdinalIgnoreCase));
        }
        catch { return false; }
    }

    /// <summary>Instaluje drukarkę. Zwraca 0 przy sukcesie.</summary>
    public static int Install(TextWriter log)
    {
        try
        {
            Directory.CreateDirectory(SpoolDir);
            GrantUsersModify(Path.GetDirectoryName(SpoolDir)!);
        }
        catch (Exception ex) { log.WriteLine("Folder kolejki: " + ex.Message); return 2; }

        int rc = RunPowerShell(InstallScript(), log);
        // budzenie programu przy drukowaniu; niepowodzenie nie przeszkadza samej drukarce
        try
        {
            File.WriteAllText(StartMarker, "");
            RunPowerShell($@"
$ErrorActionPreference = 'Stop'
wevtutil sl 'Microsoft-Windows-PrintService/Operational' /e:true
Register-ScheduledTask -TaskPath '\Paker\' -TaskName '{TaskName}' -Xml '{Ps(TaskXml(Environment.ProcessPath!))}' -Force | Out-Null
Write-Output 'Zadanie OK'
", log);
        }
        catch (Exception ex) { log.WriteLine("Zadanie: " + ex.Message); }
        return rc;
    }

    private static string InstallScript()
    {
        string port = Ps(PortFile), name = Ps(Name), drv = Ps(Driver);
        return $@"
$ErrorActionPreference = 'Stop'
$port = '{port}'; $name = '{name}'; $drv = '{drv}'
if (-not (Get-PrinterDriver -Name $drv -ErrorAction SilentlyContinue)) {{
  try {{ Enable-WindowsOptionalFeature -Online -FeatureName 'Printing-PrintToPDFServices-Features' -All -NoRestart | Out-Null }} catch {{ }}
  try {{ Add-PrinterDriver -Name $drv }} catch {{ }}
}}
if (-not (Get-PrinterDriver -Name $drv -ErrorAction SilentlyContinue)) {{ Write-Output 'BRAK_STEROWNIKA'; exit 3 }}
if (-not (Get-PrinterPort -Name $port -ErrorAction SilentlyContinue)) {{
  try {{ Add-PrinterPort -Name $port }}
  catch {{
    # zapasowo: port lokalny wpisany w rejestr + restart bufora wydruku
    New-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Ports' -Name $port -Value '' -PropertyType String -Force | Out-Null
    Restart-Service -Name Spooler -Force
    Start-Sleep -Seconds 2
  }}
}}
if (Get-Printer -Name $name -ErrorAction SilentlyContinue) {{ Remove-Printer -Name $name }}
Add-Printer -Name $name -DriverName $drv -PortName $port
Write-Output 'OK'
";
    }

    private static string UninstallScript() => $@"
$port = '{Ps(PortFile)}'; $name = '{Ps(Name)}'
Unregister-ScheduledTask -TaskPath '\Paker\' -TaskName '{TaskName}' -Confirm:$false -ErrorAction SilentlyContinue
Remove-Printer -Name $name -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 500
Remove-PrinterPort -Name $port -ErrorAction SilentlyContinue
Write-Output 'OK'
";

    /// <summary>Usuwa drukarkę i jej port (przy odinstalowaniu).</summary>
    public static int Uninstall(TextWriter log)
    {
        int rc = RunPowerShell(UninstallScript(), log);
        try { if (Directory.Exists(SpoolDir)) Directory.Delete(SpoolDir, true); } catch { }
        return rc;
    }

    /// <summary>
    /// Wersja ze Sklepu: program z pakietu MSIX nie ma uprawnień administratora, więc sam uruchamia PowerShell
    /// z oknem UAC (ten sam skrypt co instalator). Folder kolejki dostaje prawa dla użytkowników w tym samym skrypcie.
    /// </summary>
    public static int RunElevated(bool install)
    {
        string script = install
            ? $@"
$dir = '{Ps(SpoolDir)}'
New-Item -ItemType Directory -Force -Path $dir | Out-Null
icacls (Split-Path $dir) /grant '*S-1-5-32-545:(OI)(CI)M' | Out-Null
" + InstallScript()
            : UninstallScript() + $@"
Remove-Item -Recurse -Force '{Ps(Path.GetDirectoryName(SpoolDir)!)}' -ErrorAction SilentlyContinue
";
        string ps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe");
        var psi = new ProcessStartInfo(ps)
        {
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden,
            Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " +
                        Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(script)),
        };
        using var p = Process.Start(psi)!;
        p.WaitForExit();
        return p.ExitCode;
    }

    private static string Ps(string s) => s.Replace("'", "''");

    private static int RunPowerShell(string script, TextWriter log)
    {
        string ps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe");
        var psi = new ProcessStartInfo(ps)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var a in new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-EncodedCommand",
                     Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(script)) })
            psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        string o = p.StandardOutput.ReadToEnd(), e = p.StandardError.ReadToEnd();
        p.WaitForExit();
        log.WriteLine(o.Trim());
        if (e.Trim().Length > 0) log.WriteLine(e.Trim());
        return p.ExitCode;
    }

    /// <summary>Użytkownicy muszą móc zabrać (przenieść/usunąć) plik zapisany przez bufor wydruku.</summary>
    private static void GrantUsersModify(string dir)
    {
        var di = new DirectoryInfo(dir);
        var acl = di.GetAccessControl();
        var users = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);
        acl.AddAccessRule(new FileSystemAccessRule(users, FileSystemRights.Modify,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        di.SetAccessControl(acl);
    }

    /// <summary>
    /// Wysyła plik (np. .docx, .xlsx, .txt) do druku na naszej drukarce przez program, który go obsługuje
    /// (polecenie „printto” z Eksploratora). Wynik wraca do okna jak każdy inny wydruk.
    /// </summary>
    public static bool TryPrintTo(string file)
    {
        try
        {
            var psi = new ProcessStartInfo(file) { UseShellExecute = true };
            if (!psi.Verbs.Contains("printto", StringComparer.OrdinalIgnoreCase)) return false;
            psi.Verb = "printto";
            psi.Arguments = "\"" + Name + "\"";
            psi.WindowStyle = ProcessWindowStyle.Minimized;
            Process.Start(psi);
            return true;
        }
        catch { return false; }
    }
}

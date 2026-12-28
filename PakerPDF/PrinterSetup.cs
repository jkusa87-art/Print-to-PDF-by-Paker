using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace PakerPdf;

/// <summary>
/// Zakładanie i usuwanie drukarki bezpośrednio przez funkcje Windows (bufor wydruku, Harmonogram zadań).
/// Bez PowerShella: antywirusy (np. Norton) blokowały ukryte, zakodowane polecenie, którego używały wcześniejsze wersje.
/// </summary>
internal static class PrinterSetup
{
    private const string EventLog = "Microsoft-Windows-PrintService/Operational";

    // ───────── sterownik ─────────
    public static bool EnsureDriver(string driver, TextWriter log)
    {
        if (HasDriver(driver)) return true;
        AddDriver(driver, log);
        if (HasDriver(driver)) return true;
        // „Microsoft Print to PDF” wyłączone w składnikach Windows
        try { Run("dism.exe", log, "/Online", "/Enable-Feature", "/FeatureName:Printing-PrintToPDFServices-Features", "/All", "/NoRestart", "/Quiet"); }
        catch (Exception e) when (e is Win32Exception or IOException) { log.WriteLine("Składnik Windows: " + e.Message); }
        if (!HasDriver(driver)) AddDriver(driver, log);
        return HasDriver(driver);
    }

    private static void AddDriver(string driver, TextWriter log)
    {
        int hr = InstallPrinterDriverFromPackageW(null, null, driver, null, 0);
        log.WriteLine($"Sterownik: 0x{hr:X8}");
    }

    private static bool HasDriver(string name) =>
        Names((IntPtr buf, int size, out int need, out int count) => EnumPrinterDriversW(null, null, 1, buf, size, out need, out count)).Contains(name, StringComparer.OrdinalIgnoreCase);

    // ───────── port ─────────
    public static void EnsurePort(string port, TextWriter log)
    {
        if (HasPort(port)) return;
        int error = Port("AddPort", port);
        log.WriteLine($"Port: {error}");
        if (HasPort(port)) return;
        // zapasowo: port lokalny wpisany w rejestr + restart bufora wydruku
        using (var key = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Ports")) key.SetValue(port, "", RegistryValueKind.String);
        Run("net.exe", log, "stop", "spooler", "/y"); Run("net.exe", log, "start", "spooler");
        Thread.Sleep(2000);
        if (!HasPort(port)) throw new Win32Exception(error);
    }

    public static void RemovePort(string port, TextWriter log) { if (HasPort(port)) log.WriteLine($"Port usunięty: {Port("DeletePort", port)}"); }

    private static bool HasPort(string port) =>
        Names((IntPtr buf, int size, out int need, out int count) => EnumPortsW(null, 1, buf, size, out need, out count)).Contains(port, StringComparer.OrdinalIgnoreCase);

    private static int Port(string what, string port)
    {
        var access = new PrinterDefaults { DesiredAccess = 1 /* SERVER_ACCESS_ADMINISTER */ };
        if (!OpenPrinterW(",XcvMonitor Local Port", out var h, ref access)) return Marshal.GetLastWin32Error();
        try
        {
            var data = System.Text.Encoding.Unicode.GetBytes(port + "\0");
            return XcvDataW(h, what, data, data.Length, IntPtr.Zero, 0, out _, out int status) ? status : Marshal.GetLastWin32Error();
        }
        finally { ClosePrinter(h); }
    }

    // ───────── drukarka ─────────
    public static void AddPrinter(string name, string driver, string port, TextWriter log)
    {
        RemovePrinter(name, log);
        var info = new PrinterInfo2 { PrinterName = name, PortName = port, DriverName = driver, PrintProcessor = "winprint", Datatype = "RAW", Attributes = 0x40 /* lokalna */ };
        for (int i = 0; ; i++)
        {
            var h = AddPrinterW(null, 2, ref info);
            if (h != IntPtr.Zero) { ClosePrinter(h); return; }
            int error = Marshal.GetLastWin32Error();
            if (error != 1802 || i == 10) throw new Win32Exception(error); // poprzednia jest jeszcze usuwana
            Thread.Sleep(500);
        }
    }

    public static void RemovePrinter(string name, TextWriter log)
    {
        var access = new PrinterDefaults { DesiredAccess = 0xF000C /* PRINTER_ALL_ACCESS */ };
        if (!OpenPrinterW(name, out var h, ref access)) return;
        try { if (!DeletePrinter(h)) log.WriteLine("Usuwanie drukarki: " + new Win32Exception(Marshal.GetLastWin32Error()).Message); }
        finally { ClosePrinter(h); }
    }

    // ───────── zadanie, które budzi program przy drukowaniu ─────────
    public static void AddTask(string name, string xml)
    {
        using (var events = new EventLogConfiguration(EventLog)) if (!events.IsEnabled) { events.IsEnabled = true; events.SaveChanges(); }
        dynamic root = Scheduler().GetFolder(@"\"); dynamic folder;
        try { folder = root.GetFolder("Paker"); } catch (Exception e) when (e is IOException or COMException) { folder = root.CreateFolder("Paker", null); }
        folder.RegisterTask(name, xml, 6 /* utwórz albo zastąp */, null, null, 4 /* grupa */, null);
    }

    public static void RemoveTask(string name)
    {
        try { Scheduler().GetFolder(@"\Paker").DeleteTask(name, 0); } catch (Exception e) when (e is IOException or COMException) { }
    }

    private static dynamic Scheduler()
    {
        dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true)!)!;
        service.Connect();
        return service;
    }

    // ───────── pomocnicze ─────────
    private static void Run(string exe, TextWriter log, params string[] args)
    {
        var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, exe)) { UseShellExecute = false, CreateNoWindow = true };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        p.WaitForExit();
        log.WriteLine($"{exe} {args[0]}: {p.ExitCode}");
    }

    private delegate bool Lister(IntPtr buf, int size, out int need, out int count);

    /// <summary>Lista nazw z bufora wydruku (struktury poziomu 1 mają tylko wskaźnik na nazwę).</summary>
    private static List<string> Names(Lister list)
    {
        var result = new List<string>();
        list(IntPtr.Zero, 0, out int need, out _);
        if (need == 0) return result;
        var buf = Marshal.AllocHGlobal(need);
        try
        {
            if (list(buf, need, out _, out int count))
                for (int i = 0; i < count; i++) if (Marshal.PtrToStringUni(Marshal.ReadIntPtr(buf, i * IntPtr.Size)) is { } s) result.Add(s);
        }
        finally { Marshal.FreeHGlobal(buf); }
        return result;
    }

    [StructLayout(LayoutKind.Sequential)] private struct PrinterDefaults { public IntPtr Datatype, DevMode; public int DesiredAccess; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct PrinterInfo2
    {
        public string? ServerName, PrinterName, ShareName, PortName, DriverName, Comment, Location;
        public IntPtr DevMode;
        public string? SepFile, PrintProcessor, Datatype, Parameters;
        public IntPtr SecurityDescriptor;
        public int Attributes, Priority, DefaultPriority, StartTime, UntilTime, Status, Jobs, AveragePpm;
    }

    [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool OpenPrinterW(string name, out IntPtr h, ref PrinterDefaults access);
    [DllImport("winspool.drv", SetLastError = true)] private static extern bool ClosePrinter(IntPtr h);
    [DllImport("winspool.drv", SetLastError = true)] private static extern bool DeletePrinter(IntPtr h);
    [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)] private static extern IntPtr AddPrinterW(string? server, int level, ref PrinterInfo2 info);
    [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool EnumPortsW(string? server, int level, IntPtr buf, int size, out int need, out int count);
    [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool EnumPrinterDriversW(string? server, string? env, int level, IntPtr buf, int size, out int need, out int count);
    [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool XcvDataW(IntPtr h, string what, byte[] input, int inputSize, IntPtr output, int outputSize, out int need, out int status);
    [DllImport("winspool.drv", CharSet = CharSet.Unicode)] private static extern int InstallPrinterDriverFromPackageW(string? server, string? inf, string driver, string? env, int flags);
}

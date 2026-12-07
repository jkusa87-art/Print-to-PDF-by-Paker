using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using Microsoft.Win32;

namespace PakerPdf;

/// <summary>Teksty: po polsku, gdy Windows jest po polsku, w innym przypadku po angielsku.</summary>
internal static class L
{
    /// <summary>Język z ustawień: "" = jak Windows, "pl", "en".</summary>
    public static bool Pl { get; private set; } = Detect();

    private static bool Detect()
    {
        string l = Settings.Get("Language", "");
        return l == "" ? System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pl" : l == "pl";
    }

    public static void Reload() => Pl = Detect();
    public static string T(string pl, string en) => Pl ? pl : en;
}

/// <summary>Ustawienia użytkownika (rejestr HKCU\Software\Paker\PrintToPDF).</summary>
internal static class Settings
{
    private const string Key = @"Software\Paker\PrintToPDF";

    public static string Get(string name, string def)
    {
        try { using var k = Registry.CurrentUser.OpenSubKey(Key); return k?.GetValue(name) as string ?? def; } catch { return def; }
    }

    public static void Set(string name, string value)
    {
        try { using var k = Registry.CurrentUser.CreateSubKey(Key); k.SetValue(name, value); } catch { }
    }

    public static bool GetBool(string name, bool def) => Get(name, def ? "1" : "0") == "1";
    public static void SetBool(string name, bool v) => Set(name, v ? "1" : "0");
}

/// <summary>
/// Jedna kopia programu na sesję użytkownika. Kolejne uruchomienia (np. „Połącz w PDF” z menu
/// Eksploratora dla kilku plików naraz) przekazują pliki działającej kopii przez nazwany potok.
/// </summary>
internal sealed class SingleInstance : IDisposable
{
    private static readonly string Id = "PakerPDF-" + Process.GetCurrentProcess().SessionId + "-" + Environment.UserName;
    private readonly Mutex _mutex;
    public bool IsFirst { get; }

    public SingleInstance()
    {
        _mutex = new Mutex(true, @"Local\" + Id, out bool created);
        IsFirst = created;
    }

    /// <summary>Wysyła polecenia do pierwszej kopii. Zwraca false, gdy nie odpowiada.</summary>
    public static bool Send(IEnumerable<string> lines)
    {
        for (int attempt = 0; attempt < 25; attempt++)
        {
            try
            {
                using var c = new NamedPipeClientStream(".", Id, PipeDirection.Out);
                c.Connect(400);
                using var w = new StreamWriter(c, new UTF8Encoding(false));
                foreach (var l in lines) w.WriteLine(l);
                w.Flush();
                return true;
            }
            catch { Thread.Sleep(200); } // pierwsza kopia może się jeszcze uruchamiać
        }
        return false;
    }

    /// <summary>Nasłuchuje poleceń od kolejnych kopii (w tle).</summary>
    public void Listen(Action<string> onLine)
    {
        var t = new Thread(() =>
        {
            while (true)
            {
                try
                {
                    using var s = new NamedPipeServerStream(Id, PipeDirection.In, 1, PipeTransmissionMode.Byte);
                    s.WaitForConnection();
                    using var r = new StreamReader(s, Encoding.UTF8);
                    string? l;
                    while ((l = r.ReadLine()) != null) if (l.Length > 0) onLine(l);
                }
                catch { Thread.Sleep(300); }
            }
        }) { IsBackground = true, Name = "PakerPDF-pipe" };
        t.Start();
    }

    public void Dispose()
    {
        try { if (IsFirst) _mutex.ReleaseMutex(); } catch { }
        _mutex.Dispose();
    }
}

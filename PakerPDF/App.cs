using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using Microsoft.Win32;

namespace PakerPdf;

/// <summary>Teksty w 14 językach: wybrany w ustawieniach, inaczej jak Windows, a gdy go nie ma – po angielsku.</summary>
internal static class L
{
    public static readonly string[] Codes = { "pl", "en", "de", "fr", "es", "it", "pt", "nl", "cs", "sk", "uk", "ru", "tr", "zh" };
    public static readonly Dictionary<string, string> Names = new()
    {
        ["pl"] = "Polski", ["en"] = "English", ["de"] = "Deutsch", ["fr"] = "Français", ["es"] = "Español", ["it"] = "Italiano", ["pt"] = "Português",
        ["nl"] = "Nederlands", ["cs"] = "Čeština", ["sk"] = "Slovenčina", ["uk"] = "Українська", ["ru"] = "Русский", ["tr"] = "Türkçe", ["zh"] = "中文",
    };

    /// <summary>Kod języka interfejsu (pl, en, de…). Ustawienie "Language": "" = jak Windows.</summary>
    public static string Lang { get; private set; } = Detect();
    public static bool Pl => Lang == "pl";
    public static string AppName => Teksty.AppNames.TryGetValue(Lang, out var n) ? n : Teksty.AppNames["en"];

    private static string Detect()
    {
        string l = Settings.Get("Language", "");
        if (Array.IndexOf(Codes, l) >= 0) return l;
        string sys = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return Array.IndexOf(Codes, sys) >= 0 ? sys : "en";
    }

    public static void Reload() => Lang = Detect();

    public static string T(string pl, string en)
    {
        if (Lang == "pl") return pl;
        if (Lang == "en") return en;
        int i = Array.IndexOf(Teksty.Codes, Lang);
        return i >= 0 && Teksty.More.TryGetValue(pl, out var t) ? t[i] : en;
    }

    public static string F(string pl, string en, params object[] a) => string.Format(T(pl, en), a);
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

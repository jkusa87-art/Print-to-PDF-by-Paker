using System.Runtime.InteropServices;

namespace PakerPdf;

/// <summary>
/// Odbiera gotowe wydruki z folderu kolejki: gdy bufor Windows skończy zapisywać plik,
/// przenosi go do folderu użytkownika pod nazwą dokumentu i zgłasza zdarzenie <see cref="Received"/>.
/// Nazwę dokumentu (np. „Raport.docx”) i właściciela zadania odczytuje z kolejki drukarki.
/// </summary>
internal sealed class SpoolWatcher : IDisposable
{
    public event Action<string, string>? Received; // (ścieżka pliku PDF, nazwa dokumentu)

    public static string JobsDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Paker", "PrintToPDF", "jobs");

    private readonly System.Threading.Timer _timer;
    // zadania widziane w kolejce, w kolejności numerów: k-ty plik z portu = k-te zadanie
    private readonly SortedDictionary<int, PrintQueue.Job> _seen = new();
    private int _busy;

    public SpoolWatcher()
    {
        Directory.CreateDirectory(JobsDir);
        _timer = new System.Threading.Timer(_ => Tick(), null, 300, 300);
    }

    private void Tick()
    {
        if (Interlocked.Exchange(ref _busy, 1) == 1) return;
        try
        {
            var jobs = PrintQueue.Jobs(Printer.Name);
            foreach (var j in jobs) _seen.TryAdd(j.Id, j);

            string port = Printer.PortFile;
            // zadania innych użytkowników, które już zniknęły i których plik ktoś zabrał – zapomnij
            if (!File.Exists(port))
                foreach (var id in _seen.Where(kv => !IsMine(kv.Value) && jobs.All(j => j.Id != kv.Key)).Select(kv => kv.Key).ToList())
                    _seen.Remove(id);
            if (!File.Exists(port) || new FileInfo(port).Length == 0 || !CanOpenExclusive(port))
            {
                // zapomnij stare zadania, które zniknęły bez pliku (np. anulowane), gdy kolejka jest pusta
                if (jobs.Count == 0 && !File.Exists(port)) _seen.Clear();
                return;
            }

            // najstarsze zadanie, które jeszcze nie dostało pliku
            PrintQueue.Job? job = _seen.Count > 0 ? _seen.First().Value : null;

            // wydruk innego użytkownika (np. drugi zalogowany) – zostaw go jego programowi
            if (job != null && !IsMine(job)) return;
            if (job != null) _seen.Remove(job.Id);

            string name = CleanName(job?.Document);
            string dest = Unique(Path.Combine(JobsDir, name + ".pdf"));
            try { File.Move(port, dest); }
            catch
            {
                File.Copy(port, dest, true);
                try { File.Delete(port); } catch { }
            }
            Received?.Invoke(dest, name);
        }
        catch { /* spróbujemy przy następnym tyknięciu */ }
        finally { Interlocked.Exchange(ref _busy, 0); }
    }

    private static bool IsMine(PrintQueue.Job j) =>
        j.User.Length == 0 || j.User[(j.User.LastIndexOf('\\') + 1)..].Equals(Environment.UserName, StringComparison.OrdinalIgnoreCase);

    private static bool CanOpenExclusive(string f)
    {
        try { using var s = new FileStream(f, FileMode.Open, FileAccess.ReadWrite, FileShare.None); return true; }
        catch { return false; }
    }

    /// <summary>„Microsoft Word - Raport kwartalny.docx” → „Raport kwartalny”.</summary>
    public static string CleanName(string? doc)
    {
        string n = string.IsNullOrWhiteSpace(doc) ? "Wydruk " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") : doc.Trim();
        // przedrostki typu „Microsoft Word - ”
        foreach (var pre in new[] { "Microsoft Word - ", "Microsoft Excel - ", "Microsoft PowerPoint - " })
            if (n.StartsWith(pre, StringComparison.OrdinalIgnoreCase)) n = n[pre.Length..];
        // dopisek programu w tytule okna: „Poczta.txt — Notatnik”, „Strona – Google Chrome”
        foreach (var sep in new[] { " — ", " – ", " - " })
        {
            int k = n.LastIndexOf(sep, StringComparison.Ordinal);
            if (k <= 0) continue;
            string app = n[(k + sep.Length)..].Trim();
            if (KnownApps.Any(a => app.Equals(a, StringComparison.OrdinalIgnoreCase))) { n = n[..k].Trim(); break; }
        }
        // adres strony z przeglądarki → sama nazwa
        if (n.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || n.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            try { var u = new Uri(n); n = u.Host + u.AbsolutePath.TrimEnd('/').Replace('/', ' '); } catch { }
        }
        // ścieżka pliku → nazwa bez folderu
        try { if (n.Contains('\\')) n = Path.GetFileName(n); } catch { }
        string ext = Path.GetExtension(n);
        if (ext.Length is > 2 and <= 5 && char.IsLetter(ext[1]) && ext.Skip(1).All(char.IsLetterOrDigit)) n = Path.GetFileNameWithoutExtension(n);
        foreach (char c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_');
        n = n.Trim(' ', '.');
        if (n.Length > 120) n = n[..120].Trim();
        return n.Length == 0 ? "Wydruk" : n;
    }

    private static readonly string[] KnownApps =
    {
        "Notatnik", "Notepad", "WordPad", "Paint", "Google Chrome", "Microsoft Edge", "Microsoft​ Edge", "Mozilla Firefox", "Opera",
        "Brave", "Word", "Excel", "PowerPoint", "Adobe Acrobat Reader", "Adobe Reader", "LibreOffice Writer", "LibreOffice Calc",
        "Zdjęcia", "Photos", "Notepad++", "Foxit PDF Reader", "SumatraPDF",
    };

    public static string Unique(string path)
    {
        if (!File.Exists(path)) return path;
        string dir = Path.GetDirectoryName(path)!, b = Path.GetFileNameWithoutExtension(path), e = Path.GetExtension(path);
        for (int i = 2; ; i++)
        {
            string p = Path.Combine(dir, $"{b} ({i}){e}");
            if (!File.Exists(p)) return p;
        }
    }

    public void Dispose() => _timer.Dispose();
}

/// <summary>Odczyt zadań z kolejki drukarki (Win32 EnumJobs).</summary>
internal static class PrintQueue
{
    public record Job(int Id, string Document, string User);

    [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool OpenPrinter(string name, out IntPtr h, IntPtr defaults);
    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool ClosePrinter(IntPtr h);
    [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool EnumJobs(IntPtr h, int first, int count, int level, IntPtr buf, int cb, out int needed, out int returned);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct JOB_INFO_1
    {
        public int JobId;
        public IntPtr pPrinterName, pMachineName, pUserName, pDocument, pDatatype, pStatus;
        public int Status, Priority, Position, TotalPages, PagesPrinted;
        public SYSTEMTIME Submitted;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SYSTEMTIME { public short a, b, c, d, e, f, g, h; }

    public static List<Job> Jobs(string printer)
    {
        var list = new List<Job>();
        if (!OpenPrinter(printer, out var h, IntPtr.Zero)) return list;
        try
        {
            EnumJobs(h, 0, 64, 1, IntPtr.Zero, 0, out int need, out _);
            if (need <= 0) return list;
            IntPtr buf = Marshal.AllocHGlobal(need);
            try
            {
                if (!EnumJobs(h, 0, 64, 1, buf, need, out _, out int n)) return list;
                int size = Marshal.SizeOf<JOB_INFO_1>();
                for (int i = 0; i < n; i++)
                {
                    var j = Marshal.PtrToStructure<JOB_INFO_1>(buf + i * size);
                    list.Add(new Job(j.JobId, Marshal.PtrToStringUni(j.pDocument) ?? "", Marshal.PtrToStringUni(j.pUserName) ?? ""));
                }
            }
            finally { Marshal.FreeHGlobal(buf); }
        }
        finally { ClosePrinter(h); }
        return list;
    }
}

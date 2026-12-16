using Android.App;
using Android.Content;
using Android.OS;
using Android.Print;
using Android.PrintServices;
using PrintJob = Android.PrintServices.PrintJob;

namespace PakerPdf.Droid;

/// <summary>Drukarka „Print to PDF by Paker” widoczna w oknie drukowania każdej aplikacji.</summary>
[Service(Name = "io.github.jkusa87art.printtopdf.PakerPrintService", Label = "Print to PDF by Paker", Icon = "@mipmap/appicon",
    Permission = "android.permission.BIND_PRINT_SERVICE", Exported = true)]
[IntentFilter(new[] { "android.printservice.PrintService" })]
[MetaData("android.printservice", Resource = "@xml/printservice")]
public class PakerPrintService : Android.PrintServices.PrintService
{
    protected override PrinterDiscoverySession OnCreatePrinterDiscoverySession() => new Session(this);

    protected override void OnPrintJobQueued(PrintJob? printJob)
    {
        if (printJob == null || !printJob.Start()) return;
        try
        {
            var fd = printJob.Document?.Data ?? throw new IOException("Brak danych wydruku");
            string name = Queue.CleanName(printJob.Info?.Label);
            string path = Queue.NewPath(this);
            using (var input = new Java.IO.FileInputStream(fd.FileDescriptor))
            using (var output = new Java.IO.FileOutputStream(path + ".part"))
            {
                var buf = new byte[1 << 16];
                int n;
                while ((n = input.Read(buf)) > 0) output.Write(buf, 0, n);
            }
            fd.Close();
            File.WriteAllText(path + ".name", name);
            File.Move(path + ".part", path);
            printJob.Complete();
            Show(name);
        }
        catch (Exception ex) { printJob.Fail(ex.Message); }
    }

    protected override void OnRequestCancelPrintJob(PrintJob? printJob) => printJob?.Cancel();

    /// <summary>Otwiera program; gdy system na to nie pozwoli, zostaje powiadomienie.</summary>
    private void Show(string name)
    {
        var open = new Intent(this, typeof(MainActivity));
        open.AddFlags(ActivityFlags.NewTask | ActivityFlags.SingleTop);
        var manager = (NotificationManager)GetSystemService(NotificationService)!;
        string lang = Java.Util.Locale.Default.Language ?? "en";
        manager.CreateNotificationChannel(new NotificationChannel("prints", Pick(Channel, lang), NotificationImportance.High));
        var tap = PendingIntent.GetActivity(this, 0, open, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
        var note = new Notification.Builder(this, "prints")
            .SetSmallIcon(Android.Resource.Drawable.IcMenuSave)
            .SetContentTitle(Pick(Ready, lang))
            .SetContentText(name)
            .SetContentIntent(tap)
            .SetAutoCancel(true)
            .Build();
        manager.Notify(1, note);
        try { StartActivity(open); } catch { }
        MainActivity.Current?.RunOnUiThread(() => MainActivity.Current?.LoadQueue());
    }

    private sealed class Session : PrinterDiscoverySession
    {
        private readonly PakerPrintService _s;
        public Session(PakerPrintService s) => _s = s;

        private PrinterInfo Printer()
        {
            var id = _s.GeneratePrinterId("paker-pdf")!;
            var caps = new PrinterCapabilitiesInfo.Builder(id)
                .AddMediaSize(PrintAttributes.MediaSize.IsoA4!, true)
                .AddMediaSize(PrintAttributes.MediaSize.IsoA3!, false)
                .AddMediaSize(PrintAttributes.MediaSize.IsoA5!, false)
                .AddMediaSize(PrintAttributes.MediaSize.NaLetter!, false)
                .AddMediaSize(PrintAttributes.MediaSize.NaLegal!, false)
                .AddResolution(new PrintAttributes.Resolution("pdf", "600 dpi", 600, 600), true)
                .SetColorModes((int)(PrintColorMode.Color | PrintColorMode.Monochrome), (int)PrintColorMode.Color)
                .SetMinMargins(PrintAttributes.Margins.NoMargins!)
                .Build();
            return new PrinterInfo.Builder(id, "Print to PDF by Paker", PrinterStatus.Idle).SetCapabilities(caps).Build()!;
        }

        public override void OnStartPrinterDiscovery(IList<PrinterId> priorityList) => AddPrinters(new List<PrinterInfo> { Printer() });
        public override void OnStartPrinterStateTracking(PrinterId printerId) => AddPrinters(new List<PrinterInfo> { Printer() });
        public override void OnStopPrinterDiscovery() { }
        public override void OnValidatePrinters(IList<PrinterId> printerIds) { }
        public override void OnStopPrinterStateTracking(PrinterId printerId) { }
        public override void OnDestroy() { }
    }

    // teksty powiadomienia w języku telefonu (14 języków, inaczej angielski)
    private static string Pick(Dictionary<string, string> d, string lang) => d.TryGetValue(lang, out var s) ? s : d["en"];
    private static readonly Dictionary<string, string> Channel = new()
    {
        ["pl"] = "Wydruki", ["en"] = "Printouts", ["de"] = "Ausdrucke", ["fr"] = "Impressions", ["es"] = "Impresiones", ["it"] = "Stampe", ["pt"] = "Impressões",
        ["nl"] = "Afdrukken", ["cs"] = "Výtisky", ["sk"] = "Výtlačky", ["uk"] = "Роздруківки", ["ru"] = "Распечатки", ["tr"] = "Çıktılar", ["zh"] = "打印件",
    };
    private static readonly Dictionary<string, string> Ready = new()
    {
        ["pl"] = "Wydruk gotowy", ["en"] = "Printout ready", ["de"] = "Ausdruck fertig", ["fr"] = "Impression prête", ["es"] = "Impresión lista", ["it"] = "Stampa pronta", ["pt"] = "Impressão pronta",
        ["nl"] = "Afdruk klaar", ["cs"] = "Výtisk je hotový", ["sk"] = "Výtlačok je hotový", ["uk"] = "Роздруківка готова", ["ru"] = "Распечатка готова", ["tr"] = "Çıktı hazır", ["zh"] = "打印件已就绪",
    };
}

/// <summary>Wydruki czekające na zapisanie (katalog programu) – nie giną po zamknięciu aplikacji.</summary>
internal static class Queue
{
    private static string Dir(Context c)
    {
        string d = Path.Combine(c.FilesDir!.AbsolutePath, "queue");
        Directory.CreateDirectory(d);
        return d;
    }

    public static string NewPath(Context c) => Path.Combine(Dir(c), DateTime.UtcNow.Ticks + ".pdf");

    public static IEnumerable<(string id, string path, string name)> List(Context c) =>
        Directory.GetFiles(Dir(c), "*.pdf").OrderBy(p => p, StringComparer.Ordinal).Select(p =>
            (Path.GetFileName(p), p, File.Exists(p + ".name") ? File.ReadAllText(p + ".name") : "wydruk"));

    public static void Delete(Context c, string id)
    {
        string p = Path.Combine(Dir(c), Path.GetFileName(id));
        File.Delete(p);
        File.Delete(p + ".name");
    }

    public static string CleanName(string? s)
    {
        s = (s ?? "").Trim();
        foreach (char ch in "\\/:*?\"<>|\r\n\t") s = s.Replace(ch, '_');
        if (s.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) s = s[..^4];
        if (s.Length > 80) s = s[..80];
        return s.Length == 0 ? "wydruk" : s;
    }
}

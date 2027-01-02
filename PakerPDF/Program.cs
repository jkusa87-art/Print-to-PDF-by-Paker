using System.Diagnostics;

namespace PakerPdf;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        // PDFsharp 6.2 (wersja Core) sam nie zna czcionek Windows – bez tego OCR nie mógł dołożyć warstwy tekstu
        // („No appropriate font found for family name 'Arial'”), więc wydruki-obrazy nie dawały się edytować.
        PdfSharp.Fonts.GlobalFontSettings.UseWindowsFontsUnderWindows = true;
        PakerFolder.Init("Drukuj do PDF", "Print to PDF", k => Settings.Get(k, ""), Settings.Set);

        // ── polecenia instalatora (uruchamiane jako administrator) ──
        if (args.Length > 0 && args[0] is "--install-printer" or "--uninstall-printer")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(App.InstallLogPath)!);
            using var log = new StreamWriter(App.InstallLogPath, append: true);
            log.WriteLine($"── {DateTime.Now:yyyy-MM-dd HH:mm:ss} {args[0]}");
            try { return args[0] == "--install-printer" ? Printer.Install(log) : Printer.Uninstall(log); }
            catch (Exception ex) { log.WriteLine(ex.ToString()); return 1; }
        }

        // zadanie Windows budzi program przy drukowaniu (gdy jest wyłączony) i zaraz po instalacji
        bool wake = args.Contains("--wake"), agent = args.Contains("--agent");
        if (wake)
        {
            bool installed = false;
            try { installed = File.Exists(Printer.StartMarker); if (installed) File.Delete(Printer.StartMarker); } catch { }
            if (installed) agent = true;
            else if (!Printer.WaitForPrintout(TimeSpan.FromSeconds(10))) return 0; // drukowano na innej drukarce
        }
        var files = args.Where(a => !a.StartsWith("--")).ToList();
        // wersja ze Sklepu: Windows uruchamia program „zadaniem startowym” pakietu (bez argumentów) – działamy wtedy w tle
        if (Store.LaunchedByStartupTask()) agent = true;
        // start z Windows wyłączony w ustawieniach (w wersji ze Sklepu pilnuje tego sam Windows)
        else if (agent && files.Count == 0 && !Settings.GetBool("StartWithWindows", true)) return 0;

        using var single = new SingleInstance();
        if (!single.IsFirst)
        {
            // program już działa – przekaż mu pliki albo poproś o pokazanie okna
            var lines = files.Count > 0 ? files.Select(f => "ADD\t" + Path.GetFullPath(f)) : agent || wake ? Array.Empty<string>() : new[] { "SHOW" };
            if (lines.Any()) SingleInstance.Send(lines);
            return 0;
        }

        ApplicationConfiguration.Initialize();
        Theme.InitProcess();
        Application.Run(new App(single, showWindow: !(agent || wake) || files.Count > 0, files));
        return 0;
    }
}

/// <summary>Program w tle: ikona przy zegarze, odbiór wydruków i okno główne.</summary>
internal sealed class App : ApplicationContext
{
    public static string InstallLogPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Paker", "PrintToPDF", "install.log");

    /// <summary>Nazwa programu w języku interfejsu (nazwa drukarki to <see cref="Printer.Name"/>).</summary>
    public static string Name => L.AppName;
    public static bool Exiting { get; private set; }
    public static bool HasUnsavedPrintouts => _current?._form.HasUnsaved == true;
    private ReleaseInfo? _pendingUpdate;
    private System.Windows.Forms.Timer? _updateTimer;
    public static Icon Icon { get; } = LoadIcon();
    private static App? _current;

    private MainForm _form;
    private readonly NotifyIcon _tray;
    private readonly SpoolWatcher _watcher;
    private readonly SynchronizationContext _ui;

    public App(SingleInstance single, bool showWindow, List<string> files)
    {
        _current = this;
        _form = new MainForm();
        _ = _form.Handle; // utwórz uchwyt, by Invoke działał zanim okno będzie widoczne
        _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();

        _tray = new NotifyIcon { Icon = Icon, Text = Name, Visible = TrayIcon };
        _tray.BalloonTipClosed += (_, _) => { if (!Exiting) _tray.Visible = TrayIcon; };
        BuildTrayMenu();
        _tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) ShowWindow(); };
        _tray.BalloonTipClicked += (_, _) =>
        {
            if (_pendingUpdate != null) { var u = _pendingUpdate; _pendingUpdate = null; ShowWindow(); UpdateForm.Show(_form, u, manual: false); }
            else if (_lastAutoSaved != null && File.Exists(_lastAutoSaved)) Shell("/select,\"" + _lastAutoSaved + "\"", explorer: true);
            else ShowWindow();
            if (!Exiting) _tray.Visible = TrayIcon;
        };

        CleanOldJobs();

        _watcher = new SpoolWatcher();
        _watcher.Received += (path, name) => _ui.Post(_ => OnPrinted(path, name), null);

        single.Listen(line => _ui.Post(_ =>
        {
            if (line.StartsWith("ADD\t")) { _form.AddFiles(new[] { line[4..] }); ShowWindow(); }
            else if (line == "SHOW") ShowWindow();
        }, null));

        if (files.Count > 0) _form.AddFiles(files);
        // wydruki niezapisane przed zamknięciem programu lub aktualizacją – wracają na listę
        var restored = RestoreJobs();
        if (showWindow || restored > 0) ShowWindow();

        // aktualizacje: pierwsze sprawdzenie po 30 s, potem co 6 godzin (samo sprawdzenie i tak najwyżej raz na dobę)
        _updateTimer = new System.Windows.Forms.Timer { Interval = 30_000 };
        if (!Store.IsPackaged) // w wersji ze Sklepu aktualizuje Microsoft Store
        _updateTimer.Tick += async (_, _) =>
        {
            _updateTimer.Interval = 6 * 3600_000;
            var info = await Updater.CheckInBackgroundAsync();
            if (info == null || Exiting) return;
            if (_form.Visible) UpdateForm.Show(_form, info, manual: false);
            else
            {
                _pendingUpdate = info;
                _lastAutoSaved = null;
                Tip(8000,
                    L.F("Dostępna jest nowa wersja {0}. Kliknij, aby zaktualizować.",
                        "Version {0} is available. Click to update.", info.Version.ToString(3)), ToolTipIcon.Info);
            }
        };
        if (!Store.IsPackaged) _updateTimer.Start();
    }

    /// <summary>Ikona przy zegarze; domyślnie ukryta. Na czas powiadomienia Windows wymaga jej pokazania.</summary>
    public static bool TrayIcon { get => Settings.GetBool("TrayIcon", false); set => Settings.SetBool("TrayIcon", value); }

    private void Tip(int ms, string text, ToolTipIcon icon)
    {
        _tray.Visible = true;
        _tray.ShowBalloonTip(ms, Name, text, icon);
    }

    /// <summary>Zakończenie programu z okna ustawień (bez ikony przy zegarze nie ma innego miejsca).</summary>
    public static void Quit() => _current?._ui.Post(_ => _current.ExitApp(), null);

    private string? _lastAutoSaved;

    private void BuildTrayMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add(L.F("Otwórz {0}", "Open {0}", Name), null, (_, _) => ShowWindow()).Font = new Font(menu.Font, FontStyle.Bold);
        menu.Items.Add(L.T("Ustawienia…", "Settings…"), null, (_, _) => OpenSettings());
        menu.Items.Add(L.T("Ustawienia drukarek Windows", "Windows printer settings"), null, (_, _) => Shell("ms-settings:printers"));
        menu.Items.Add(new ToolStripSeparator());
        if (!Store.IsPackaged)
            menu.Items.Add(L.T("Sprawdź aktualizacje", "Check for updates"), null, async (_, _) => { ShowWindow(); await Updater.CheckManuallyAsync(_form); });
        menu.Items.Add(L.T("Przekaż opinię / sugestię…", "Send feedback / suggestion…"), null, (_, _) => Updater.Open(Updater.FeedbackPage));
        menu.Items.Add(L.T("Strona programu", "Program website"), null, (_, _) => Updater.Open(Updater.ProjectPage));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(L.T("Zakończ", "Exit"), null, (_, _) => ExitApp());
        var old = _tray.ContextMenuStrip;
        _tray.ContextMenuStrip = menu;
        old?.Dispose();
    }

    /// <summary>Nowy wydruk: do okna albo (tryb automatyczny) od razu do folderu.</summary>
    private async void OnPrinted(string path, string name)
    {
        if (Settings.GetBool("AutoSave", false))
        {
            try
            {
                string dir = SettingsForm.AutoSaveFolder;
                Directory.CreateDirectory(dir);
                string dest = SpoolWatcher.Unique(Path.Combine(dir, name + ".pdf"));
                File.Move(path, dest);
                if (Ocr.Enabled) await Task.Run(() => Ocr.MakeSearchable(dest));
                _lastAutoSaved = dest;
                _pendingUpdate = null;
                if (Settings.GetBool("OpenAfterSave", true)) Shell(dest);
                else Tip(4000,
                    L.T("Zapisano: ", "Saved: ") + dest + L.T("\nKliknij, aby pokazać w folderze.", "\nClick to show in folder."), ToolTipIcon.Info);
                return;
            }
            catch (Exception ex)
            {
                Tip(5000,
                    L.T("Nie udało się zapisać automatycznie – wydruk jest w oknie programu. ", "Automatic save failed – the printout is in the program window. ") + ex.Message, ToolTipIcon.Warning);
            }
        }
        _lastAutoSaved = null;
        _form.AddPrintJob(path, name);
        ShowWindow();
    }

    /// <summary>Menu pod kołem zębatym: wygląd, język, ustawienia programu, instrukcja i strona.</summary>
    public static void OpenMenu(Control gear)
    {
        var app = _current; if (app == null) return;
        string lang = Settings.Get("Language", "");
        PakerMenu.Open(gear, L.Lang, (int)Theme.Current, k => { Theme.Current = (Theme.Mode)k; app._form.ApplyTheme(); }, L.Codes.Select(c => (c, L.Names[c])), lang.Length == 0 ? "auto" : lang, ChangeLanguage,
            new (string, string, Action)[]
            {
                ("own", L.T("Ustawienia programu", "Program settings"), OpenSettings),
                ("how", L.T("Jak to działa", "How it works"), () => Updater.Open($"https://pakersoft.com/pomoc/?app=print-to-pdf&lang={L.Lang}&theme={(Theme.IsDark ? "dark" : "light")}")),
                ("web", L.T("Strona programu", "Program website"), () => Updater.Open(Updater.ProjectPage))
            });
    }

    /// <summary>Okno ustawień programu (z menu albo z ikony przy zegarze).</summary>
    public static void OpenSettings()
    {
        var app = _current;
        if (app == null) return;
        if (!app._form.Visible) app.ShowWindow();
        using var f = new SettingsForm();
        if (f.ShowDialog(app._form) != DialogResult.OK) return;
        app._tray.Visible = TrayIcon;
        app._form.ApplyTheme();
        app._form.SyncSettings();
    }

    private static void ChangeLanguage(string code)
    {
        var app = _current; string lang = code == "auto" ? "" : code;
        if (app == null || lang == Settings.Get("Language", "")) return;
        Settings.Set("Language", lang); L.Reload();
        // nowe okno w nowym języku, z tą samą listą dokumentów
        var old = app._form;
        var items = old.ExportItems();
        string name = old.FileNameText;
        var bounds = old.Bounds;
        app._form = new MainForm();
        _ = app._form.Handle;
        app._form.ImportItems(items, name);
        app._form.StartPosition = FormStartPosition.Manual;
        app._form.Bounds = bounds;
        old.Hide();
        old.Dispose();
        app.BuildTrayMenu();
        app.ShowWindow();
    }

    /// <summary>Instalacja/naprawa drukarki z uprawnieniami administratora.</summary>
    public static void InstallPrinterElevated(IWin32Window owner)
    {
        try
        {
            if (Store.IsPackaged) Printer.RunElevated(install: true);
            else
            {
                var p = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, "--install-printer") { UseShellExecute = true, Verb = "runas" });
                p?.WaitForExit();
            }
        }
        catch { return; /* użytkownik odmówił uprawnień */ }
        if (!Printer.IsInstalled())
            MessageBox.Show(owner, L.T("Nie udało się zainstalować drukarki. Szczegóły: ", "Could not install the printer. Details: ") + InstallLogPath,
                Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    /// <summary>Usunięcie drukarki z systemu (wersja ze Sklepu: pakiet MSIX nie usuwa jej sam przy odinstalowaniu programu).</summary>
    public static void RemovePrinterElevated(IWin32Window owner)
    {
        try { Printer.RunElevated(install: false); }
        catch { return; /* użytkownik odmówił uprawnień */ }
        if (Printer.IsInstalled())
            MessageBox.Show(owner, L.T("Nie udało się usunąć drukarki.", "Could not remove the printer."),
                Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void ShowWindow()
    {
        _form.RefreshPrinterBar();
        if (!_form.Visible) _form.Show();
        if (_form.WindowState == FormWindowState.Minimized) _form.WindowState = FormWindowState.Normal;
        // wyciągnij okno na wierzch nawet, gdy aktywny jest inny program (np. Word, z którego drukowano)
        _form.TopMost = true;
        _form.Activate();
        _form.TopMost = false;
        _form.BringToFront();
    }

    public static void ShowHiddenHintOnce()
    {
        if (_current == null || Settings.GetBool("HiddenHintShown", false)) return;
        Settings.SetBool("HiddenHintShown", true);
        _current.Tip(5000, !TrayIcon
            ? L.T("Program działa dalej w tle i czeka na wydruki. Otworzysz go skrótem.",
                "The program keeps running in the background, waiting for printouts. Open it with its shortcut.")
            : L.T("Program działa dalej w tle i czeka na wydruki. Ikona jest przy zegarze.",
                "The program keeps running in the background, waiting for printouts. Its icon is next to the clock."), ToolTipIcon.Info);
    }

    private void ExitApp()
    {
        if (_form.HasUnsaved)
        {
            ShowWindow();
            if (MessageBox.Show(_form, L.T("Na liście są niezapisane wydruki. Zakończyć mimo to? Zostaną utracone.",
                                           "There are unsaved printouts in the list. Exit anyway? They will be lost."),
                    App.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            _form.DiscardAll();
        }
        Exiting = true;
        _updateTimer?.Stop();
        _watcher.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _form.Close();
        ExitThread();
    }

    /// <summary>Zamknięcie przed cichą instalacją aktualizacji – niezapisane wydruki zostają na dysku i wrócą po uruchomieniu.</summary>
    public static void ExitForUpdate()
    {
        Exiting = true;
        if (_current != null) { _current._tray.Visible = false; _current._tray.Dispose(); }
        Environment.Exit(0);
    }

    /// <summary>Przywraca na listę wydruki, które zostały w folderze programu (niezapisane). Zwraca ich liczbę.</summary>
    private int RestoreJobs()
    {
        int n = 0;
        try
        {
            foreach (var f in Directory.EnumerateFiles(SpoolWatcher.JobsDir, "*.pdf").OrderBy(File.GetLastWriteTime))
            {
                _form.AddPrintJob(f, Path.GetFileNameWithoutExtension(f));
                n++;
            }
        }
        catch { }
        return n;
    }

    /// <summary>Usuwa pozostałości wydruków starszych niż 7 dni (np. po wyłączeniu komputera bez zapisu).</summary>
    private static void CleanOldJobs()
    {
        try
        {
            foreach (var f in Directory.EnumerateFiles(SpoolWatcher.JobsDir))
                if (File.GetLastWriteTime(f) < DateTime.Now.AddDays(-7)) try { File.Delete(f); } catch { }
        }
        catch { }
    }

    private static void Shell(string target, bool explorer = false)
    {
        try
        {
            Process.Start(explorer ? new ProcessStartInfo("explorer.exe", target) : new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch { }
    }

    private static Icon LoadIcon()
    {
        try
        {
            using var s = typeof(App).Assembly.GetManifestResourceStream("pakerpdf.ico");
            if (s != null) return new Icon(s);
        }
        catch { }
        return SystemIcons.Application;
    }

    /// <summary>Animowane logo (6 klatek GIF) do nagłówka okna; PictureBox odtwarza GIF samodzielnie.</summary>
    public static Image AnimatedLogo()
    {
        try
        {
            using var s = typeof(App).Assembly.GetManifestResourceStream("pakerpdf-anim.gif");
            if (s != null) { var ms = new MemoryStream(); s.CopyTo(ms); ms.Position = 0; return Image.FromStream(ms); }
        }
        catch { }
        return Logo(128);
    }

    public static Bitmap Logo(int px)
    {
        var bmp = new Bitmap(px, px);
        try
        {
            using var s = typeof(App).Assembly.GetManifestResourceStream("pakerpdf-logo.png");
            using var src = s != null ? Image.FromStream(s) : Icon.ToBitmap();
            using var g = Graphics.FromImage(bmp);
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
            g.DrawImage(src, new Rectangle(0, 0, px, px));
        }
        catch { }
        return bmp;
    }
}

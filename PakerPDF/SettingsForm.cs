namespace PakerPdf;

/// <summary>Ustawienia programu: co robić z wydrukiem, start z Windows, drukarka. Wygląd i język są w menu pod kołem zębatym (PakerMenu).</summary>
internal sealed class SettingsForm : Form
{
    private readonly RadioButton _modeWindow = new(), _modeAuto = new();
    private readonly TextBox _folder = new() { ReadOnly = true };
    private readonly PakerButton _browse = new();
    private readonly CheckBox _openAfter = new(), _startup = new(), _autoUpdate = new(), _ocr = new(), _tray = new();
    private readonly Label _printerState = new();
    private readonly PakerButton _printerBtn = new();

    public SettingsForm()
    {
        Text = L.T("Ustawienia programu", "Program settings");
        Icon = App.Icon;
        Font = new Font("Segoe UI", 9f);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var shell = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Padding = new Padding(14, 10, 14, 12), Dock = DockStyle.Fill };
        Controls.Add(shell);
        var t = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Margin = new Padding(0) };
        shell.Controls.Add(t);
        t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        int row = 0;

        Label Head(string s) => new() { Text = s, AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(0, row == 0 ? 0 : 14, 0, 4) };
        void Full(Control c) { t.Controls.Add(c, 0, row); t.SetColumnSpan(c, 2); row++; }

        // ── po wydrukowaniu ──
        Full(Head(L.T("Po wydrukowaniu", "After printing")));
        _modeWindow.Text = L.T("Pokaż okno – mogę dołożyć kolejne pliki i połączyć je w jeden PDF", "Show the window – I can add more files and combine them into one PDF");
        _modeAuto.Text = L.T("Zapisz od razu do folderu (bez pytania):", "Save straight to a folder (no questions):");
        _modeWindow.AutoSize = _modeAuto.AutoSize = true;
        bool auto = Settings.GetBool("AutoSave", false);
        _modeWindow.Checked = !auto;
        _modeAuto.Checked = auto;
        Full(_modeWindow);
        Full(_modeAuto);

        var folderRow = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Fill, Margin = new Padding(20, 0, 0, 0) };
        folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _folder.Text = AutoSaveFolder;
        _folder.Width = 330;
        _folder.Dock = DockStyle.Fill;
        _folder.Margin = new Padding(0, 4, 6, 0);
        _browse.Text = L.T("Zmień…", "Change…");
        _browse.AutoSize = true;
        _browse.Click += (_, _) =>
        {
            using var d = new FolderBrowserDialog { InitialDirectory = _folder.Text, UseDescriptionForTitle = true,
                Description = L.T("Folder, do którego zapisywać wydruki", "Folder to save printouts to") };
            if (d.ShowDialog(this) == DialogResult.OK) _folder.Text = d.SelectedPath;
        };
        folderRow.Controls.Add(_folder, 0, 0);
        folderRow.Controls.Add(_browse, 1, 0);
        Full(folderRow);
        // ten sam folder podpowiada też okno „Zapisz jako PDF”

        _openAfter.Text = L.T("Otwórz PDF po zapisaniu", "Open the PDF after saving");
        _openAfter.AutoSize = true;
        _openAfter.Checked = Settings.GetBool("OpenAfterSave", true);
        _openAfter.Margin = new Padding(0, 8, 0, 0);
        Full(_openAfter);

        _ocr.Text = L.T("Rozpoznawaj tekst na stronach-obrazach (OCR), żeby PDF dało się edytować i przeszukiwać", "Recognize text on image-only pages (OCR) so the PDF can be edited and searched");
        _ocr.AutoSize = true;
        _ocr.Checked = Ocr.Enabled;
        _ocr.Margin = new Padding(0, 4, 0, 0);
        Full(_ocr);

        // ── system ──
        Full(Head(L.T("System", "System")));
        _startup.Text = L.T("Uruchamiaj razem z Windows (czeka w tle na wydruki)", "Start with Windows (waits for printouts in the background)");
        _startup.AutoSize = true;
        _startup.Checked = Store.IsPackaged ? Store.GetStartupEnabled() : Settings.GetBool("StartWithWindows", true);
        Full(_startup);
        _tray.Text = L.T("Pokazuj ikonę przy zegarze", "Show the icon near the clock");
        _tray.AutoSize = true;
        _tray.Checked = App.TrayIcon;
        Full(_tray);
        var quit = new PakerButton { Text = L.T("Zakończ program", "Exit the program"), AutoSize = true, Margin = new Padding(0, 6, 0, 0) };
        quit.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); App.Quit(); };
        Full(quit);

        var pr = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 6, 0, 0) };
        _printerState.AutoSize = true;
        _printerState.Margin = new Padding(0, 7, 10, 0);
        _printerBtn.AutoSize = true;
        _printerBtn.Click += (_, _) => { App.InstallPrinterElevated(this); RefreshPrinter(); };
        pr.Controls.Add(_printerState);
        pr.Controls.Add(_printerBtn);
        if (Store.IsPackaged) // pakiet MSIX nie usuwa drukarki przy odinstalowaniu – trzeba ją usunąć przed odinstalowaniem
        {
            var rm = new PakerButton { Text = L.T("Usuń drukarkę", "Remove printer"), AutoSize = true };
            rm.Click += (_, _) => { App.RemovePrinterElevated(this); RefreshPrinter(); };
            pr.Controls.Add(rm);
        }
        Full(pr);
        RefreshPrinter();

        // ── aktualizacje (w wersji ze Sklepu robi je Microsoft Store) ──
        if (Store.IsPackaged)
        {
            Full(Head(L.T("Aktualizacje", "Updates")));
            Full(new Label { AutoSize = true, Margin = new Padding(0, 3, 0, 3),
                Text = L.F("Wersja {0}. Aktualizacje instaluje Microsoft Store.", "Version {0}. Updates are installed by Microsoft Store.", Updater.Current.ToString(3)) });
        }
        else {
        Full(Head(L.T("Aktualizacje", "Updates")));
        _autoUpdate.Text = L.T("Sprawdzaj automatycznie, czy jest nowa wersja (raz dziennie)", "Check automatically for a new version (once a day)");
        _autoUpdate.AutoSize = true;
        _autoUpdate.Checked = Updater.AutoCheck;
        Full(_autoUpdate);
        var up = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 6, 0, 0) };
        up.Controls.Add(new Label { AutoSize = true, Margin = new Padding(0, 7, 10, 0),
            Text = L.F("Zainstalowana wersja: {0}", "Installed version: {0}", Updater.Current.ToString(3)) });
        var check = new PakerButton { Text = L.T("Sprawdź teraz", "Check now"), AutoSize = true };
        check.Click += async (_, _) => { check.Enabled = false; await Updater.CheckManuallyAsync(this); check.Enabled = true; };
        up.Controls.Add(check);
        Full(up);
        }

        // ── projekt ──
        Full(Head(L.T("Projekt", "Project")));
        var links = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(0) };
        LinkLabel Link(string text, string url)
        {
            var l = new LinkLabel { Text = text, AutoSize = true, Margin = new Padding(0, 3, 0, 3) };
            l.LinkClicked += (_, _) => Updater.Open(url);
            links.Controls.Add(l);
            return l;
        }
        Link(L.T("Strona programu", "Program website"), Updater.ProjectPage);
        Link(L.T("Przekaż opinię / sugestię albo zgłoś błąd", "Send feedback / a suggestion or report a bug"), Updater.FeedbackPage);
        Link(L.T("Co nowego (wszystkie wersje)", "What's new (all versions)"), $"https://github.com/{Updater.Repo}/releases");
        Link(L.T("Paker – archiwizator ZIP, RAR, 7z (z tej samej rodziny)", "Paker – ZIP, RAR, 7z archiver (same family)"), "https://github.com/jkusa87-art/Paker");
        Full(links);
        Full(new Label { AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 6, 0, 0),
            Text = L.T("Darmowy także dla firm, szkół i urzędów. Licencja GNU GPL v3.", "Free for everyone, including companies, schools and offices. GNU GPL v3 licence.") });

        var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, Margin = new Padding(0, 14, 0, 0) };
        var cancel = new PakerButton { Text = L.T("Anuluj", "Cancel"), DialogResult = DialogResult.Cancel, AutoSize = true, MinimumSize = new Size(90, 0) };
        var ok = new PakerButton { Text = "OK", Primary = true, AutoSize = true, MinimumSize = new Size(90, 0) };
        ok.Click += (_, _) => { if (Save()) { DialogResult = DialogResult.OK; Close(); } };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);
        shell.Controls.Add(buttons);
        AcceptButton = ok;
        CancelButton = cancel;

        Theme.Hook(this);
    }

    public static string AutoSaveFolder
    {
        get
        {
            string d = Settings.Get("AutoSaveFolder", "");
            // dawny domyślny folder (Dokumenty\PDF) zmienia się na Pulpit\Paker\…; zapisane pliki zostają na miejscu
            string old = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "PDF");
            return d.Length > 0 && !d.Equals(old, StringComparison.OrdinalIgnoreCase) ? d : PakerFolder.Standard;
        }
    }

    private void RefreshPrinter()
    {
        bool ok = Printer.IsInstalled();
        _printerState.Text = ok ? L.T("Drukarka „Print to PDF by Paker”: zainstalowana ✓", "“Print to PDF by Paker” printer: installed ✓")
                                : L.T("Drukarka „Print to PDF by Paker”: brak", "“Print to PDF by Paker” printer: missing");
        _printerBtn.Text = ok ? L.T("Napraw drukarkę", "Repair printer") : L.T("Zainstaluj drukarkę", "Install printer");
    }

    private bool Save()
    {
        if (_modeAuto.Checked)
        {
            try { Directory.CreateDirectory(_folder.Text); }
            catch (Exception ex)
            {
                MessageBox.Show(this, L.T("Nie można użyć tego folderu:\n", "This folder can't be used:\n") + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }
        Settings.SetBool("AutoSave", _modeAuto.Checked);
        Settings.Set("AutoSaveFolder", _folder.Text);
        Settings.SetBool("OpenAfterSave", _openAfter.Checked);
        Settings.SetBool("Ocr", _ocr.Checked);
        Settings.SetBool("StartWithWindows", _startup.Checked);
        App.TrayIcon = _tray.Checked;
        if (Store.IsPackaged) Store.SetStartupEnabled(_startup.Checked);
        else Updater.AutoCheck = _autoUpdate.Checked;
        return true;
    }
}

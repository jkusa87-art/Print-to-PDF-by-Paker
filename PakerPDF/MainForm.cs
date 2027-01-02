using System.Diagnostics;
using System.Drawing.Imaging;

namespace PakerPdf;

/// <summary>
/// Okno „Print to PDF by Paker”: lista wydruków i plików, kolejność, zapis jako jeden PDF albo każdy osobno.
/// </summary>
internal sealed class MainForm : Form
{
    public static readonly Color Accent = Color.FromArgb(249, 115, 22);

    private sealed class Item
    {
        public required string Path;
        public required string Name;
        public bool Temp;         // wydruk z kolejki – plik programu, usuwany po zapisaniu
        public int Pages = -1;
    }

    private readonly ListView _list = new();
    private readonly Label _empty = new();
    private readonly TextBox _name = new();
    private readonly CheckBox _open = new();
    private readonly PakerButton _save = new() { Primary = true }, _saveEach = new(), _add = new(), _up = new(), _down = new(), _remove = new(), _clear = new(), _preview = new();
    private readonly Label _status = new();
    private readonly PakerRoundButton _settings = new(36);
    private readonly Panel _printerBar = new();
    private bool _nameEdited;

    public MainForm()
    {
        Text = App.Name;
        Icon = App.Icon;
        SuspendLayout();
        Font = new Font("Segoe UI", 9f);
        AutoScaleDimensions = new SizeF(96F, 96F); // wymiary poniżej są dla 100%; bez tego przy 150% rosły same napisy
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(760, 544);
        MinimumSize = new Size(620, 420);
        KeyPreview = true;
        AllowDrop = true;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(12) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); // zawartość nigdy szersza niż okno
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);

        // ── nagłówek ──
        var head = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 3, Margin = new Padding(0, 0, 0, 10) };
        head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var logo = new PictureBox { Image = App.Logo(128), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(56, 56), Margin = new Padding(0, 0, 10, 0) };
        // animacja (drukarka drukuje) tylko po najechaniu kursorem na ikonę
        var logoStill = logo.Image; Image? logoAnim = null;
        logo.MouseEnter += (_, _) => { logoAnim ??= App.AnimatedLogo(); logo.Image = logoAnim; };
        logo.MouseLeave += (_, _) => logo.Image = logoStill;
        head.Controls.Add(logo, 0, 0);
        head.SetRowSpan(logo, 2);
        head.Controls.Add(new Label { Text = App.Name, AutoSize = true, Font = new Font("Segoe UI", 14f, FontStyle.Bold), Margin = new Padding(0, 4, 0, 0) }, 1, 0);
        head.Controls.Add(new Label
        {
            AutoSize = true, ForeColor = Color.Gray, MaximumSize = new Size(640, 0),
            Text = L.T("drukuje i konwertuje do PDF", "prints and converts to PDF"),
        }, 1, 1);
        // standard Paker: jedna ikona ustawień w prawym górnym rogu, w jednym poziomie z nazwą
        _settings.Margin = new Padding(8, 4, 0, 0); _settings.Anchor = AnchorStyles.Top | AnchorStyles.Right; _settings.Text = _settings.AccessibleName = L.T("Ustawienia", "Settings"); _settings.AccessibleRole = AccessibleRole.PushButton;
        new ToolTip().SetToolTip(_settings, L.T("Ustawienia", "Settings"));
        _settings.Click += (_, _) => App.OpenMenu(_settings);
        head.Controls.Add(_settings, 2, 0); head.SetRowSpan(_settings, 2);
        root.Controls.Add(head, 0, 0);

        // ── pasek „drukarka nie jest zainstalowana” ──
        _printerBar.AutoSize = true; _printerBar.Dock = DockStyle.Top; _printerBar.Padding = new Padding(8); _printerBar.Margin = new Padding(0, 0, 0, 8);
        _printerBar.BackColor = Color.FromArgb(255, 241, 230);
        var pbFlow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
        pbFlow.Controls.Add(new Label { AutoSize = true, ForeColor = Color.FromArgb(154, 52, 18), Margin = new Padding(0, 6, 10, 0),
            Text = L.T("Drukarka „Print to PDF by Paker” nie jest zainstalowana.", "The “Print to PDF by Paker” printer is not installed.") });
        var installBtn = new PakerButton { Text = L.T("Zainstaluj drukarkę", "Install printer"), AutoSize = true };
        installBtn.Click += (_, _) => { App.InstallPrinterElevated(this); RefreshPrinterBar(); };
        pbFlow.Controls.Add(installBtn);
        _printerBar.Controls.Add(pbFlow);
        _printerBar.Visible = false;
        root.Controls.Add(_printerBar, 0, 1);

        // ── lista + przyciski ──
        var mid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = new Padding(0) };
        mid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        mid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var listHost = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0), BackColor = Theme.Surface };
        _list.Dock = DockStyle.Fill;
        _list.View = View.Details;
        _list.FullRowSelect = true;
        _list.HideSelection = false;
        _list.AllowDrop = true;
        _list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        _list.BorderStyle = BorderStyle.FixedSingle;
        _list.Columns.Add("#", 36, HorizontalAlignment.Right);
        _list.Columns.Add(L.T("Dokument", "Document"), 360);
        _list.Columns.Add(L.T("Strony", "Pages"), 60, HorizontalAlignment.Right);
        _list.Columns.Add(L.T("Źródło", "Source"), 140);
        _list.SelectedIndexChanged += (_, _) => UpdateButtons();
        _list.DoubleClick += (_, _) => Preview();
        _list.ItemDrag += (_, _) => _list.DoDragDrop(new DataObject("PakerPdfItems", _list.SelectedIndices.Cast<int>().ToArray()), DragDropEffects.Move);
        _list.DragEnter += OnDragOver;
        _list.DragOver += OnDragOver;
        _list.DragDrop += OnDragDrop;
        _list.Resize += (_, _) => FitColumns();

        _empty.Dock = DockStyle.Fill;
        _empty.TextAlign = ContentAlignment.MiddleCenter;
        _empty.ForeColor = Color.Gray;
        _empty.AllowDrop = true;
        _empty.BackColor = Theme.Surface;
        _empty.Text = L.T("Wydrukuj dokument na drukarce „Print to PDF by Paker”\nalbo przeciągnij tutaj pliki PDF, zdjęcia lub dokumenty.",
                          "Print a document to the “Print to PDF by Paker” printer\nor drag PDF files, pictures or documents here.");
        _empty.DragEnter += OnDragOver;
        _empty.DragOver += OnDragOver;
        _empty.DragDrop += OnDragDrop;
        listHost.Controls.Add(_list);
        listHost.Controls.Add(_empty);
        _empty.BringToFront();
        mid.Controls.Add(listHost, 0, 0);

        var side = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = new Padding(0) };
        Btn(_add, L.T("Dodaj pliki…", "Add files…"), (_, _) => AddFilesDialog());
        Btn(_up, L.T("W górę", "Move up"), (_, _) => MoveSel(-1));
        Btn(_down, L.T("W dół", "Move down"), (_, _) => MoveSel(+1));
        Btn(_preview, L.T("Podgląd", "Preview"), (_, _) => Preview());
        Btn(_remove, L.T("Usuń z listy", "Remove"), (_, _) => RemoveSelected());
        Btn(_clear, L.T("Wyczyść listę", "Clear list"), (_, _) => ClearAll(true));
        foreach (var b in new[] { _add, _up, _down, _preview, _remove, _clear }) side.Controls.Add(b);
        _up.Margin = new Padding(0, 14, 0, 4);
        _remove.Margin = new Padding(0, 14, 0, 4);
        mid.Controls.Add(side, 1, 0);
        root.Controls.Add(mid, 0, 2);

        // ── nazwa pliku i zapis ──
        var bottom = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 4, Margin = new Padding(0, 10, 0, 0) };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bottom.Controls.Add(new Label { Text = L.T("Nazwa pliku:", "File name:"), AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 6, 0) }, 0, 0);
        _name.Dock = DockStyle.Fill;
        _name.Margin = new Padding(0, 4, 10, 0);
        _name.TextChanged += (_, _) => { if (_name.Focused) _nameEdited = true; };
        bottom.Controls.Add(_name, 1, 0);
        _saveEach.Text = L.T("Zapisz każdy osobno…", "Save each separately…");
        _saveEach.AutoSize = true; _saveEach.Padding = new Padding(6, 3, 6, 3); _saveEach.Margin = new Padding(0, 0, 8, 0);
        _saveEach.Click += (_, _) => SaveEach();
        bottom.Controls.Add(_saveEach, 2, 0);
        _save.Text = L.T("Zapisz jako PDF…", "Save as PDF…");
        _save.AutoSize = true; _save.Padding = new Padding(10, 3, 10, 3); _save.Margin = new Padding(0);
        _save.Font = new Font(Font, FontStyle.Bold);
        _save.Click += (_, _) => SaveMerged();
        bottom.Controls.Add(_save, 3, 0);
        _open.Text = L.T("Otwórz PDF po zapisaniu", "Open the PDF after saving");
        _open.AutoSize = true;
        _open.Checked = Settings.GetBool("OpenAfterSave", true);
        _open.CheckedChanged += (_, _) => Settings.SetBool("OpenAfterSave", _open.Checked);
        _open.Margin = new Padding(0, 6, 0, 0);
        bottom.Controls.Add(_open, 1, 1);
        root.Controls.Add(bottom, 0, 3);

        var foot = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 2, Margin = new Padding(0, 6, 0, 0) };
        foot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foot.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _status.AutoSize = true; _status.ForeColor = Color.Gray; _status.Anchor = AnchorStyles.Left; _status.Margin = new Padding(0);
        foot.Controls.Add(_status, 0, 0);
        // instrukcje z ekranami programu, wspólne dla programów Paker
        var how = new LinkLabel { Text = L.T("Jak to działa", "How it works"), AutoSize = true, Anchor = AnchorStyles.Right, Margin = new Padding(8, 0, 0, 0) };
        how.LinkClicked += (_, _) => Updater.Open("https://pakersoft.com/pomoc/?app=print-to-pdf&lang=" + L.Lang);
        foot.Controls.Add(how, 1, 0);
        root.Controls.Add(foot, 0, 4);

        AcceptButton = _save;
        DragEnter += OnDragOver;
        DragOver += OnDragOver;
        DragDrop += OnDragDrop;

        ResumeLayout(false);
        PerformLayout();
        PakerAds.Attach(this, "print-to-pdf"); // baner sam przelicza swój rozmiar, więc dopiero po skalowaniu okna

        Theme.Hook(this);
        Load += (_, _) => { ScaleColumns(); StyleAccent(); RefreshPrinterBar(); UpdateButtons(); FitColumns(); };

        // motyw „systemowy” podąża za zmianą jasny/ciemny w ustawieniach Windows
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnSystemPrefs;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnSystemPrefs;
        base.Dispose(disposing);
    }

    private void OnSystemPrefs(object? sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
    {
        if (e.Category == Microsoft.Win32.UserPreferenceCategory.General && Theme.Current == Theme.Mode.System && IsHandleCreated)
            BeginInvoke(ApplyTheme);
    }

    /// <summary>Przemalowuje okno po zmianie motywu – bez ponownego uruchamiania.</summary>
    public void ApplyTheme()
    {
        Theme.InitProcess();
        Theme.Apply(this);
        StyleAccent();
        _list.Invalidate();
    }

    private void StyleAccent()
    {
        _settings.Picture = PakerFlags.GearIcon(72, Theme.Text); _settings.Invalidate();
        _printerBar.BackColor = Theme.IsDark ? Color.FromArgb(58, 42, 32) : Color.FromArgb(255, 241, 230);
        foreach (Control c in _printerBar.Controls[0].Controls) if (c is Label l) l.ForeColor = Theme.IsDark ? Color.FromArgb(253, 186, 116) : Color.FromArgb(154, 52, 18);
        _empty.BackColor = Theme.Surface;
        _empty.ForeColor = Theme.SubText;
        _empty.Parent!.BackColor = Theme.Surface;
    }

    private void Btn(Button b, string text, EventHandler click)
    {
        b.Text = text;
        b.Width = 150;
        b.Height = 34;
        b.Margin = new Padding(0, 0, 0, 6);
        b.Click += click;
    }

    /// <summary>Kolumny listy nie skalują się same razem z oknem.</summary>
    private void ScaleColumns()
    {
        _list.Columns[0].Width = LogicalToDeviceUnits(36);
        _list.Columns[2].Width = LogicalToDeviceUnits(60);
        _list.Columns[3].Width = LogicalToDeviceUnits(140);
    }

    private void FitColumns()
    {
        if (_list.Columns.Count < 4) return;
        int w = _list.ClientSize.Width - _list.Columns[0].Width - _list.Columns[2].Width - _list.Columns[3].Width - 4;
        if (w > 120) _list.Columns[1].Width = w;
    }

    public void RefreshPrinterBar() => _printerBar.Visible = !Printer.IsInstalled();

    // ───────────────────────── lista ─────────────────────────

    private IEnumerable<Item> Items => _list.Items.Cast<ListViewItem>().Select(i => (Item)i.Tag!);

    /// <summary>Wydruk odebrany z drukarki.</summary>
    public void AddPrintJob(string pdfPath, string name)
    {
        AddItem(new Item { Path = pdfPath, Name = name, Temp = true }, L.T("wydruk", "printout"));
        _status.Text = L.F("Odebrano wydruk: {0}", "Received printout: {0}", name);
    }

    /// <summary>Pliki z dysku (okno „Dodaj”, przeciągnięcie, menu Eksploratora).</summary>
    public void AddFiles(IEnumerable<string> files)
    {
        var sentToPrinter = new List<string>();
        var unsupported = new List<string>();
        foreach (var f0 in files)
        {
            string f;
            try { f = Path.GetFullPath(f0); } catch { continue; }
            if (Directory.Exists(f))
            {
                AddFiles(Directory.EnumerateFiles(f).Where(x => PdfTools.IsPdf(x) || PdfTools.IsImage(x)).OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase));
                continue;
            }
            if (!File.Exists(f)) continue;
            if (PdfTools.IsPdf(f) || PdfTools.IsImage(f))
                AddItem(new Item { Path = f, Name = Path.GetFileNameWithoutExtension(f) }, Path.GetExtension(f).TrimStart('.').ToUpperInvariant());
            else if (Printer.IsInstalled() && Printer.TryPrintTo(f))
                sentToPrinter.Add(Path.GetFileName(f));
            else if (DocConverter.CanConvert(f))
                _ = ConvertAsync(f);
            else
                unsupported.Add(Path.GetFileName(f));
        }
        if (sentToPrinter.Count > 0)
            _status.Text = _sentText = L.F("Wysłano do druku przez skojarzony program: {0} – pojawi się na liście za chwilę.",
                               "Sent to print via its program: {0} – it will appear in the list shortly.", string.Join(", ", sentToPrinter));
        if (unsupported.Count > 0)
            MessageBox.Show(this,
                L.T("Tych plików nie da się dodać, bo żaden program na tym komputerze nie potrafi ich wydrukować:\n\n",
                    "These files can't be added because no program on this computer can print them:\n\n") + string.Join("\n", unsupported.Take(15)),
                Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    /// <summary>Brak programu do tego formatu – konwersja własna (w tle).</summary>
    private async Task ConvertAsync(string file)
    {
        string name = Path.GetFileName(file);
        _status.Text = L.F("Konwertuję: {0}…", "Converting: {0}…", name);
        try
        {
            string pdf = await Task.Run(() => DocConverter.ToPdf(file));
            AddItem(new Item { Path = pdf, Name = Path.GetFileNameWithoutExtension(file), Temp = true },
                    Path.GetExtension(file).TrimStart('.').ToUpperInvariant());
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, L.F("Nie udało się przekonwertować pliku {0}:\n\n", "Could not convert {0}:\n\n", name) + ex.Message,
                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void AddItem(Item it, string source)
    {
        var lvi = new ListViewItem(new[] { "", it.Name, "…", source }) { Tag = it };
        _list.Items.Add(lvi);
        Renumber();
        if (!_nameEdited && _list.Items.Count == 1) _name.Text = it.Name;
        UpdateButtons();
        _ = CountPagesAsync(lvi, it);
    }

    private async Task CountPagesAsync(ListViewItem lvi, Item it)
    {
        int n = await Task.Run(() =>
        {
            if (PdfTools.IsPdf(it.Path)) return PdfTools.PageCount(it.Path);
            try
            {
                using var img = Image.FromFile(it.Path);
                return img.FrameDimensionsList.Contains(FrameDimension.Page.Guid) ? img.GetFrameCount(FrameDimension.Page) : 1;
            }
            catch { return -1; }
        });
        it.Pages = n;
        if (lvi.ListView != null) lvi.SubItems[2].Text = n >= 0 ? n.ToString() : "?";
        UpdateTotals();
    }

    private void Renumber()
    {
        for (int i = 0; i < _list.Items.Count; i++) _list.Items[i].Text = (i + 1).ToString();
    }

    private void UpdateTotals()
    {
        int docs = _list.Items.Count;
        int pages = Items.Where(i => i.Pages > 0).Sum(i => i.Pages);
        if (docs > 0 && _status.Text != _sentText)
            _status.Text = L.Lang == "pl"
                ? $"Na liście: {docs} {Plural(docs, "dokument", "dokumenty", "dokumentów")}, razem {pages} {Plural(pages, "strona", "strony", "stron")}."
                : L.F("Na liście dokumentów: {0}, stron: {1}.", "In the list: {0} document(s), {1} page(s) in total.", docs, pages);
    }

    /// <summary>Ostatni komunikat „Wysłano do druku…” – nie nadpisujemy go licznikiem dokumentów.</summary>
    private string? _sentText;

    private static string Plural(int n, string one, string few, string many)
    {
        if (n == 1) return one;
        int d = n % 10, t = n % 100;
        return d is >= 2 and <= 4 && (t < 12 || t > 14) ? few : many;
    }

    private void UpdateButtons()
    {
        int n = _list.Items.Count, sel = _list.SelectedIndices.Count;
        _empty.Visible = n == 0;
        _save.Enabled = _saveEach.Enabled = _clear.Enabled = n > 0;
        _saveEach.Enabled = n > 1;
        _remove.Enabled = _preview.Enabled = sel > 0;
        _up.Enabled = sel > 0 && _list.SelectedIndices[0] > 0;
        _down.Enabled = sel > 0 && _list.SelectedIndices[sel - 1] < n - 1;
        if (n == 0) { _status.Text = ""; _nameEdited = false; _name.Text = ""; }
        else UpdateTotals();
    }

    private void MoveSel(int dir)
    {
        var idx = _list.SelectedIndices.Cast<int>().OrderBy(i => i).ToList();
        if (idx.Count == 0) return;
        if (dir < 0 && idx[0] == 0) return;
        if (dir > 0 && idx[^1] == _list.Items.Count - 1) return;
        MoveTo(idx, dir < 0 ? idx[0] - 1 : idx[0] + 1);
    }

    /// <summary>Przenosi zaznaczone pozycje tak, by pierwsza z nich trafiła na pozycję <paramref name="target"/>.</summary>
    private void MoveTo(List<int> idx, int target)
    {
        var items = idx.Select(i => _list.Items[i]).ToList();
        _list.BeginUpdate();
        foreach (var it in items) _list.Items.Remove(it);
        target = Math.Clamp(target, 0, _list.Items.Count);
        for (int k = 0; k < items.Count; k++) _list.Items.Insert(target + k, items[k]);
        _list.SelectedIndices.Clear();
        foreach (var it in items) it.Selected = true;
        Renumber();
        _list.EndUpdate();
        items[0].EnsureVisible();
        UpdateButtons();
    }

    private void RemoveSelected()
    {
        foreach (var lvi in _list.SelectedItems.Cast<ListViewItem>().ToList())
        {
            _list.Items.Remove(lvi);
            DeleteIfTemp((Item)lvi.Tag!);
        }
        Renumber();
        UpdateButtons();
    }

    private void ClearAll(bool ask)
    {
        if (_list.Items.Count == 0) return;
        if (ask && Items.Any(i => i.Temp) &&
            MessageBox.Show(this, L.T("Usunąć z listy wszystkie dokumenty? Niezapisane wydruki zostaną utracone.",
                                      "Remove all documents from the list? Unsaved printouts will be lost."),
                Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        foreach (var it in Items.ToList()) DeleteIfTemp(it);
        _list.Items.Clear();
        UpdateButtons();
    }

    private static void DeleteIfTemp(Item it)
    {
        if (!it.Temp) return;
        try { File.Delete(it.Path); } catch { }
    }

    private void Preview()
    {
        if (_list.SelectedItems.Count == 0) return;
        var it = (Item)_list.SelectedItems[0].Tag!;
        try { Process.Start(new ProcessStartInfo(it.Path) { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void AddFilesDialog()
    {
        using var d = new OpenFileDialog
        {
            Multiselect = true,
            Title = L.T("Dodaj pliki", "Add files"),
            Filter = L.T("PDF i obrazy", "PDF and pictures") + "|*.pdf;*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff|"
                   + L.T("Wszystkie pliki (dokumenty zostaną przekonwertowane do PDF)", "All files (documents will be converted to PDF)") + "|*.*",
        };
        if (d.ShowDialog(this) == DialogResult.OK) AddFiles(d.FileNames);
    }

    // ───────────────────────── przeciąganie ─────────────────────────

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetDataPresent("PakerPdfItems") == true) e.Effect = DragDropEffects.Move;
        else if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true) e.Effect = DragDropEffects.Copy;
        else e.Effect = DragDropEffects.None;
    }

    private void OnDragDrop(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData("PakerPdfItems") is int[] idx && idx.Length > 0)
        {
            var pt = _list.PointToClient(new Point(e.X, e.Y));
            var over = _list.GetItemAt(pt.X, pt.Y);
            int target = over?.Index ?? _list.Items.Count - 1;
            var sorted = idx.OrderBy(i => i).ToList();
            if (target > sorted[0]) target = target - sorted.Count + 1; // po wyjęciu elementów indeksy się przesuwają
            MoveTo(sorted, target);
            return;
        }
        if (e.Data?.GetData(DataFormats.FileDrop) is string[] files) AddFiles(files);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_name.Focused) return;
        if (e.KeyCode == Keys.Delete) { RemoveSelected(); e.Handled = true; }
        else if (e.Control && e.KeyCode == Keys.Up) { MoveSel(-1); e.Handled = true; }
        else if (e.Control && e.KeyCode == Keys.Down) { MoveSel(+1); e.Handled = true; }
        else if (e.Control && e.KeyCode == Keys.O) { AddFilesDialog(); e.Handled = true; }
        else if (e.Control && e.KeyCode == Keys.A) { foreach (ListViewItem i in _list.Items) i.Selected = true; e.Handled = true; }
    }

    // ───────────────────────── zapis ─────────────────────────

    private static string _lastDir = "";
    /// <summary>Folder zapisu z ustawień; inny, wybrany przy zapisie, pamiętamy do zamknięcia programu.</summary>
    private static string LastDir
    {
        get
        {
            if (Directory.Exists(_lastDir)) return _lastDir;
            try { return Directory.CreateDirectory(SettingsForm.AutoSaveFolder).FullName; } catch { return PakerFolder.Ready(); }
        }
        set => _lastDir = value;
    }

    private string SafeName()
    {
        string n = _name.Text.Trim();
        if (n.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) n = n[..^4];
        foreach (char c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_');
        return n.Length > 0 ? n : L.T("Dokument", "Document");
    }

    private void SaveMerged()
    {
        if (_list.Items.Count == 0) return;
        using var d = new SaveFileDialog
        {
            Title = L.T("Zapisz jako PDF", "Save as PDF"),
            Filter = "PDF (*.pdf)|*.pdf",
            DefaultExt = "pdf",
            AddExtension = true,
            OverwritePrompt = true,
            InitialDirectory = LastDir,
            FileName = SafeName() + ".pdf",
        };
        if (d.ShowDialog(this) != DialogResult.OK) return;
        LastDir = Path.GetDirectoryName(d.FileName)!;

        var items = Items.ToList();
        if (!RunSave(() => SaveOne(items, d.FileName, Path.GetFileNameWithoutExtension(d.FileName)))) return;

        if (_open.Checked) OpenFile(d.FileName);
        ClearAll(false);
        _status.Text = L.F("Zapisano: {0}", "Saved: {0}", d.FileName);
    }

    private void SaveEach()
    {
        if (_list.Items.Count == 0) return;
        using var d = new FolderBrowserDialog
        {
            Description = L.T("Wybierz folder, do którego zapisać każdy dokument jako osobny PDF", "Choose a folder to save each document as a separate PDF"),
            UseDescriptionForTitle = true,
            InitialDirectory = LastDir,
        };
        if (d.ShowDialog(this) != DialogResult.OK) return;
        LastDir = d.SelectedPath;

        var items = Items.ToList();
        var outputs = new List<string>();
        bool ok = RunSave(() =>
        {
            foreach (var it in items)
            {
                string dest = SpoolWatcher.Unique(Path.Combine(d.SelectedPath, SpoolWatcher.CleanName(it.Name) + ".pdf"));
                SaveOne(new List<Item> { it }, dest, it.Name);
                outputs.Add(dest);
            }
        });
        if (!ok) return;
        if (_open.Checked) OpenFile(d.SelectedPath);
        ClearAll(false);
        _status.Text = L.F("Zapisano {0} plików PDF w folderze {1}", "Saved {0} PDF files to {1}", outputs.Count, d.SelectedPath);
    }

    /// <summary>Zapis w tle z kursorem oczekiwania; błędy pokazuje w okienku.</summary>
    private bool RunSave(Action work)
    {
        UseWaitCursor = true;
        Enabled = false;
        _status.Text = L.T("Zapisywanie…", "Saving…");
        Exception? err = null;
        var t = Task.Run(() => { try { work(); } catch (Exception ex) { err = ex; } });
        while (!t.IsCompleted) { Application.DoEvents(); Thread.Sleep(30); }
        Enabled = true;
        UseWaitCursor = false;
        if (err != null)
        {
            _status.Text = "";
            MessageBox.Show(this, L.T("Nie udało się zapisać PDF:\n\n", "Could not save the PDF:\n\n") + err.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
        return true;
    }

    /// <summary>Jeden PDF z podanych pozycji. Pojedynczy PDF jest po prostu kopiowany (bez zmian w pliku).</summary>
    private static void SaveOne(List<Item> items, string dest, string title)
    {
        SaveOneRaw(items, dest, title);
        // strony-obrazy dostają niewidoczną warstwę tekstu – dzięki temu PDF da się edytować i przeszukiwać
        if (Ocr.Enabled) Ocr.MakeSearchable(dest);
    }

    private static void SaveOneRaw(List<Item> items, string dest, string title)
    {
        if (items.Count == 1 && PdfTools.IsPdf(items[0].Path))
        {
            if (!string.Equals(Path.GetFullPath(items[0].Path), Path.GetFullPath(dest), StringComparison.OrdinalIgnoreCase))
                File.Copy(items[0].Path, dest, true);
            return;
        }

        string tmp = Path.Combine(Path.GetTempPath(), "PakerPDF-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            var inputs = new List<string>();
            foreach (var it in items)
            {
                if (PdfTools.IsPdf(it.Path)) inputs.Add(it.Path);
                else inputs.AddRange(PrepareImage(it.Path, tmp));
            }
            PdfTools.Merge(inputs, dest, title);
        }
        finally { try { Directory.Delete(tmp, true); } catch { } }
    }

    /// <summary>
    /// Obraz → pliki gotowe dla PDF: JPEG bez zmian (bez utraty jakości), resztę zamienia na PNG 8 bitów/kanał.
    /// Wielostronicowy TIFF daje kilka stron.
    /// </summary>
    private static IEnumerable<string> PrepareImage(string path, string tmpDir)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        using var img = Image.FromFile(path);
        if ((ext is ".jpg" or ".jpeg") && img.PixelFormat != (PixelFormat)0x200F /* CMYK */)
            return new[] { path };

        var list = new List<string>();
        int frames = img.FrameDimensionsList.Contains(FrameDimension.Page.Guid) ? img.GetFrameCount(FrameDimension.Page) : 1;
        for (int f = 0; f < frames; f++)
        {
            if (frames > 1) img.SelectActiveFrame(FrameDimension.Page, f);
            using var bmp = new Bitmap(img.Width, img.Height, PixelFormat.Format32bppArgb);
            bmp.SetResolution(img.HorizontalResolution > 0 ? img.HorizontalResolution : 96, img.VerticalResolution > 0 ? img.VerticalResolution : 96);
            using (var g = Graphics.FromImage(bmp)) g.DrawImage(img, 0, 0, img.Width, img.Height);
            string p = Path.Combine(tmpDir, $"{Guid.NewGuid():N}.png");
            bmp.Save(p, ImageFormat.Png);
            list.Add(p);
        }
        return list;
    }

    private static void OpenFile(string path)
    {
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); } catch { }
    }

    // ───────────────────────── drukarka ─────────────────────────

    // ───────────────────────── zamykanie ─────────────────────────

    /// <summary>Zamknięcie okna chowa je – program dalej czeka w tle na wydruki (ikona przy zegarze).</summary>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing && !App.Exiting)
        {
            e.Cancel = true;
            Hide();
            App.ShowHiddenHintOnce();
            return;
        }
        base.OnFormClosing(e);
    }

    public bool HasUnsaved => Items.Any(i => i.Temp);

    /// <summary>Usuwa wszystko z listy bez pytania (wydruki tymczasowe razem z plikami).</summary>
    public void DiscardAll() => ClearAll(false);

    /// <summary>Po zmianie ustawień: zgodność pola „Otwórz po zapisaniu”.</summary>
    public void SyncSettings() => _open.Checked = Settings.GetBool("OpenAfterSave", true);

    /// <summary>Przeniesienie listy do nowego okna (po zmianie języka).</summary>
    public List<(string Path, string Name, bool Temp, string Source)> ExportItems() =>
        _list.Items.Cast<ListViewItem>().Select(l => { var i = (Item)l.Tag!; return (i.Path, i.Name, i.Temp, l.SubItems[3].Text); }).ToList();

    public void ImportItems(List<(string Path, string Name, bool Temp, string Source)> items, string name)
    {
        foreach (var x in items) AddItem(new Item { Path = x.Path, Name = x.Name, Temp = x.Temp }, x.Source);
        if (name.Length > 0) { _name.Text = name; _nameEdited = true; }
    }

    public string FileNameText => _name.Text;
}

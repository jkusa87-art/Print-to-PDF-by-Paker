using System.Diagnostics;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

namespace PakerPdf;

/// <summary>Informacja o wydaniu z GitHub Releases.</summary>
internal sealed record ReleaseInfo(Version Version, string Tag, string Notes, string PageUrl, string? SetupUrl, string? SetupName, long SetupSize, string? Sha256);

/// <summary>
/// Aktualizacje z GitHub Releases (https://github.com/jkusa87-art/Print-to-PDF-by-Paker/releases/latest) –
/// tak samo jak w Pakerze: sprawdzenie raz na dobę, pobranie instalatora, sprawdzenie sumy SHA-256 i cicha instalacja.
/// </summary>
internal static class Updater
{
    public const string Repo = "jkusa87-art/Print-to-PDF-by-Paker";
    public static string ProjectPage => "https://jkusa87-art.github.io/";
    public static string ReleasesPage => $"https://github.com/{Repo}/releases/latest";
    public static string FeedbackPage => $"https://github.com/{Repo}/issues/new/choose";

    public static Version Current { get; } = ParseVersion(Application.ProductVersion) ?? new Version(0, 9, 0);

    private static Version? ParseVersion(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        s = s.Trim().TrimStart('v', 'V').Split('+', '-')[0];
        return Version.TryParse(s, out var v) ? new Version(v.Major, v.Minor, Math.Max(0, v.Build)) : null;
    }

    // ───────── ustawienia ─────────

    public static bool AutoCheck
    {
        get => Settings.GetBool("AutoUpdateCheck", true);
        set => Settings.SetBool("AutoUpdateCheck", value);
    }

    private static DateTime LastCheck
    {
        get => long.TryParse(Settings.Get("LastUpdateCheck", ""), out var t) ? new DateTime(t, DateTimeKind.Utc) : DateTime.MinValue;
        set => Settings.Set("LastUpdateCheck", value.Ticks.ToString());
    }

    private static string SkippedVersion
    {
        get => Settings.Get("SkippedVersion", "");
        set => Settings.Set("SkippedVersion", value);
    }

    public static void Skip(ReleaseInfo info) => SkippedVersion = info.Tag;

    // ───────── sprawdzanie ─────────

    private static HttpClient NewClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        c.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("PakerPDF", Current.ToString()));
        return c;
    }

    /// <summary>Najnowsze wydanie albo null (brak wydań, brak internetu).</summary>
    public static async Task<ReleaseInfo?> GetLatestAsync(CancellationToken ct = default)
    {
        using var c = NewClient();
        c.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        using var resp = await c.GetAsync($"https://api.github.com/repos/{Repo}/releases/latest", ct);
        if (!resp.IsSuccessStatusCode) return null;
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        var root = doc.RootElement;
        var tag = root.GetProperty("tag_name").GetString() ?? "";
        var ver = ParseVersion(tag);
        if (ver == null) return null;
        string? url = null, name = null, sha = null;
        long size = 0;
        if (root.TryGetProperty("assets", out var assets))
        {
            foreach (var a in assets.EnumerateArray())
            {
                var n = a.GetProperty("name").GetString() ?? "";
                if (!n.StartsWith("PakerPDF-Setup", StringComparison.OrdinalIgnoreCase) || !n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;
                name = n;
                url = a.GetProperty("browser_download_url").GetString();
                size = a.TryGetProperty("size", out var sz) ? sz.GetInt64() : 0;
                if (a.TryGetProperty("digest", out var dg) && dg.ValueKind == JsonValueKind.String && dg.GetString() is { } d && d.StartsWith("sha256:")) sha = d[7..];
                break;
            }
        }
        var notes = root.TryGetProperty("body", out var b) && b.ValueKind == JsonValueKind.String ? b.GetString() ?? "" : "";
        var page = root.TryGetProperty("html_url", out var h) ? h.GetString() ?? ReleasesPage : ReleasesPage;
        return new ReleaseInfo(ver, tag, notes, page, url, name, size, sha);
    }

    /// <summary>Sprawdzenie w tle (najwyżej raz na dobę). Zwraca nowe wydanie albo null – bez komunikatów o błędach.</summary>
    public static async Task<ReleaseInfo?> CheckInBackgroundAsync()
    {
        try
        {
            if (Store.IsPackaged || !AutoCheck || DateTime.UtcNow - LastCheck < TimeSpan.FromHours(20)) return null;
            var info = await GetLatestAsync();
            LastCheck = DateTime.UtcNow;
            if (info == null || info.Version <= Current || info.Tag == SkippedVersion) return null;
            return info;
        }
        catch { return null; } // brak internetu itp. – spróbujemy następnym razem
    }

    /// <summary>Ręczne sprawdzenie (Ustawienia → Sprawdź teraz).</summary>
    public static async Task CheckManuallyAsync(IWin32Window owner)
    {
        if (Store.IsPackaged) return; // aktualizuje Microsoft Store
        Cursor.Current = Cursors.WaitCursor;
        try
        {
            var info = await GetLatestAsync();
            LastCheck = DateTime.UtcNow;
            if (info == null)
                MessageBox.Show(owner, L.T("Nie udało się sprawdzić aktualizacji (brak połączenia z internetem?).",
                                           "Could not check for updates (no internet connection?)."), App.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            else if (info.Version <= Current)
                MessageBox.Show(owner, L.T($"Masz najnowszą wersję ({Current.ToString(3)}).", $"You have the latest version ({Current.ToString(3)})."),
                    App.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            else
                UpdateForm.Show(owner, info, manual: true);
        }
        catch (Exception ex)
        {
            MessageBox.Show(owner, L.T("Nie udało się sprawdzić aktualizacji:\n", "Could not check for updates:\n") + ex.Message, App.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally { Cursor.Current = Cursors.Default; }
    }

    /// <summary>Pobiera instalator do folderu tymczasowego, sprawdzając rozmiar i sumę SHA-256.</summary>
    public static async Task<string> DownloadAsync(ReleaseInfo info, IProgress<int> progress, CancellationToken ct)
    {
        var dir = Path.Combine(Path.GetTempPath(), "PakerPDF", "aktualizacja");
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, info.SetupName ?? "PakerPDF-Setup.exe");
        using var c = NewClient();
        c.Timeout = TimeSpan.FromMinutes(30);
        using var resp = await c.GetAsync(info.SetupUrl, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();
        var total = resp.Content.Headers.ContentLength ?? info.SetupSize;
        using (var src = await resp.Content.ReadAsStreamAsync(ct))
        using (var dst = File.Create(file))
        {
            var buf = new byte[1 << 16];
            long done = 0; int n;
            while ((n = await src.ReadAsync(buf, ct)) > 0)
            {
                await dst.WriteAsync(buf.AsMemory(0, n), ct);
                done += n;
                if (total > 0) progress.Report((int)(done * 100 / total));
            }
        }
        if (info.SetupSize > 0 && new FileInfo(file).Length != info.SetupSize)
            throw new IOException(L.T("Pobrany plik ma nieprawidłowy rozmiar – spróbuj ponownie.", "The downloaded file has a wrong size – try again."));
        if (info.Sha256 != null)
        {
            using var fs = File.OpenRead(file);
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(fs, ct));
            if (!hash.Equals(info.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new IOException(L.T("Suma kontrolna pobranego pliku się nie zgadza – plik mógł zostać uszkodzony.",
                                          "The checksum of the downloaded file does not match – the file may be damaged."));
        }
        return file;
    }

    /// <summary>Uruchamia instalator w trybie cichej aktualizacji (pyta tylko o uprawnienia administratora) i zamyka program.</summary>
    public static void RunInstallerAndExit(string setup)
    {
        Process.Start(new ProcessStartInfo(setup, "/S /UPDATE /RUN") { UseShellExecute = true });
        App.ExitForUpdate();
    }

    public static void Open(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
    }
}

/// <summary>Okno „Dostępna nowa wersja”.</summary>
internal sealed class UpdateForm : Form
{
    private readonly ReleaseInfo _info;
    private readonly ProgressBar _bar;
    private readonly Button _update, _later, _skip;
    private readonly Label _status;
    private CancellationTokenSource? _cts;

    private UpdateForm(ReleaseInfo info, bool manual)
    {
        _info = info;
        Text = L.T("Aktualizacja – ", "Update – ") + App.Name;
        Icon = App.Icon;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9f);
        ClientSize = new Size(520, 380);

        var logo = new PictureBox { Image = App.Logo(112), SizeMode = PictureBoxSizeMode.Zoom, Location = new Point(16, 14), Size = new Size(56, 56) };
        var title = new Label
        {
            Text = L.T($"Dostępna jest nowa wersja: {info.Version.ToString(3)}", $"A new version is available: {info.Version.ToString(3)}"),
            Font = new Font("Segoe UI Semibold", 11f), Location = new Point(84, 16), Size = new Size(420, 26),
        };
        var sub = new Label
        {
            Text = L.T($"Masz wersję {Updater.Current.ToString(3)}. Co nowego:", $"You have version {Updater.Current.ToString(3)}. What's new:"),
            Location = new Point(84, 44), Size = new Size(420, 20), ForeColor = Color.Gray,
        };
        var notes = new TextBox
        {
            Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Location = new Point(16, 80), Size = new Size(488, 190),
            Text = string.IsNullOrWhiteSpace(info.Notes) ? L.T("(brak opisu zmian)", "(no release notes)") : PlainNotes(info.Notes),
        };
        var link = new LinkLabel { Text = L.T("Strona wydania na GitHubie", "Release page on GitHub"), Location = new Point(16, 276), AutoSize = true };
        link.LinkClicked += (_, _) => Updater.Open(info.PageUrl);
        _bar = new ProgressBar { Location = new Point(16, 302), Size = new Size(488, 16), Visible = false };
        _status = new Label { Location = new Point(16, 302), Size = new Size(488, 18), ForeColor = Color.Gray };

        bool canInstall = info.SetupUrl != null;
        if (!canInstall) _status.Text = L.T("To wydanie nie zawiera jeszcze instalatora – spróbuj za kilka minut albo pobierz je ze strony.",
                                            "This release has no installer yet – try again in a few minutes or download it from the page.");

        _update = new Button { Text = canInstall ? L.T("Zaktualizuj teraz", "Update now") : L.T("Otwórz stronę pobierania", "Open download page"), Location = new Point(16, 334), Size = new Size(170, 32) };
        _skip = new Button { Text = L.T("Pomiń tę wersję", "Skip this version"), Location = new Point(194, 334), Size = new Size(112, 32), Visible = !manual };
        _later = new Button { Text = L.T("Później", "Later"), Location = new Point(412, 334), Size = new Size(92, 32), DialogResult = DialogResult.Cancel };
        _skip.Click += (_, _) => { Updater.Skip(_info); Close(); };
        _update.Click += async (_, _) =>
        {
            if (!canInstall) { Updater.Open(info.PageUrl); Close(); return; }
            await DownloadAndInstall();
        };

        Controls.AddRange(new Control[] { logo, title, sub, notes, link, _bar, _status, _update, _skip, _later });
        CancelButton = _later;
        AcceptButton = _update;
        Theme.Hook(this);
    }

    /// <summary>Opis wydania bez znaczników Markdown/HTML – czytelny w zwykłym polu tekstowym.</summary>
    private static string PlainNotes(string md)
    {
        var lines = md.Replace("\r\n", "\n").Split('\n')
            .Where(l => !l.TrimStart().StartsWith("<img") && !l.TrimStart().StartsWith("![") && l.Trim() != "---")
            .Select(l => l.TrimStart('#', ' ').Replace("**", "").Replace("*", ""))
            .Select(l => System.Text.RegularExpressions.Regex.Replace(l, @"\[([^\]]+)\]\([^)]+\)", "$1"));
        return string.Join("\r\n", lines).Trim();
    }

    private async Task DownloadAndInstall()
    {
        if (App.HasUnsavedPrintouts &&
            MessageBox.Show(this, L.T("Na liście są niezapisane wydruki. Zostaną przywrócone po aktualizacji. Kontynuować?",
                                      "There are unsaved printouts in the list. They will be restored after the update. Continue?"),
                Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        _update.Enabled = _skip.Enabled = false;
        _later.Text = L.T("Anuluj", "Cancel");
        _status.Visible = false;
        _bar.Visible = true;
        _cts = new CancellationTokenSource();
        var progress = new Progress<int>(p => { _bar.Value = Math.Clamp(p, 0, 100); Text = L.T($"{p}% – Pobieranie aktualizacji", $"{p}% – Downloading update"); });
        try
        {
            var file = await Updater.DownloadAsync(_info, progress, _cts.Token);
            Text = L.T("Instalowanie aktualizacji – ", "Installing update – ") + App.Name;
            Updater.RunInstallerAndExit(file);
        }
        catch (OperationCanceledException) { Close(); }
        catch (System.ComponentModel.Win32Exception) // odmowa uprawnień administratora
        {
            _bar.Visible = false; _status.Visible = true;
            _status.Text = L.T("Aktualizacja przerwana – bez uprawnień administratora nie da się jej zainstalować.", "Update cancelled – administrator rights are needed to install it.");
            _update.Enabled = true; _later.Text = L.T("Później", "Later");
        }
        catch (Exception ex)
        {
            _bar.Visible = false;
            _status.Visible = true;
            _status.ForeColor = Color.Firebrick;
            _status.Text = L.T("Nie udało się pobrać aktualizacji: ", "Could not download the update: ") + ex.Message;
            _update.Enabled = true;
            _later.Text = L.T("Później", "Later");
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _cts?.Cancel();
        base.OnFormClosing(e);
    }

    public static void Show(IWin32Window owner, ReleaseInfo info, bool manual)
    {
        using var f = new UpdateForm(info, manual);
        f.ShowDialog(owner);
    }
}

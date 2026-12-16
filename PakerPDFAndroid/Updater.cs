using System.Text.Json.Nodes;
using Android.App;
using Android.Content;
using Android.OS;
using Android.Provider;
using AndroidX.Core.Content;
using Uri = Android.Net.Uri;

namespace PakerPdf.Droid;

/// <summary>Aktualizacje z GitHub Releases (plik PrintToPDF-Android.apk). Wersja ze Sklepu Play aktualizuje się przez Sklep.</summary>
internal static class Updater
{
    private sealed record Release(Version Version, string Notes, string PageUrl, string? ApkUrl, long Size, string? Sha256);
    private static Release? _latest;
    private static CancellationTokenSource? _cts;

    public const string Repo = "jkusa87-art/Print-to-PDF-by-Paker";

    public static string Current(Context c)
    {
        try { return c.PackageManager?.GetPackageInfo(c.PackageName!, 0)?.VersionName ?? "0.0.0"; } catch { return "0.0.0"; }
    }

    private static Version Parse(string s) =>
        Version.TryParse(s.Trim().TrimStart('v', 'V').Split('-', '+')[0], out var v) ? new Version(v.Major, v.Minor, Math.Max(0, v.Build)) : new Version(0, 0, 0);

    public static bool FromPlayStore(Context c)
    {
        try
        {
            string? installer = Build.VERSION.SdkInt >= BuildVersionCodes.R
                ? c.PackageManager!.GetInstallSourceInfo(c.PackageName!).InstallingPackageName
#pragma warning disable CA1422
                : c.PackageManager!.GetInstallerPackageName(c.PackageName!);
#pragma warning restore CA1422
            return installer == "com.android.vending";
        }
        catch { return false; }
    }

    private static HttpClient Client(Context c, TimeSpan timeout)
    {
        var h = new HttpClient { Timeout = timeout };
        h.DefaultRequestHeaders.UserAgent.ParseAdd("PakerPDF-Android/" + Current(c));
        return h;
    }

    private static async Task<Release?> GetLatest(Context c)
    {
        using var http = Client(c, TimeSpan.FromSeconds(20));
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        using var resp = await http.GetAsync($"https://api.github.com/repos/{Repo}/releases/latest");
        if (!resp.IsSuccessStatusCode) return null;
        var root = JsonNode.Parse(await resp.Content.ReadAsStringAsync())!;
        string? url = null, sha = null; long size = 0;
        var assets = root["assets"]?.AsArray() ?? new JsonArray();
        var apk = assets.FirstOrDefault(a => (string?)a?["name"] == "PrintToPDF-Android.apk")
                  ?? assets.FirstOrDefault(a => ((string?)a?["name"] ?? "").EndsWith(".apk"));
        if (apk != null)
        {
            url = (string?)apk["browser_download_url"];
            size = (long?)apk["size"] ?? 0;
            string? d = (string?)apk["digest"];
            if (d != null && d.StartsWith("sha256:")) sha = d[7..];
        }
        return new Release(Parse((string?)root["tag_name"] ?? ""), (string?)root["body"] ?? "",
            (string?)root["html_url"] ?? $"https://github.com/{Repo}/releases/latest", url, size, sha);
    }

    public static async Task CheckAsync(Context c, Action<JsonObject> send, bool manual)
    {
        try
        {
            if (FromPlayStore(c)) { if (manual) send(new JsonObject { ["event"] = "upToDate", ["version"] = Current(c), ["store"] = true }); return; }
            var prefs = c.GetSharedPreferences("update", FileCreationMode.Private)!;
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (!manual && now - prefs.GetLong("last", 0) < 20 * 3600) return;
            var r = await GetLatest(c);
            prefs.Edit()!.PutLong("last", now)!.Apply();
            if (r == null) { if (manual) send(new JsonObject { ["event"] = "updateFailed" }); return; }
            _latest = r;
            if (r.Version <= Parse(Current(c)))
            {
                if (manual) send(new JsonObject { ["event"] = "upToDate", ["version"] = Current(c) });
                return;
            }
            var notes = string.Join("\n", r.Notes.Replace("\r", "").Split('\n')
                .Where(l => !l.StartsWith("|") && !l.StartsWith("## Szybkie") && !l.Contains("Assets"))).Trim();
            send(new JsonObject
            {
                ["event"] = "update", ["version"] = r.Version.ToString(3), ["current"] = Current(c),
                ["notes"] = notes.Length > 1200 ? notes[..1200] + "…" : notes,
                ["url"] = r.PageUrl, ["canInstall"] = r.ApkUrl != null, ["manual"] = manual,
            });
        }
        catch { if (manual) send(new JsonObject { ["event"] = "updateFailed" }); }
    }

    public static void Cancel() => _cts?.Cancel();

    public static async Task InstallAsync(Activity a, Action<JsonObject> send)
    {
        var r = _latest;
        if (r?.ApkUrl == null) return;
        // Android 8+: użytkownik musi raz pozwolić aplikacji instalować aktualizacje
        if (!a.PackageManager!.CanRequestPackageInstalls())
        {
            send(new JsonObject { ["event"] = "updateNeedsPermission" });
            a.StartActivity(new Intent(Settings.ActionManageUnknownAppSources, Uri.Parse("package:" + a.PackageName)));
            return;
        }
        _cts = new CancellationTokenSource();
        try
        {
            var dir = new Java.IO.File(a.CacheDir, "update");
            dir.Mkdirs();
            var file = new Java.IO.File(dir, "PrintToPDF.apk");
            await Task.Run(async () =>
            {
                using var http = Client(a, TimeSpan.FromMinutes(30));
                using var resp = await http.GetAsync(r.ApkUrl, HttpCompletionOption.ResponseHeadersRead, _cts.Token);
                resp.EnsureSuccessStatusCode();
                long total = resp.Content.Headers.ContentLength ?? r.Size;
                await using var src = await resp.Content.ReadAsStreamAsync(_cts.Token);
                await using var dst = File.Create(file.AbsolutePath);
                var buf = new byte[1 << 16];
                long done = 0; int n, last = -1;
                while ((n = await src.ReadAsync(buf, _cts.Token)) > 0)
                {
                    await dst.WriteAsync(buf.AsMemory(0, n), _cts.Token);
                    done += n;
                    int pct = total > 0 ? (int)(done * 100 / total) : 0;
                    if (pct != last) { last = pct; send(new JsonObject { ["event"] = "updateProgress", ["percent"] = pct }); }
                }
            });
            if (r.Sha256 != null)
            {
                await using var fs = File.OpenRead(file.AbsolutePath);
                if (!Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(fs)).Equals(r.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Suma kontrolna się nie zgadza – plik jest uszkodzony.");
            }
            send(new JsonObject { ["event"] = "updateHandedOff" });
            var uri = FileProvider.GetUriForFile(a, a.PackageName + ".files", file);
            var install = new Intent(Intent.ActionView);
            install.SetDataAndType(uri, "application/vnd.android.package-archive");
            install.AddFlags(ActivityFlags.GrantReadUriPermission | ActivityFlags.NewTask);
            a.StartActivity(install);
        }
        catch (System.OperationCanceledException) { send(new JsonObject { ["event"] = "updateCancelled" }); }
        catch (Exception ex) { send(new JsonObject { ["event"] = "updateError", ["message"] = ex.Message }); }
    }
}

using System.Text.Json;
using System.Text.Json.Nodes;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.OS;
using Android.Print;
using Android.Provider;
using Android.Views;
using Android.Webkit;
using Java.Interop;
using AndroidX.Core.Content;
using Uri = Android.Net.Uri;
using Path = System.IO.Path;

#if !PLAY_STORE
[assembly: UsesPermission(Android.Manifest.Permission.RequestInstallPackages)]
#endif

namespace PakerPdf.Droid;

[IntentFilter(new[] { Intent.ActionMain }, Categories = new[] { Intent.CategoryLeanbackLauncher })] // kafelek na Android TV
[Activity(Name = "io.github.jkusa87art.printtopdf.MainActivity", Label = "@string/app_name", MainLauncher = true, Exported = true,
    LaunchMode = LaunchMode.SingleTask, Theme = "@style/AppTheme",
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout |
                           ConfigChanges.SmallestScreenSize | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden |
                           ConfigChanges.UiMode | ConfigChanges.Density)]
// „Udostępnij” i „Otwórz za pomocą” – dowolny plik do przekonwertowania
[IntentFilter(new[] { Intent.ActionSend, Intent.ActionSendMultiple }, Categories = new[] { Intent.CategoryDefault }, DataMimeType = "*/*")]
[IntentFilter(new[] { Intent.ActionView }, Categories = new[] { Intent.CategoryDefault }, DataScheme = "content",
    DataMimeTypes = new[] { "image/*", "text/*",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        "application/vnd.oasis.opendocument.text", "application/vnd.oasis.opendocument.spreadsheet",
        "application/vnd.oasis.opendocument.presentation", "application/rtf" })]
public class MainActivity : Activity
{
    private const string Origin = "https://appassets.androidplatform.net";
    private const int ReqPick = 1, ReqSave = 2;

    public static MainActivity? Current { get; private set; }

    private WebView _web = null!;
    private bool _ready;
    private Intent? _pendingIntent;
    private readonly Dictionary<string, Func<Stream?>> _docs = new();
    private readonly Dictionary<string, MemoryStream> _blobs = new();
    private readonly HashSet<string> _sent = new();
    private byte[]? _pendingSave;
    private string? _screenshot;
    private IValueCallback? _fileCb;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        Current = this;
        _web = new WebView(this);
        var s = _web.Settings;
        s.JavaScriptEnabled = true;
#if PLAY_STORE
        s.UserAgentString += " PakerPlay"; // baner pokazuje tylko programy ze Sklepu
#endif
        s.DomStorageEnabled = true;
        s.AllowFileAccess = false;
        s.AllowContentAccess = false;
        s.TextZoom = 100;
        _web.SetWebViewClient(new Client(this));
        _web.SetWebChromeClient(new Chrome(this));
        _web.AddJavascriptInterface(new Bridge(this), "PakerHost");
        var frame = new Android.Widget.FrameLayout(this);
        frame.AddView(_web, new ViewGroup.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
        SetContentView(frame);
        SystemUi.ApplyInsets(this, frame);
        if (savedInstanceState == null) _pendingIntent = Intent;
        _web.LoadUrl(Origin + "/web/index.html");
        if (Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu &&
            CheckSelfPermission(Android.Manifest.Permission.PostNotifications) != Permission.Granted)
            RequestPermissions(new[] { Android.Manifest.Permission.PostNotifications }, 1);
    }

    protected override void OnDestroy()
    {
        if (Current == this) Current = null;
        base.OnDestroy();
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        if (intent == null) return;
        if (_ready) HandleIntent(intent); else _pendingIntent = intent;
    }

    protected override void OnResume()
    {
        base.OnResume();
        LoadQueue();
    }

    // ───────── strona ↔ aplikacja ─────────
    private void Send(JsonObject msg)
    {
        string js = "window.PakerPdf && PakerPdf.receive(" + JsonSerializer.Serialize(msg.ToJsonString()) + ")";
        RunOnUiThread(() => _web.EvaluateJavascript(js, null));
    }

    private void Error(string message) => Send(new JsonObject { ["event"] = "error", ["message"] = message });

    private sealed class Bridge : Java.Lang.Object
    {
        private readonly MainActivity _a;
        public Bridge(MainActivity a) => _a = a;

        [JavascriptInterface]
        [Export("postMessage")]
        public void PostMessage(string message) => _a.RunOnUiThread(() => _a.OnMessage(message));
    }

    private void OnMessage(string raw)
    {
        try
        {
            if (JsonNode.Parse(raw) is not JsonObject m) return;
            string id = (string?)m["id"] ?? "", name = (string?)m["name"] ?? "dokument.pdf";
            switch ((string?)m["cmd"])
            {
                case "ready":
                    _ready = true;
                    Send(new JsonObject { ["event"] = "info", ["version"] = Updater.Current(this) });
                    if (_pendingIntent != null) { HandleIntent(_pendingIntent); _pendingIntent = null; }
                    LoadQueue();
#if !PLAY_STORE
                    _ = Updater.CheckAsync(this, Send, manual: false);
#endif
                    break;
                case "chunk":
                    if (!_blobs.TryGetValue(id, out var ms)) _blobs[id] = ms = new MemoryStream();
                    ms.Write(Convert.FromBase64String((string)m["data"]!));
                    break;
                case "save":
                    _pendingSave = Take(id);
                    var create = new Intent(Intent.ActionCreateDocument);
                    create.AddCategory(Intent.CategoryOpenable);
                    create.SetType("application/pdf");
                    create.PutExtra(Intent.ExtraTitle, name);
                    StartActivityForResult(create, ReqSave);
                    break;
                case "share": Hand(Take(id), name, Intent.ActionSend); break;
                case "open": Hand(Take(id), name, Intent.ActionView); break;
                case "print":
                    ((PrintManager?)GetSystemService(PrintService))?.Print(name, new PdfPrintAdapter(name, Take(id)), null);
                    break;
                case "drop": Queue.Delete(this, id); break;
                case "printSettings": StartActivity(new Intent(Android.Provider.Settings.ActionPrintSettings)); break;
                case "link": OpenLink((string)m["url"]!); break;
                case "screenshot": Screenshot(); break;
                case "feedbackMail": FeedbackMail((string?)m["text"] ?? ""); break;
#if PLAY_STORE
                case "checkUpdate": Send(new JsonObject { ["event"] = "upToDate" }); break;
#else
                case "checkUpdate": _ = Updater.CheckAsync(this, Send, manual: true); break;
                case "updateInstall": _ = Updater.InstallAsync(this, Send); break;
#endif
            }
        }
        catch (Exception ex) { Error(ex.Message); }
    }

    private byte[] Take(string id)
    {
        if (!_blobs.Remove(id, out var ms)) throw new InvalidOperationException("Brak danych pliku");
        return ms.ToArray();
    }

    // ───────── pliki przychodzące ─────────
    public void LoadQueue()
    {
        if (!_ready) return;
        var files = new JsonArray();
        foreach (var (id, path, name) in Queue.List(this))
        {
            if (!_sent.Add(id)) continue;
            files.Add(Doc(() => File.OpenRead(path), name + ".pdf", "application/pdf", id));
        }
        if (files.Count == 0) return;
        ((NotificationManager?)GetSystemService(NotificationService))?.Cancel(1);
        Send(new JsonObject { ["event"] = "files", ["files"] = files });
    }

    private JsonObject Doc(Func<Stream?> open, string name, string? type, string? queueId = null)
    {
        string key = Guid.NewGuid().ToString("N");
        _docs[key] = open;
        var o = new JsonObject { ["name"] = name, ["type"] = type ?? "", ["url"] = Origin + "/__doc/" + key };
        if (queueId != null) o["queueId"] = queueId;
        return o;
    }

    private void AddUris(IEnumerable<Uri> uris)
    {
        var files = new JsonArray();
        foreach (var uri in uris)
        {
            string name = DisplayName(uri);
            string? type = ContentResolver!.GetType(uri);
            string ext = Path.GetExtension(name).ToLowerInvariant();
            if (ext is ".heic" or ".heif" || type is "image/heic" or "image/heif")
                files.Add(Doc(() => HeicToJpeg(uri), Path.ChangeExtension(name, ".jpg"), "image/jpeg"));
            else
                files.Add(Doc(() => ContentResolver!.OpenInputStream(uri), name, type));
        }
        if (files.Count > 0) Send(new JsonObject { ["event"] = "files", ["files"] = files });
    }

    /// <summary>Zdjęć HEIC przeglądarka nie czyta – zamienia je system.</summary>
    private Stream? HeicToJpeg(Uri uri)
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.P) return null;
        using var bmp = ImageDecoder.DecodeBitmap(ImageDecoder.CreateSource(ContentResolver!, uri), new Software());
        var ms = new MemoryStream();
        bmp.Compress(Bitmap.CompressFormat.Jpeg!, 92, ms);
        ms.Position = 0;
        return ms;
    }

    private sealed class Software : Java.Lang.Object, ImageDecoder.IOnHeaderDecodedListener
    {
        public void OnHeaderDecoded(ImageDecoder decoder, ImageDecoder.ImageInfo info, ImageDecoder.Source source) =>
            decoder.Allocator = ImageDecoderAllocator.Software;
    }

    private void HandleIntent(Intent intent)
    {
        var uris = new List<Uri>();
#pragma warning disable CA1422
        if (intent.Action == Intent.ActionView) { if (intent.Data != null) uris.Add(intent.Data); }
        else if (intent.Action == Intent.ActionSend)
        {
            if (intent.GetParcelableExtra(Intent.ExtraStream) is Uri u) uris.Add(u);
        }
        else if (intent.Action == Intent.ActionSendMultiple)
        {
            var list = intent.GetParcelableArrayListExtra(Intent.ExtraStream);
            if (list != null) foreach (var o in list) if (o is Uri u) uris.Add(u);
        }
#pragma warning restore CA1422
        // tylko udostępnione treści – nigdy ścieżki file:// (mogłyby wskazać prywatne pliki programu)
        AddUris(uris.Where(u => u.Scheme == "content"));
    }

    private sealed class Chrome : WebChromeClient
    {
        private readonly MainActivity _a;
        public Chrome(MainActivity a) => _a = a;
        public override bool OnShowFileChooser(Android.Webkit.WebView? view, IValueCallback? callback, FileChooserParams? p)
        {
            _a._fileCb?.OnReceiveValue(null);
            _a._fileCb = callback;
            var i = new Intent(Intent.ActionOpenDocument);
            i.AddCategory(Intent.CategoryOpenable);
            i.SetType("*/*");
            i.PutExtra(Intent.ExtraAllowMultiple, true);
            _a.StartActivityForResult(i, ReqPick);
            return true;
        }
    }

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode == ReqPick)
        {
            // pliki idą przez most (nazwy i HEIC obsługuje aplikacja), polu na stronie nic nie oddajemy
            _fileCb?.OnReceiveValue(null);
            _fileCb = null;
            if (resultCode != Result.Ok || data == null) return;
            var uris = new List<Uri>();
            if (data.ClipData != null)
                for (int i = 0; i < data.ClipData.ItemCount; i++) { var u = data.ClipData.GetItemAt(i)?.Uri; if (u != null) uris.Add(u); }
            else if (data.Data != null) uris.Add(data.Data);
            AddUris(uris);
        }
        else if (requestCode == ReqSave)
        {
            var uri = data?.Data;
            if (resultCode == Result.Ok && uri != null && _pendingSave != null)
            {
                try
                {
                    using (var os = ContentResolver!.OpenOutputStream(uri, "wt") ?? throw new IOException("Nie można zapisać pliku"))
                        os.Write(_pendingSave);
                    Send(new JsonObject { ["event"] = "saved", ["name"] = DisplayName(uri) });
                }
                catch (Exception ex) { Error(ex.Message); }
            }
            _pendingSave = null;
        }
    }

    private string DisplayName(Uri uri)
    {
        try
        {
            using var c = ContentResolver!.Query(uri, new[] { IOpenableColumns.DisplayName }, null, null, null);
            if (c != null && c.MoveToFirst() && c.GetString(0) is { Length: > 0 } n) return n;
        }
        catch { }
        return uri.LastPathSegment?.Split('/').Last() ?? "plik";
    }

    // ───────── wynik: udostępnij / otwórz ─────────
    private Uri Cached(string name, byte[] data)
    {
        var dir = Path.Combine(CacheDir!.AbsolutePath, "share");
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, Path.GetFileName(name));
        File.WriteAllBytes(file, data);
        return FileProvider.GetUriForFile(this, PackageName + ".files", new Java.IO.File(file))!;
    }

    private void Hand(byte[] data, string name, string action)
    {
        var uri = Cached(name, data);
        var i = new Intent(action);
        if (action == Intent.ActionSend) { i.SetType("application/pdf"); i.PutExtra(Intent.ExtraStream, uri); }
        else i.SetDataAndType(uri, "application/pdf");
        i.AddFlags(ActivityFlags.GrantReadUriPermission);
        StartActivity(Intent.CreateChooser(i, name));
    }

    // ───────── uwagi ─────────
    private void Screenshot()
    {
        using var bmp = Bitmap.CreateBitmap(Math.Max(1, _web.Width), Math.Max(1, _web.Height), Bitmap.Config.Argb8888!)!;
        using var canvas = new Canvas(bmp);
        canvas.Translate(-_web.ScrollX, -_web.ScrollY);
        _web.Draw(canvas);
        var ms = new MemoryStream();
        bmp.Compress(Bitmap.CompressFormat.Png!, 100, ms);
        _screenshot = "zrzut-ekranu.png";
        Cached(_screenshot, ms.ToArray());
    }

    private void FeedbackMail(string text)
    {
        var i = new Intent(Intent.ActionSend);
        i.SetType("image/png");
        i.PutExtra(Intent.ExtraEmail, new[] { "pakersoft@gmail.com" });
        i.PutExtra(Intent.ExtraSubject, "[Uwagi] Print to PDF by Paker (Android " + Updater.Current(this) + ")");
        i.PutExtra(Intent.ExtraText, text + "\n\n" + Build.Manufacturer + " " + Build.Model + ", Android " + Build.VERSION.Release);
        if (_screenshot != null)
        {
            var file = new Java.IO.File(Path.Combine(CacheDir!.AbsolutePath, "share", _screenshot));
            i.PutExtra(Intent.ExtraStream, FileProvider.GetUriForFile(this, PackageName + ".files", file));
            i.AddFlags(ActivityFlags.GrantReadUriPermission);
        }
        i.SetPackage("com.google.android.gm");
        try { StartActivity(i); }
        catch { i.SetPackage(null); StartActivity(Intent.CreateChooser(i, "E-mail")); }
    }

    private void OpenLink(string url)
    {
        if (!url.StartsWith("https://")) return;
        try { StartActivity(new Intent(Intent.ActionView, Uri.Parse(url))); } catch { }
    }

    // ───────── podawanie plików stronie ─────────
    private sealed class Client : WebViewClient
    {
        private readonly MainActivity _a;
        public Client(MainActivity a) => _a = a;

        public override WebResourceResponse? ShouldInterceptRequest(WebView? view, IWebResourceRequest? request)
        {
            var url = request?.Url;
            if (url == null || url.Host != "appassets.androidplatform.net") return null;
            string path = url.Path ?? "/";
            try
            {
                if (path.StartsWith("/__doc/") && _a._docs.TryGetValue(path[7..], out var open))
                    return new WebResourceResponse("application/octet-stream", null, open() ?? Stream.Null);
                if (path.StartsWith("/web/") && !path.Contains(".."))
                {
                    string asset = Uri.Decode(path[1..])!;
                    string mime = Mime(asset);
                    return new WebResourceResponse(mime, mime.StartsWith("text") ? "utf-8" : null, _a.Assets!.Open(asset));
                }
            }
            catch { }
            return new WebResourceResponse("text/plain", "utf-8", 404, "Not Found", null, new MemoryStream());
        }

        public override bool ShouldOverrideUrlLoading(WebView? view, IWebResourceRequest? request)
        {
            var url = request?.Url?.ToString();
            if (url == null || url.StartsWith(Origin)) return false;
            if (request!.IsForMainFrame == false && url.StartsWith("https://pakersoft.com/")) return false; // instrukcja w ramce
            _a.OpenLink(url);
            return true;
        }

        private static string Mime(string p) => Path.GetExtension(p).ToLowerInvariant() switch
        {
            ".html" => "text/html",
            ".js" => "text/javascript",
            ".css" => "text/css",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "application/octet-stream",
        };
    }
}

/// <summary>Drukowanie gotowego pliku PDF przez system Android.</summary>
internal sealed class PdfPrintAdapter : PrintDocumentAdapter
{
    private readonly string _name;
    private readonly byte[] _data;
    public PdfPrintAdapter(string name, byte[] data) { _name = name; _data = data; }

    public override void OnLayout(PrintAttributes? oldAttributes, PrintAttributes? newAttributes, CancellationSignal? cancellationSignal,
        LayoutResultCallback? callback, Bundle? extras)
    {
        if (cancellationSignal?.IsCanceled == true) { callback?.OnLayoutCancelled(); return; }
        callback?.OnLayoutFinished(new PrintDocumentInfo.Builder(_name).SetContentType(PrintContentType.Document).Build(), true);
    }

    public override void OnWrite(PageRange[]? pages, ParcelFileDescriptor? destination, CancellationSignal? cancellationSignal,
        WriteResultCallback? callback)
    {
        try
        {
            using var os = new Java.IO.FileOutputStream(destination!.FileDescriptor);
            os.Write(_data);
            callback?.OnWriteFinished(new[] { PageRange.AllPages! });
        }
        catch (Exception ex) { callback?.OnWriteFailed(ex.Message); }
    }
}

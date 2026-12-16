using System.Diagnostics;
using System.Text;

namespace PakerPdf;

/// <summary>
/// Konwersja do PDF bez programu otwierającego dany format (np. brak Worda czy Excela):
/// te same parsery co w aplikacji na Androida (web/office.js, mammoth) + wbudowana w Windows przeglądarka Edge
/// uruchomiona w tle z zapisem do PDF. Układ jest uproszczony: tekst, tabele i obrazy.
/// </summary>
internal static class DocConverter
{
    private static readonly string[] Extensions =
        { ".docx", ".xlsx", ".xlsm", ".pptx", ".ppsx", ".odt", ".ods", ".odp", ".rtf", ".txt", ".csv", ".log", ".md", ".html", ".htm", ".svg", ".webp", ".avif" };

    public static bool CanConvert(string file) =>
        Extensions.Contains(Path.GetExtension(file).ToLowerInvariant()) && Edge() != null;

    private static string? Edge()
    {
        foreach (var root in new[] { Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles })
        {
            var p = Path.Combine(Environment.GetFolderPath(root), "Microsoft", "Edge", "Application", "msedge.exe");
            if (File.Exists(p)) return p;
        }
        return null;
    }

    private static string Resource(string name)
    {
        using var r = new StreamReader(typeof(DocConverter).Assembly.GetManifestResourceStream(name)!);
        return r.ReadToEnd();
    }

    /// <summary>Zwraca ścieżkę tymczasowego pliku PDF.</summary>
    public static string ToPdf(string file)
    {
        string dir = Path.Combine(Path.GetTempPath(), "PakerPDF-conv", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string html = Path.Combine(dir, "doc.html"), pdf = Path.Combine(dir, "doc.pdf");
        File.WriteAllText(html, Page(file), Encoding.UTF8);

        var psi = new ProcessStartInfo(Edge()!) { UseShellExecute = false, CreateNoWindow = true };
        foreach (var a in new[] { "--headless=new", "--disable-gpu", "--no-first-run", "--disable-extensions", "--no-pdf-header-footer",
                     "--user-data-dir=" + Path.Combine(dir, "profile"), "--virtual-time-budget=20000",
                     "--print-to-pdf=" + pdf, new Uri(html).AbsoluteUri })
            psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        if (!p.WaitForExit(60000)) { p.Kill(true); throw new IOException("Edge: timeout"); }
        if (!File.Exists(pdf)) throw new IOException("Edge: " + p.ExitCode);
        try { File.Delete(html); } catch { }
        return pdf;
    }

    private static string Page(string file)
    {
        string name = Path.GetFileName(file), ext = Path.GetExtension(file).ToLowerInvariant();
        byte[] data = File.ReadAllBytes(file);
        // Dokument nie może nic pobrać z sieci ani uruchomić własnych skryptów (CSP z jednorazowym znacznikiem).
        string nonce = Guid.NewGuid().ToString("N");
        var sb = new StringBuilder("<!DOCTYPE html><html><head><meta charset=\"utf-8\">");
        sb.Append($"<meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; script-src 'nonce-{nonce}'; style-src 'unsafe-inline'; img-src data:\">");
        sb.Append("<style>@page{size:A4;margin:16mm}body{font:11pt 'Segoe UI',Arial,sans-serif;margin:0}img{max-width:100%}" +
                  "table{border-collapse:collapse;margin-bottom:8px}td,th{border:1px solid #bbb;padding:2px 5px;vertical-align:top;font-size:9pt}" +
                  "section{break-before:page}section:first-of-type{break-before:auto}pre{white-space:pre-wrap;font:9.5pt Consolas,monospace}</style></head><body>");
        if (ext is ".txt" or ".csv" or ".log" or ".md")
            sb.Append("<pre>").Append(System.Net.WebUtility.HtmlEncode(Text(data))).Append("</pre>");
        else if (ext is ".html" or ".htm")
            sb.Append(Text(data));
        else if (ext is ".svg" or ".webp" or ".avif")
            sb.Append($"<img src=\"data:image/{(ext == ".svg" ? "svg+xml" : ext[1..])};base64,{Convert.ToBase64String(data)}\">");
        else
        {
            if (ext == ".docx") sb.Append($"<script nonce=\"{nonce}\">").Append(Resource("mammoth.js")).Append("</script>");
            sb.Append($"<script nonce=\"{nonce}\">").Append(Resource("office.js").Replace("export ", ""));
            sb.Append($"\nconst buf=Uint8Array.from(atob('{Convert.ToBase64String(data)}'),c=>c.charCodeAt(0)).buffer;");
            sb.Append(ext == ".docx"
                ? "mammoth.convertToHtml({arrayBuffer:buf}).then(r=>document.body.innerHTML=r.value);"
                : $"officeToHtml('x{ext}',buf).then(h=>document.body.innerHTML=h);");
            sb.Append("</script>");
        }
        return sb.Append("</body></html>").ToString();
    }

    private static string Text(byte[] data)
    {
        try { return new UTF8Encoding(false, true).GetString(data).TrimStart('﻿'); }
        catch
        {
            if (data.Length > 1 && data[0] == 0xFF && data[1] == 0xFE) return Encoding.Unicode.GetString(data, 2, data.Length - 2);
            // starsze pliki w kodowaniu Windows (np. 1250)
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.ANSICodePage).GetString(data);
        }
    }
}

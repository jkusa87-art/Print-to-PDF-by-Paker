using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.Content;
using PdfSharp.Pdf.Content.Objects;
using PdfSharp.Pdf.IO;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage;
using Windows.Storage.Streams;

namespace PakerPdf;

/// <summary>
/// Strony PDF zapisane jako obrazy (skany, część wydruków) nie mają tekstu, więc nie da się ich edytować
/// ani przeszukiwać. Ten moduł rozpoznaje tekst (wbudowany w Windows silnik OCR – bez internetu i bez
/// dodatkowych programów) i dokłada go do strony jako niewidoczną warstwę tekstową. Wygląd strony się nie zmienia.
/// Strony, które już mają prawdziwy tekst, zostają nietknięte.
/// </summary>
internal static class Ocr
{
    public static bool Enabled => Settings.GetBool("Ocr", true);

    private static string LogFile => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Paker", "PrintToPDF", "ocr.log");

    private static void Log(string s)
    {
        try { Directory.CreateDirectory(Path.GetDirectoryName(LogFile)!); File.AppendAllText(LogFile, DateTime.Now.ToString("s") + " " + s + Environment.NewLine); }
        catch { }
    }

    /// <summary>Dokłada warstwę tekstową do stron bez tekstu. Zwraca liczbę stron, które ją dostały (0 – nic nie zmieniono).</summary>
    public static int MakeSearchable(string pdfPath)
    {
        try { return Task.Run(() => MakeSearchableAsync(pdfPath)).GetAwaiter().GetResult(); }
        catch (Exception ex) { Log(pdfPath + ": " + ex.Message); return 0; }
    }

    private static async Task<int> MakeSearchableAsync(string pdfPath)
    {
        PdfDocument doc;
        try { doc = PdfReader.Open(pdfPath, PdfDocumentOpenMode.Modify); }
        catch { return 0; } // zaszyfrowany albo uszkodzony – zostawiamy w spokoju

        string? copy = null, tmp = null;
        try
        {
            var todo = new List<int>();
            for (int i = 0; i < doc.PageCount; i++)
                if (doc.Pages[i].Rotate == 0 && !HasText(doc.Pages[i])) todo.Add(i);
            if (todo.Count == 0) return 0;

            var engine = OcrEngine.TryCreateFromUserProfileLanguages()
                         ?? OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("pl"))
                         ?? OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("en-US"));
            if (engine == null) { Log("Brak pakietu językowego OCR w Windows."); return 0; }

            // renderer Windows czyta plik z dysku – dajemy mu kopię, żeby nie kolidować z oryginałem
            copy = Path.Combine(Path.GetTempPath(), "PakerPDF-ocr-" + Guid.NewGuid().ToString("N") + ".pdf");
            File.Copy(pdfPath, copy, true);
            var winDoc = await Windows.Data.Pdf.PdfDocument.LoadFromFileAsync(await StorageFile.GetFileFromPathAsync(copy));

            int done = 0;
            foreach (int idx in todo)
            {
                try
                {
                    if (await RecognizeAsync(engine, winDoc, (uint)idx) is { } r && AddTextLayer(doc.Pages[idx], r.res, r.pxW)) done++;
                }
                catch (Exception ex) { Log($"{pdfPath} s.{idx + 1}: {ex.Message}"); }
            }
            if (done == 0) return 0;

            tmp = pdfPath + ".paker-ocr";
            doc.Save(tmp);
            doc.Dispose();
            doc = null!;
            File.Move(tmp, pdfPath, true);
            tmp = null;
            return done;
        }
        finally
        {
            try { doc?.Dispose(); } catch { }
            if (copy != null) try { File.Delete(copy); } catch { }
            if (tmp != null) try { File.Delete(tmp); } catch { }
        }
    }

    private static async Task<(OcrResult res, int pxW)?> RecognizeAsync(OcrEngine engine, Windows.Data.Pdf.PdfDocument winDoc, uint index)
    {
        using var page = winDoc.GetPage(index);
        double w = page.Size.Width, h = page.Size.Height;
        // ok. 240 dpi, ale nie więcej, niż przyjmuje silnik OCR
        double f = Math.Min(2.5, Math.Min(OcrEngine.MaxImageDimension, 3000) / Math.Max(w, h));
        using var stream = new InMemoryRandomAccessStream();
        await page.RenderToStreamAsync(stream, new Windows.Data.Pdf.PdfPageRenderOptions { DestinationWidth = (uint)Math.Round(w * f) });
        var decoder = await BitmapDecoder.CreateAsync(stream);
        using var bmp = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
        var res = await engine.RecognizeAsync(bmp);
        return res.Lines.Count == 0 ? null : (res, bmp.PixelWidth);
    }

    /// <summary>Niewidoczny tekst (w pełni przezroczysty) w miejscach, gdzie OCR znalazł słowa.</summary>
    private static bool AddTextLayer(PdfPage page, OcrResult res, int pxW)
    {
        double k = page.Width.Point / pxW; // punkty na piksel obrazu
        var brush = new XSolidBrush(XColor.FromArgb(0, 0, 0, 0));
        using var g = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append, XPageDirection.Downwards);
        bool any = false;
        foreach (var line in res.Lines)
            foreach (var word in line.Words)
            {
                var r = word.BoundingRect;
                if (string.IsNullOrWhiteSpace(word.Text) || r.Width <= 0 || r.Height <= 0) continue;
                double size = Math.Clamp(Math.Round(r.Height * k * 0.8 * 2) / 2, 4, 96);
                var font = new XFont("Arial", size, XFontStyleEx.Regular);
                double natural = g.MeasureString(word.Text, font).Width;
                if (natural <= 0) continue;
                double sx = Math.Clamp(r.Width * k / natural, 0.2, 5);
                var st = g.Save();
                g.TranslateTransform(r.X * k, (r.Y + r.Height * 0.8) * k);
                g.ScaleTransform(sx, 1);
                g.DrawString(word.Text, font, brush, 0, 0, XStringFormats.BaseLineLeft);
                g.Restore(st);
                any = true;
            }
        return any;
    }

    /// <summary>Czy strona ma prawdziwy tekst (operatory Tj/TJ w treści). Przy wątpliwościach zakłada, że ma – żeby nie dublować tekstu.</summary>
    private static bool HasText(PdfPage page)
    {
        try { return ContainsText(ContentReader.ReadContent(page)); }
        catch { return true; }
    }

    private static bool ContainsText(CSequence seq)
    {
        foreach (var o in seq)
        {
            if (o is COperator op && op.OpCode.Name is "Tj" or "TJ" or "'" or "\"") return true;
            if (o is CSequence inner && ContainsText(inner)) return true;
        }
        return false;
    }
}

using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace PakerPdf;

/// <summary>Łączenie PDF-ów i obrazów w jeden dokument (PDFsharp, licencja MIT).</summary>
internal static class PdfTools
{
    /// <summary>Rozszerzenia obrazów, które program zamienia na strony PDF.</summary>
    public static readonly string[] ImageExt = { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff" };

    public static bool IsPdf(string path) => Path.GetExtension(path).Equals(".pdf", StringComparison.OrdinalIgnoreCase);
    public static bool IsImage(string path) => ImageExt.Contains(Path.GetExtension(path).ToLowerInvariant());

    /// <summary>Liczba stron PDF-a (albo -1, gdy pliku nie da się odczytać, np. jest zaszyfrowany).</summary>
    public static int PageCount(string pdf)
    {
        try
        {
            using var d = PdfReader.Open(pdf, PdfDocumentOpenMode.Import);
            return d.PageCount;
        }
        catch { return -1; }
    }

    /// <summary>
    /// Łączy pliki w podanej kolejności w jeden PDF.
    /// Każdy element to PDF albo gotowy obraz (JPEG/PNG – inne formaty zamienia wcześniej warstwa okna).
    /// </summary>
    public static void Merge(IReadOnlyList<string> inputs, string output, string? title = null, IProgress<int>? progress = null)
    {
        using var outDoc = new PdfDocument();
        outDoc.Info.Creator = "Print to PDF by Paker";
        if (!string.IsNullOrWhiteSpace(title)) outDoc.Info.Title = title;

        for (int i = 0; i < inputs.Count; i++)
        {
            string f = inputs[i];
            if (IsPdf(f))
            {
                using var src = PdfReader.Open(f, PdfDocumentOpenMode.Import);
                foreach (var p in src.Pages) outDoc.AddPage(p);
            }
            else
            {
                AddImagePage(outDoc, f);
            }
            progress?.Report((i + 1) * 100 / inputs.Count);
        }

        if (outDoc.PageCount == 0) throw new InvalidOperationException("Brak stron do zapisania.");

        // zapis przez plik tymczasowy – przerwany zapis nie niszczy istniejącego pliku
        string tmp = output + ".paker-tmp";
        outDoc.Save(tmp);
        if (File.Exists(output)) File.Delete(output);
        File.Move(tmp, output);
    }

    /// <summary>Strona A4 (pionowa lub pozioma, zależnie od obrazu) z obrazem wyśrodkowanym i dopasowanym, margines 1 cm.</summary>
    private static void AddImagePage(PdfDocument doc, string imagePath)
    {
        using var img = XImage.FromFile(imagePath);
        double iw = img.PointWidth, ih = img.PointHeight;
        bool landscape = iw > ih;

        var page = doc.AddPage();
        const double a4w = 595.28, a4h = 841.89, margin = 28.35;
        page.Width = XUnit.FromPoint(landscape ? a4h : a4w);
        page.Height = XUnit.FromPoint(landscape ? a4w : a4h);

        double pw = page.Width.Point - 2 * margin, ph = page.Height.Point - 2 * margin;
        double scale = Math.Min(pw / iw, ph / ih);
        if (scale > 1) scale = 1; // małych obrazków nie powiększamy (nie rozmywamy)
        double w = iw * scale, h = ih * scale;

        using var g = XGraphics.FromPdfPage(page);
        g.DrawImage(img, (page.Width.Point - w) / 2, (page.Height.Point - h) / 2, w, h);
    }
}

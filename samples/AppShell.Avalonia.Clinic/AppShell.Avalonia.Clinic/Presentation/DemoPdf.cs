namespace AppShell.Avalonia.Clinic.Presentation;

using global::AppShell.Avalonia.Clinic.Records;
using SkiaSharp;

public static class DemoPdf
{
    private const string Watermark = "КЛИНИКА   /   ДЕМО     •     УЧЕБНАЯ КОПИЯ";
    private const string Footer = "Вымышленные сведения. Не является медицинским документом.     ·     {0}";
    private const string InvalidCard = "Document does not belong to the requested chart.";
    private const int PageWidth = 595;
    private const int PageHeight = 842;
    private const int Margin = 42;

    public static byte[] Render(Patient person, Entry document, CancellationToken token)
    {
        if (person.Id != document.PatientId)
        {
            throw new ArgumentException(InvalidCard, nameof(document));
        }

        token.ThrowIfCancellationRequested();
        using var buffer = new MemoryStream();
        using var pdf = SKDocument.CreatePdf(buffer);
        using var face = SKTypeface.FromFamilyName(OperatingSystem.IsAndroid() ? "sans-serif" : "Arial");
        using var normal = new SKFont(face, 12);
        using var title = new SKFont(face, 20);
        using var small = new SKFont(face, 10);
        using var ink = new SKPaint();
        ink.Color = new SKColor(26, 37, 68);
        ink.IsAntialias = true;
        using var blue = new SKPaint();
        blue.Color = new SKColor(71, 89, 223);
        blue.IsAntialias = true;
        var page = 0;
        int y;

        SKCanvas Begin()
        {
            var surface = pdf.BeginPage(PageWidth, PageHeight);
            page++;
            surface.DrawText(Watermark, Margin, 48, SKTextAlign.Left, normal, blue);
            surface.DrawText(document.Label, Margin, 87, SKTextAlign.Left, title, ink);
            surface.DrawText(person.Card + "   " + person.ShortName, Margin, 117, SKTextAlign.Left, normal, ink);
            surface.DrawText(document.Date + "   " + document.Time + "    /    " + document.Staff,
                Margin, 137, SKTextAlign.Left, normal, ink);
            surface.DrawLine(Margin, 158, PageWidth - Margin, 158, blue);
            surface.DrawText(string.Format(Footer, page), Margin, 801, SKTextAlign.Left, small, blue);
            y = 187;
            return surface;
        }

        var canvas = Begin();
        foreach (var line in document.Text.Replace("\r", "").Split('\n'))
        {
            var remaining = line;
            do
            {
                token.ThrowIfCancellationRequested();
                if (y > 760)
                {
                    pdf.EndPage();
                    canvas = Begin();
                }

                var end = Math.Min(remaining.Length, 100);
                while (end > 1 && normal.MeasureText(remaining[..end]) > PageWidth - Margin * 2)
                {
                    end--;
                }

                if (end < remaining.Length && end > 1)
                {
                    var space = remaining.LastIndexOf(' ', end - 1);
                    if (space > 0)
                    {
                        end = space + 1;
                    }

                    if (char.IsHighSurrogate(remaining[end - 1]))
                    {
                        end--;
                    }
                }

                canvas.DrawText(remaining[..end], Margin, y, SKTextAlign.Left, normal, ink);
                remaining = remaining[end..];
                y += 18;
            } while (remaining.Length > 0);
        }

        pdf.EndPage();
        pdf.Close();
        return buffer.ToArray();
    }
}

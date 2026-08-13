using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;

namespace TaxAnnotationRenderer.Rendering;

public static class GridOverlay
{
    public static void Generate(string sourcePdfPath, string outputPath)
    {
        using var document = PdfReader.Open(
            sourcePdfPath,
            PdfDocumentOpenMode.Modify);

        var font = new XFont("Helvetica", 5, XFontStyle.Regular);

        var majorPen = new XPen(XColors.Blue, 0.6);
        var minorPen = new XPen(XColors.LightBlue, 0.25);

        const int minorSpacing = 10;
        const int majorSpacing = 50;

        for (int pageIndex = 0; pageIndex < document.PageCount; pageIndex++)
        {
            var page = document.Pages[pageIndex];

            using var gfx = XGraphics.FromPdfPage(page);

            double width = page.Width.Point;
            double height = page.Height.Point;

            // Vertical grid
            for (int x = 0; x <= (int)width; x += minorSpacing)
            {
                bool isMajor = x % majorSpacing == 0;
                var pen = isMajor ? majorPen : minorPen;

                gfx.DrawLine(
                    pen,
                    x,
                    0,
                    x,
                    height);

                // Label only major lines
                if (isMajor)
                {
                    gfx.DrawString(
                        x.ToString(),
                        font,
                        XBrushes.Blue,
                        x + 2,
                        8);
                }
            }

            // Horizontal grid
            for (int y = 0; y <= (int)height; y += minorSpacing)
            {
                bool isMajor = y % majorSpacing == 0;
                var pen = isMajor ? majorPen : minorPen;

                gfx.DrawLine(
                    pen,
                    0,
                    y,
                    width,
                    y);

                // Label only major lines
                if (isMajor)
                {
                    gfx.DrawString(
                        y.ToString(),
                        font,
                        XBrushes.Blue,
                        2,
                        y - 2);
                }
            }
        }

        document.Save(outputPath);

        Console.WriteLine(
            $"Fine grid overlay generated for {document.PageCount} pages: {outputPath}");
    }
}
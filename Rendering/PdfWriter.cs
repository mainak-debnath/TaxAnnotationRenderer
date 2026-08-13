// PdfWriter.cs (Simplified)

using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;
using PdfSharpCore.Drawing;
using TaxAnnotationRenderer.Models;

namespace TaxAnnotationRenderer.Rendering;

public static class PdfWriter
{
    public static void Write(
        TaxFormAnnotation annotation,
        List<DrawInstruction> instructions,
        string sourcePdfPath,
        string outputPath,
        bool drawDebugBoxes = false)
    {
        using var document = PdfReader.Open(sourcePdfPath, PdfDocumentOpenMode.Modify);

        foreach (var page in annotation.Pages)
        {
            var pdfPageIndex = page.PageNumber - 1;

            if (pdfPageIndex < 0 || pdfPageIndex >= document.PageCount) continue;

            var pdfPage = document.Pages[pdfPageIndex];
            using (var gfx = XGraphics.FromPdfPage(pdfPage)) // Ensure disposal
            {
                var pageInstructions = instructions.Where(i => i.Page == page.PageNumber).ToList();

                foreach (var instr in pageInstructions)
                {
                    DrawInstructionOnPage(gfx, instr, drawDebugBoxes);
                }
            }
        }

        document.Save(outputPath);
    }

    private static void DrawInstructionOnPage(XGraphics gfx, DrawInstruction instr, bool drawDebugBoxes)
    {
        var fontSize = instr.FontSize ?? 10;
        var fontName = instr.Font ?? "Helvetica";
        var font = new XFont(fontName, fontSize, XFontStyle.Regular);

        // Native PdfSharp alignment: Near=Left/Top, Center, Far=Right/Bottom
        var format = new XStringFormat
        {
            LineAlignment = XLineAlignment.Near // Text is aligned to the top of the box
        };

        switch (instr.Alignment?.ToLower())
        {
            case "right":
                format.Alignment = XStringAlignment.Far; // Text is aligned to the right edge of X + Width
                break;
            case "center":
                format.Alignment = XStringAlignment.Center;
                break;
            default:
                format.Alignment = XStringAlignment.Near; // Text is aligned to the left edge of X
                break;
        }

        // NO MANUAL Y-FLIP HERE. PdfSharpCore graphics is already top-left Y-down.
        var rect = new XRect(instr.X, instr.Y, instr.Width, instr.Height);
        if (drawDebugBoxes)
        {
            var pen = new XPen(XColors.Red, 1);
            gfx.DrawRectangle(pen, rect);
        }
        gfx.DrawString(instr.Text, font, XBrushes.Black, rect, format);
    }
}
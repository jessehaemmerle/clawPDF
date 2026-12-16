using System;
using System.Collections.Generic;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas;
using iText.Kernel.Pdf.Xobject;

namespace clawSoft.clawPDF.PDFProcessing
{
    /// <summary>
    ///     Places pages of a background document (stationery) underneath the pages of a document.
    /// </summary>
    internal static class StationeryOverlay
    {
        /// <param name="document">Document that gets the background</param>
        /// <param name="background">Background document</param>
        /// <param name="backgroundPageFor">
        ///     Maps a document page number (1-based) to the background page number; values below 1 mean
        ///     "no background on this page"
        /// </param>
        public static void Apply(PdfDocument document, PdfDocument background, Func<int, int> backgroundPageFor)
        {
            var templates = new Dictionary<int, PdfFormXObject>();
            var backgroundPages = background.GetNumberOfPages();

            for (var i = 1; i <= document.GetNumberOfPages(); i++)
            {
                var backgroundPageNumber = backgroundPageFor(i);
                if (backgroundPageNumber < 1 || backgroundPageNumber > backgroundPages)
                    continue;

                if (!templates.TryGetValue(backgroundPageNumber, out var template))
                {
                    template = background.GetPage(backgroundPageNumber).CopyAsFormXObject(document);
                    templates[backgroundPageNumber] = template;
                }

                var page = document.GetPage(i);
                var target = page.GetCropBox();
                var box = template.GetBBox().ToRectangle();

                // same size: place 1:1; different size: scale proportionally and align at the top left,
                // where letterheads have their header
                float scale = 1;
                if (Math.Abs(box.GetWidth() - target.GetWidth()) > 1 || Math.Abs(box.GetHeight() - target.GetHeight()) > 1)
                    scale = Math.Min(target.GetWidth() / box.GetWidth(), target.GetHeight() / box.GetHeight());

                var x = target.GetLeft() - box.GetLeft() * scale;
                var y = target.GetTop() - box.GetTop() * scale;

                // draw the background in a new content stream BEFORE the page content, so the page
                // content stays untouched on top of it
                var canvas = new PdfCanvas(page.NewContentStreamBefore(), page.GetResources(), document);
                canvas.SaveState();
                canvas.AddXObjectWithTransformationMatrix(template, scale, 0, 0, scale, x, y);
                canvas.RestoreState();
                canvas.Release();
            }
        }
    }
}

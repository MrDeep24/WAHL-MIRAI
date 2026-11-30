using Android.Graphics;
using Android.Graphics.Pdf;
using Android.OS;

namespace WahlMirai.Maui.Platforms.Android;

// Renderizador nativo de Android para generar imágenes PNG a partir de cada página de un archivo PDF
public static class PdfPageRenderer
{
    public static IReadOnlyList<byte[]> Render(string path)
    {
        using var descriptor = ParcelFileDescriptor.Open(new Java.IO.File(path), ParcelFileMode.ReadOnly)
            ?? throw new InvalidOperationException(Services.AppStrings.PdfOpenError);

        using var renderer = new PdfRenderer(descriptor);
        var pages = new List<byte[]>(renderer.PageCount);

        // Renderiza cada página del documento en un Mapa de Bits (Bitmap) a resolución 2x sobre fondo blanco
        for (var index = 0; index < renderer.PageCount; index++)
        {
            using var page = renderer.OpenPage(index);
            var config = Bitmap.Config.Argb8888
                ?? throw new InvalidOperationException(Services.AppStrings.PdfPrepareError);

            using var bitmap = Bitmap.CreateBitmap(page.Width * 2, page.Height * 2, config);
            using (var canvas = new Canvas(bitmap))
            {
                canvas.DrawColor(global::Android.Graphics.Color.White);
            }
            page.Render(bitmap, null, null, PdfRenderMode.ForDisplay);

            using var output = new MemoryStream();
            var format = Bitmap.CompressFormat.Png
                ?? throw new InvalidOperationException(Services.AppStrings.PdfEncodeError);

            if (!bitmap.Compress(format, 100, output))
                throw new InvalidOperationException(Services.AppStrings.PdfEncodeError);

            pages.Add(output.ToArray());
        }

        return pages;
    }
}

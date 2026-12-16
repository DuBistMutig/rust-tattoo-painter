using System.Windows.Media;
using System.Windows.Media.Imaging;
using RustTattooPainter.Core;

namespace RustTattooPainter.App;

internal static class PreviewRenderer
{
    public static BitmapSource CreateBitmap(CellPlan plan)
    {
        BitmapSource bitmap = BitmapSource.Create(
            plan.Cols,
            plan.Rows,
            96,
            96,
            PixelFormats.Bgra32,
            null,
            plan.PreviewBgra,
            plan.Cols * 4);
        bitmap.Freeze();
        return bitmap;
    }
}

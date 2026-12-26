
using SkiaSharp;

namespace CollabVM.Server.Graphics;

public class SkiaSharpImageScaler : IImageScaler {
    public ISurface ScaleSurface(ISurface surface, Size newSize) {
        // Create a new surface for the scaled image
        var scaledSurface = new Surface();
        scaledSurface.Resize(newSize);
        // Create a SkiaSharp pixmap for the original image
        using var pixmapOrig = new SKPixmap(new SKImageInfo(surface.Size.Width, surface.Size.Height, SKColorType.Rgba8888, SKAlphaType.Opaque), surface.PixelData.GetSafePointer());
        // Create a SkiaSharp pixmap for the scaled image
        using var pixmapScaled = new SKPixmap(new SKImageInfo(newSize.Width, newSize.Height, SKColorType.Rgba8888, SKAlphaType.Opaque), scaledSurface.PixelData.GetSafePointer());
        // Scale the original image
        pixmapOrig.ScalePixels(pixmapScaled);

        return scaledSurface;
    }
}
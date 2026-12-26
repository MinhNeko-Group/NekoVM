using CollabVM.Server.Graphics;
using CollabVM.Server.Graphics.Jpeg;

namespace CollabVM.Server.Tests;

[TestClass]
public class ImageScalerTests {
    [TestMethod]
    public void TestThumbnail() {
        using var fb = JpegCompressionTests.LoadTestSurface();
        using var jpeg = new TurboJpegCompressor();
        var scaler = new SkiaSharpImageScaler();

        // scale to thumbnail
        using var thumbnail = scaler.ScaleSurface(fb, new Size { Width = 400, Height = 300 });

        // compress to jpeg
        using var thumbnailCompressed = jpeg.CompressImage(thumbnail, new Rect {
            Width = 400,
            Height = 300,
            X = 0,
            Y = 0
        });

        using var file = File.OpenWrite("TestThumbnail_output.jpg");
        file.Write(thumbnailCompressed.AsReadOnlySpan());
        file.Close();
    }
}
using System.Runtime.InteropServices;
using CollabVM.Server.Graphics;
using CollabVM.Server.Graphics.Jpeg;

namespace CollabVM.Server.Tests;

[TestClass]
public class JpegCompressionTests {
    public TestContext? TestContext { get; set; }
    public static Surface LoadTestSurface() {
        // Create and load test framebuffer
        var fb = new Surface();
        fb.Resize(new Size {
            Width = 1024,
            Height = 768
        });
        using var file = File.OpenRead("./test_framebuffer.rgba");
        file.ReadExactly(MemoryMarshal.Cast<Pixel, byte>(fb.AsSpan()));
        return fb;
    }

    [TestMethod]
    public void TestJpegCompression() {
        using var fb = LoadTestSurface();
        using var jpeg = new TurboJpegCompressor();

        var jpegCompressed = jpeg.CompressImage(fb, new Rect {
            Width = 1024,
            Height = 768,
            X = 0,
            Y = 0
        });

        using var file = File.OpenWrite("TestJpegCompression_output.jpg");
        file.Write(jpegCompressed.AsReadOnlySpan());
        file.Close();
    }

    [TestMethod]
    public void TestJpegCompressionRect() {
        using var fb = LoadTestSurface();
        using var jpeg = new TurboJpegCompressor();

        var jpegCompressed = jpeg.CompressImage(fb, new Rect {
            Width = 300,
            Height = 200,
            X = 25,
            Y = 50
        });

        using var file = File.OpenWrite("TestJpegCompressionRect_output.jpg");
        file.Write(jpegCompressed.AsReadOnlySpan());
        file.Close();
    }
}
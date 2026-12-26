
using System.Runtime.InteropServices;

namespace CollabVM.Server.Graphics;

/// <summary>
/// A RGBA8888 surface using native memory.
/// </summary>
public class Surface : IDisposable, ISurface {
    private readonly UnmanagedArray<Pixel> _pixelData = new(0);
    private Size _size = new() { Width = 0, Height = 0 };
    public Size Size {
        get {
            return _size;
        }
    }
    public UnmanagedArray<Pixel> PixelData {
        get {
            return _pixelData;
        }
    }
    ~Surface() {
        Destroy();
    }
    void IDisposable.Dispose() {
        Destroy();
    }
    public void Destroy() {
        unsafe {
            _pixelData.Clear();
            _size = new() { Width = 0, Height = 0 };
        }
    }
    public void Resize(Size size) {
        _pixelData.Reallocate((nuint)(size.Width * size.Height));
        _size = size;
    }
    public unsafe void Blit(Pixel* pInputPixels, Rect SrcRect) {
        var pPixelData = _pixelData.GetNativePointer();
        for (var y = SrcRect.Y; y < SrcRect.Y + SrcRect.Height; ++y) {
            var pSrc = &pInputPixels[(y - SrcRect.Y) * SrcRect.Width];
            var pDst = &pPixelData[y * Size.Width + SrcRect.X];
            NativeMemory.Copy((void*)pSrc, (void*)pDst, (nuint)SrcRect.Width * 4);
        }
    }
    public Span<Pixel> AsSpan() {
        return _pixelData.AsSpan();
    }
    public UnmanagedArray<Pixel> TakeRect(Rect rect) {
        // Allocate a new UnmanagedArray to hold the rectangle
        var rectArray = new UnmanagedArray<Pixel>((nuint)(rect.Width * rect.Height));
        // Copy the rectangle from this surface to the new UnmanagedArray
        unsafe {
            var pPixelData = _pixelData.GetNativePointer();
            var pRectData = rectArray.GetNativePointer();
            for (var y = rect.Y; y < rect.Y + rect.Height; ++y) {
                var pSrc = &pPixelData[(y * Size.Width) + rect.X];
                var pDst = &pRectData[(y - rect.Y) * rect.Width];
                NativeMemory.Copy((void*)pSrc, (void*)pDst, (nuint)rect.Width * 4);
            }
        }
        return rectArray;
    }

}

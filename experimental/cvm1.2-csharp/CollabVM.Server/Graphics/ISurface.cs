namespace CollabVM.Server.Graphics;

public interface ISurface : IDisposable {
    Size Size { get; }
    /// <summary>
    /// Get the pixel data as a span.
    /// </summary>
    /// <returns>The pixel data as a Span.</returns>
    Span<Pixel> AsSpan();
    /// <summary>
    /// A reference to the underlying PixelData
    /// </summary>
    public UnmanagedArray<Pixel> PixelData { get; }
    /// <summary>
    /// Blit some data onto this surface.
    /// </summary>
    /// <param name="pInputPixels">Input pixel buffer.</param>
    /// <param name="SrcRect">The source rectangle.</param>
    unsafe void Blit(Pixel* pInputPixels, Rect SrcRect);
    /// <summary>
    ///  Destroy the surface data.
    /// </summary>
    void Destroy();
    /// <summary>
    /// Resize the surface.
    /// </summary>
    /// <param name="size">The new size.</param>
    void Resize(Size size);
    /// <summary>
    /// Copies the specified rectangle from this surface to a new UnmanagedArray.
    /// </summary>
    /// <param name="rect">The dimensions of the rectangle to be copied</param>
    /// <returns>UnmanagedArray containing a copy of the requested rectangle</returns>
    UnmanagedArray<Pixel> TakeRect(Rect rect);
}

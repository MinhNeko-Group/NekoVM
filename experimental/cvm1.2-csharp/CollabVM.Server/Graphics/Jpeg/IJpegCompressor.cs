namespace CollabVM.Server.Graphics.Jpeg;

public interface IJpegCompressor : IDisposable {
    public UnmanagedArray<byte> CompressImage(ISurface surface, Rect rect);
    public Task<UnmanagedArray<byte>> CompressImageAsync(ISurface surface, Rect rect);
}
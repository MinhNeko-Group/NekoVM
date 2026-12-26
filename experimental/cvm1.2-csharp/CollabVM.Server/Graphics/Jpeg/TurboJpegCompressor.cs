using System.Runtime.InteropServices;
using CollabVM.Server.Exceptions;

namespace CollabVM.Server.Graphics.Jpeg;

public partial class TurboJpegCompressor : IJpegCompressor {
    public TJSAMP SubsamplingLevel { get; set; } = TJSAMP.TJSAMP_422;
    public uint JpegQuality { get; set; } = 95;

    private nint _tjHandle;
    public TurboJpegCompressor() {
        _tjHandle = TjInitCompress();
        if (_tjHandle == nint.Zero) {
            throw new TurboJpegException(GetErrorString() ?? "Unknown error initializing TurboJpeg compressor.");
        }
    }

    public unsafe UnmanagedArray<byte> CompressBuffer(Pixel* sourceBuffer, int width, int height, int pitch) {
        var worstCaseJpegSize = TjBufSize((int)width, (int)height, SubsamplingLevel);
        ulong jpegSize = 0;

        var compressBuffer = new UnmanagedArray<byte>((nuint)worstCaseJpegSize);

        int result;
        var compressBufferPtr = compressBuffer.GetNativePointer();

        result = TjCompress2(
            _tjHandle,
            (byte*)sourceBuffer,
            width,
            pitch,
            height,
            TJPF.TJPF_RGBA,
            &compressBufferPtr,
            &jpegSize,
            SubsamplingLevel,
            (int)JpegQuality,
            TJFLAG.NOREALLOC
        );

        if (result == -1) {
            throw new TurboJpegException(GetErrorString() ?? "Unknown error compressing JPEG image");
        }

        // Truncate
        compressBuffer.Truncate((nuint)jpegSize);

        return compressBuffer;
    }

    public UnmanagedArray<byte> CompressImage(ISurface surface, Rect rect) {
        unsafe {
            var offsetSourceBuffer = surface.AsSpan().Slice((surface.Size.Width * rect.Y) + rect.X);
            var pitch = surface.Size.Width * 4;

            UnmanagedArray<byte> jpegOutput;
            fixed (Pixel* sourcePtr = offsetSourceBuffer) {
                jpegOutput = CompressBuffer(
                    sourcePtr,
                    rect.Width,
                    rect.Height,
                    pitch
                );
            }

            return jpegOutput;
        }
    }

    public Task<UnmanagedArray<byte>> CompressImageAsync(ISurface surface, Rect rect) {
        return Task.Run(() => CompressImage(surface, rect));
    }

    private string? GetErrorString() {
        var errorStrPtr = TjGetErrorStr2(_tjHandle);
        return Marshal.PtrToStringAnsi(errorStrPtr);
    }

    public void Dispose() {
        TjDestroy(_tjHandle);
    }
    // Native methods
    [LibraryImport("turbojpeg", EntryPoint = "tjInitCompress")]
    private static partial nint TjInitCompress();
    [LibraryImport("turbojpeg", EntryPoint = "tjBufSize")]
    private static partial ulong TjBufSize(int width, int height, TJSAMP jpegSubsamp);
    [LibraryImport("turbojpeg", EntryPoint = "tjCompress2")]
    private static unsafe partial int TjCompress2(
        nint handle,
        byte* srcBuf,
        int width,
        int pitch,
        int height,
        TJPF pixelFormat,
        byte** jpegBuf,
        ulong* jpegSize,
        TJSAMP jpegSubsamp,
        int jpegQual,
        TJFLAG flags
    );
    [LibraryImport("turbojpeg", EntryPoint = "tjDestroy")]
    private static partial int TjDestroy(nint handle);
    [LibraryImport("turbojpeg", EntryPoint = "tjGetErrorStr2")]
    private static partial nint TjGetErrorStr2(nint handle);
}

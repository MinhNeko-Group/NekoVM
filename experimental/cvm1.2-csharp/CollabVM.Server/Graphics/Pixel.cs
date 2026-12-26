using System.Runtime.InteropServices;

namespace CollabVM.Server.Graphics;

/// <summary>
///  A RGBA8888 pixel.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 1, Size = 4)]
public struct Pixel {
    public byte R;
    public byte G;
    public byte B;
    public byte A;
}

namespace CollabVM.Server.Graphics;

/// <summary>
/// Represents the size of a framebuffer, rectangle, or other bitmap.
/// </summary>
public struct Size {
    public required int Width { get; set; }
    public required int Height { get; set; }

    public static Size FromRect(Rect r) {
        return new() {
            Width = r.Width,
            Height = r.Height
        };
    }
}

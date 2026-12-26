namespace CollabVM.Server.Graphics;

/// <summary>
/// Represents a rectangle area.
/// </summary>
public struct Rect {
    public required int X { get; set; }
    public required int Y { get; set; }
    public required int Width { get; set; }
    public required int Height { get; set; }

    /// <summary>
    /// Query if a rectangle is contained in this rectangle.
    /// </summary>
    /// <param name="other">The rectangle to query.</param>
    /// <returns>True if it is contained; false otherwise.</returns>
    public bool Contains(ref Rect other) {
        return X <= other.X && (other.X + other.Width) <= (X + Width) &&
                    Y <= other.Y && (other.Y + other.Height) <= (Y + Height);
    }

    public Size Size() {
        return new Size { Width = Width, Height = Height };
    }
}

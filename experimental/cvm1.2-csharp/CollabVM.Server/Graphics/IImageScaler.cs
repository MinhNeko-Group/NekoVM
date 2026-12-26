namespace CollabVM.Server.Graphics;

public interface IImageScaler {
    public ISurface ScaleSurface(ISurface surface, Size newSize);
}
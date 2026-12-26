namespace Computernewb.CollabVM.NodeWorker.Display
{
	public static class ImageScaler
	{
		public static UnmanagedArray<Pixel> ScaleImage(Surface surface, Size newSize)
		{
			var srcSize = surface.Size;
			var output = new UnmanagedArray<Pixel>((nuint)(newSize.Width * newSize.Height));

			if (srcSize.Width == 0 || srcSize.Height == 0 || newSize.Width == 0 || newSize.Height == 0)
			{
				return output;
			}

			var src = surface.AsSpan();
			var dst = output.AsSpan();

			for (var y = 0; y < newSize.Height; y++)
			{
				var srcY = y * srcSize.Height / newSize.Height;
				for (var x = 0; x < newSize.Width; x++)
				{
					var srcX = x * srcSize.Width / newSize.Width;
					dst[(y * newSize.Width) + x] = src[(srcY * srcSize.Width) + srcX];
				}
			}

			return output;
		}
	}
}

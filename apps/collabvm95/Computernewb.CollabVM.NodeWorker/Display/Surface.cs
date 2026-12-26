using System.Runtime.InteropServices;

namespace Computernewb.CollabVM.NodeWorker.Display
{
	/// <summary>
	///  A RGBA8888 pixel.
	/// </summary>
	[StructLayout(LayoutKind.Sequential, Pack = 1, Size = 4)]
	public struct Pixel
	{
		public byte R;
		public byte G;
		public byte B;
		public byte A;
	}

	/// <summary>
	/// A RGBA8888 surface using native memory.
	/// </summary>
	public class Surface : IDisposable
	{
		private UnmanagedArray<Pixel> PixelData = new(0);
		private Size _Size = new() { Width = 0, Height = 0 };
		private readonly object _lock = new();

		public Size Size
		{
			get { return _Size; }
		}

		~Surface()
		{
			Destroy();
		}

		void IDisposable.Dispose()
		{
			Destroy();
		}

		/// <summary>
		///  Destroy the surface data.
		/// </summary>
		public void Destroy()
		{
			unsafe
			{
				PixelData.Clear();
				_Size = new() { Width = 0, Height = 0 };
			}
		}

		/// <summary>
		/// Resize the surface.
		/// </summary>
		/// <param name="size">The new size.</param>
		public void Resize(Size size)
		{
			lock (_lock)
			{
				PixelData.Resize((nuint)(size.Width * size.Height));
				_Size = size;
			}
		}

		/// <summary>
		/// Blit some data onto this surface.
		/// </summary>
		/// <param name="pInputPixels">Input pixel buffer.</param>
		/// <param name="SrcRect">The source rectangle.</param>
		public unsafe void Blit(Pixel* pInputPixels, Rect SrcRect)
		{
			lock (_lock)
			{
				var pPixelData = PixelData.GetNativePointer();
				for (var y = SrcRect.Y; y < SrcRect.Y + SrcRect.Height; ++y)
				{
					var pSrc = &pInputPixels[(y - SrcRect.Y) * SrcRect.Width];
					var pDst = &pPixelData[y * Size.Width + SrcRect.X];
					NativeMemory.Copy((void*)pSrc, (void*)pDst, (nuint)SrcRect.Width * 4);
				}
			}
		}

		/// <summary>
		/// Get the pixel data as a span.
		/// </summary>
		/// <returns>The pixel data as a Span.</returns>
		public Span<Pixel> AsSpan()
		{
			return PixelData.AsSpan();
		}

		/// <summary>
		/// Copy the entire surface into a byte array (RGBA8888).
		/// </summary>
		public unsafe void CopyTo(byte[] destination)
		{
			var byteLength = (nuint)(_Size.Width * _Size.Height * 4);
			if (byteLength == 0)
			{
				return;
			}
			if (destination.Length < (int)byteLength)
			{
				throw new ArgumentException("Destination buffer too small.", nameof(destination));
			}
			fixed (byte* dst = destination)
			{
				var src = PixelData.GetNativePointer();
				NativeMemory.Copy(src, dst, byteLength);
			}
		}

		/// <summary>
		/// Copies the specified rectangle from this surface to a new UnmanagedArray.
		/// </summary>
		/// <param name="rect">The dimensions of the rectangle to be copied</param>
		/// <returns>UnmanagedArray containing a copy of the requested rectangle</returns>
		public UnmanagedArray<Pixel> TakeRect(Rect rect)
		{
			var rectArray = new UnmanagedArray<Pixel>((nuint)(rect.Width * rect.Height));
			lock (_lock)
			{
				unsafe
				{
					var pPixelData = PixelData.GetNativePointer();
					var pRectData = rectArray.GetNativePointer();
					for (var y = rect.Y; y < rect.Y + rect.Height; ++y)
					{
						var pSrc = &pPixelData[(y * Size.Width) + rect.X];
						var pDst = &pRectData[(y - rect.Y) * rect.Width];
						NativeMemory.Copy((void*)pSrc, (void*)pDst, (nuint)rect.Width * 4);
					}
				}
			}
			return rectArray;
		}
	}
}

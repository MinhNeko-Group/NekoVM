using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace Computernewb.CollabVM.NodeWorker.Display
{
	public class JPEGCompressor : IDisposable
	{
		[DllImport("libturbojpeg")]
		private static extern IntPtr tj3Init(int initType);

		[DllImport("libturbojpeg")]
		private static extern void tj3Destroy(IntPtr tjhandle);

		[DllImport("libturbojpeg")]
		private static extern nuint tj3JPEGBufSize(int width, int height, int subsamp);

		[DllImport("libturbojpeg")]
		private static extern unsafe int tj3Compress8(
			IntPtr tjhandle,
			IntPtr srcBuf,
			int width,
			int pitch,
			int height,
			int pixelFormat,
			void** jpegBuf,
			ulong* jpegSize
		);

		[DllImport("libturbojpeg")]
		private static extern IntPtr tj3GetErrorStr(IntPtr tjhandle);

		[DllImport("libturbojpeg")]
		private static extern int tj3Set(IntPtr tjhandle, int option, int value);

		private enum TJSAMP
		{
			TJSAMP_444,
			TJSAMP_422,
			TJSAMP_420,
		}

		private class JpegOutput : IDisposable
		{
			public required UnmanagedArray<byte> data;
			public required ulong size;

			public void Dispose()
			{
				data.Clear();
			}
		}

		private IntPtr tjhandle;
		private ILogger _logger;
		private SemaphoreSlim _semaphore;

		public JPEGCompressor(ILoggerFactory loggerFactory, int quality = 50)
		{
			_logger = loggerFactory.CreateLogger("CollabVM.Server.Imaging.JPEGCompressor");
			_semaphore = new SemaphoreSlim(1, 1);
			tjhandle = tj3Init(0);
			if (tjhandle == IntPtr.Zero)
			{
				throw new Exception("Failed to initialize libjpeg-turbo.");
			}

			// Set the quality and chrominance subsampling to 4:2:0
			tj3Set(tjhandle, 3, quality);
			tj3Set(tjhandle, 4, (int)TJSAMP.TJSAMP_420);

			// Set TJPARAM_NOREALLOC so that TurboJPEG does not allocate memory.
			tj3Set(tjhandle, 2, 1);
			_logger.LogDebug("Initialized libjpeg-turbo.");
		}

		~JPEGCompressor()
		{
			Dispose();
		}

		public void Dispose()
		{
			if (tjhandle != IntPtr.Zero)
			{
				tj3Destroy(tjhandle);
				tjhandle = IntPtr.Zero;
			}
		}

		private unsafe JpegOutput CompressImpl(Pixel* ptr, Size size)
		{
			_semaphore.Wait();
			unsafe
			{
				var worstCaseBufferSize = tj3JPEGBufSize(size.Width, size.Height, (int)TJSAMP.TJSAMP_420);
				ulong jpegSize = 0;

				// Allocate a worst-case-scenario buffer using UnmanagedArray.
				var buffer = new UnmanagedArray<byte>(worstCaseBufferSize);
				void* jpegBuf = buffer.GetNativePointer();
				jpegSize = buffer.GetLength();
				int result;

				result = tj3Compress8(
					tjhandle,
					(IntPtr)ptr,
					size.Width,
					size.Width * 4,
					size.Height,
					7,
					&jpegBuf,
					&jpegSize
				);

				if (result != 0)
				{
					var e = tj3GetErrorStr(tjhandle);
					throw new Exception($"Failed to compress image: {Marshal.PtrToStringAnsi(e)}");
				}

				//_logger.LogDebug("Compressed {orig} byte image to {size} bytes.", size.Width * size.Height * 4, jpegSize);
				_semaphore.Release();
				return new JpegOutput { data = buffer, size = jpegSize };
			}
		}

		public unsafe byte[] Compress(Pixel* ptr, Size size)
		{
			using var output = CompressImpl(ptr, size);
			// Convert to a managed GC array and truncate down to the true result size.
			var jpegData = new byte[output.size];
			fixed (byte* pJpegData = jpegData)
			{
				NativeMemory.Copy(output.data.GetNativePointer(), pJpegData, (nuint)output.size);
			}
			return jpegData;
		}

		public byte[] Compress(Span<Pixel> data, Size size)
		{
			unsafe
			{
				fixed (Pixel* ptr = data)
				{
					return Compress(ptr, size);
				}
			}
		}

		public Task<byte[]> CompressAsync(Span<Pixel> data, Size size)
		{
			unsafe
			{
				fixed (Pixel* ptr = data)
				{
					var _ptr = ptr;
					return Task.Run(() => Compress(_ptr, size));
				}
			}
		}
	}
}

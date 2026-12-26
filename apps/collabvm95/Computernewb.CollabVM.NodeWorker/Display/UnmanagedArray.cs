using System.Runtime.InteropServices;

namespace Computernewb.CollabVM.NodeWorker.Display;

public sealed class UnmanagedArray<T> : IDisposable
	where T : unmanaged
{
	private IntPtr _ptr;
	private nuint _length;

	public UnmanagedArray(nuint length)
	{
		Resize(length);
	}

	~UnmanagedArray()
	{
		Dispose();
	}

	public void Dispose()
	{
		Clear();
		GC.SuppressFinalize(this);
	}

	public void Resize(nuint length)
	{
		Clear();
		if (length == 0)
		{
			_ptr = IntPtr.Zero;
			_length = 0;
			return;
		}

		var size = (nuint)Marshal.SizeOf<T>() * length;
		_ptr = Marshal.AllocHGlobal((nint)size);
		_length = length;
	}

	public void Clear()
	{
		if (_ptr != IntPtr.Zero)
		{
			Marshal.FreeHGlobal(_ptr);
			_ptr = IntPtr.Zero;
			_length = 0;
		}
	}

	public unsafe T* GetNativePointer() => (T*)_ptr.ToPointer();

	public nuint GetLength() => _length;

	public unsafe Span<T> AsSpan()
	{
		return _ptr == IntPtr.Zero ? Span<T>.Empty : new Span<T>(_ptr.ToPointer(), checked((int)_length));
	}
}

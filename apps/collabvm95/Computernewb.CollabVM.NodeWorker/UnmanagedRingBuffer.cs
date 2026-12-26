using Computernewb.CollabVM.NodeWorker.Display;

namespace Computernewb.CollabVM.NodeWorker;

public sealed class UnmanagedRingBuffer<T> : IDisposable
	where T : unmanaged
{
	public nuint ReadAvailable
	{
		get
		{
			if (_head <= _tail)
			{
				return _tail - _head;
			}
			return _buffer.GetLength() - _head + _tail;
		}
	}

	public nuint WriteAvailable => _buffer.GetLength() - ReadAvailable;

	private UnmanagedArray<T> _buffer;
	private bool _disposed;
	private nuint _head;
	private nuint _tail;

	public UnmanagedRingBuffer(nuint size)
	{
		_buffer = new UnmanagedArray<T>(size);
	}

	public void Clear()
	{
		_head = 0;
		_tail = 0;
	}

	public void Resize(nuint size)
	{
		_buffer.Resize(size);
		Clear();
	}

	public nuint Push(Span<T> span)
	{
		nuint count = (nuint)Math.Min((ulong)span.Length, WriteAvailable);
		if (count == 0)
		{
			return 0;
		}

		if (_tail + count <= _buffer.GetLength())
		{
			span.Slice(0, (int)count).CopyTo(_buffer.AsSpan().Slice((int)_tail));
			_tail += count;
		}
		else
		{
			var tailLen = _buffer.GetLength() - _tail;
			var headLen = count - tailLen;
			span.Slice(0, (int)tailLen).CopyTo(_buffer.AsSpan().Slice((int)_tail));
			span.Slice((int)tailLen).CopyTo(_buffer.AsSpan());
			_tail = headLen;
		}

		return count;
	}

	public nuint Pop(Span<T> span)
	{
		nuint count = (nuint)Math.Min((ulong)span.Length, ReadAvailable);
		if (count == 0)
		{
			return 0;
		}

		if (_head + count <= _buffer.GetLength())
		{
			_buffer.AsSpan().Slice((int)_head, (int)count).CopyTo(span);
			_head += count;
		}
		else
		{
			var headLen = _buffer.GetLength() - _head;
			var tailLen = count - headLen;
			_buffer.AsSpan().Slice((int)_head).CopyTo(span);
			_buffer.AsSpan().Slice(0, (int)tailLen).CopyTo(span.Slice((int)headLen));
			_head = tailLen;
		}

		if (_head == _tail)
		{
			_head = 0;
			_tail = 0;
		}

		return count;
	}

	public void Dispose()
	{
		if (_disposed)
		{
			return;
		}
		_disposed = true;
		_buffer.Clear();
	}
}

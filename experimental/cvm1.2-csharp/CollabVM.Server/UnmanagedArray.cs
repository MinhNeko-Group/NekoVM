using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace CollabVM.Server;

/// <summary>
///  Wrapper over .NET 9.0 NativeMemory primitives to provide
///  an unmanaged array safely.
/// </summary>
/// <typeparam name="T">the type sir.</typeparam>
public class UnmanagedArray<T> : IDisposable where T : unmanaged {
    private unsafe T* _allocation = null;
    private nuint _capacity = 0;
    private nuint _length = 0;

    public UnmanagedArray(nuint capacity) {
        Reallocate(capacity);
    }

    public void Reallocate(nuint capacity) {
        unsafe {
            if (_allocation != null)
                Clear();

            // Don't try and allocate a zero-length array.
            // (this is used to definitely-initalize new instances before actually. using them)
            if (capacity == 0) {
                return;
            }

            nuint size = (nuint)capacity * (nuint)Marshal.SizeOf<T>();
            _allocation = (T*)NativeMemory.AllocZeroed(size);
            _capacity = capacity;
            _length = _capacity;
        }
    }

    /// <summary>
    /// Change the size of the usable area of this UnmanagedArray, only reallocating if necessary.
    /// </summary>
    public void Resize(nuint length) {
        unsafe {
            if (length > _capacity) { // Reallocate
                // Save old allocation
                var oldAlloc = _allocation;
                var oldLength = _length;
                _allocation = null;
                try {
                    // Allocate new buffer
                    Reallocate(length);
                    // Copy old buffer
                    NativeMemory.Copy(oldAlloc, _allocation, oldLength);
                }
                finally {
                    // Free old buffer
                    NativeMemory.Free(oldAlloc);
                }
            }
            else { // Change usable area
                // If expanding, fill new region with zeroes
                if (length > _length) {
                    var offset = _allocation + (_length * (nuint)Marshal.SizeOf<T>());
                    var fillLength = (length - _length) * (nuint)Marshal.SizeOf<T>();
                    NativeMemory.Fill(offset, fillLength, 0x00);
                }
                // Update length
                _length = length;
            }
        }
    }

    /// <summary>
    /// Reduce the usable area of this UnmanagedArray. This is a wrapper for UnmanagedArray.Resize, but will throw if the new size is larger than the current size.
    /// </summary>
    public void Truncate(nuint length) {
        if (length > _length) {
            throw new InvalidOperationException("Cannot truncate to larger size");
        }
        Resize(length);
    }

    public void Clear() {
        unsafe {
            if (_allocation != null) {
                NativeMemory.Free(_allocation);
                _allocation = null;
                _capacity = 0;
                _length = 0;
            }
        }
    }

    public unsafe T* GetNativePointer() {
        if (_allocation == null)
            throw new InvalidOperationException("Tried to dereference an unallocated UnmanagedArray.");
        return _allocation;
    }

    public nint GetSafePointer() {
        unsafe {
            return new nint(GetNativePointer());
        }
    }

    public nuint GetCapacity() {
        return _capacity;
    }

    public nuint GetLength() {
        return _length;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<T> AsSpan() {
        unsafe {
            return new Span<T>(_allocation, (int)_length);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ReadOnlySpan<T> AsReadOnlySpan() {
        unsafe {
            return new ReadOnlySpan<T>(_allocation, (int)_length);
        }
    }

    void IDisposable.Dispose() {
        Clear();
    }
}

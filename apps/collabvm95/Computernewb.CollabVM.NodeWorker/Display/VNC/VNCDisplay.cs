using System.Buffers.Binary;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using Computernewb.CollabVM.NodeWorker.Audio;
using Computernewb.CollabVM.NodeWorker.Display;
using Microsoft.Extensions.Logging;
using Timer = System.Timers.Timer;

namespace Computernewb.CollabVM.NodeWorker.Display.VNC;

/// <summary>
/// Minimal RFB client implementation for CollabVM.
/// </summary>
public sealed class VNCDisplay : IDisposable, IAsyncDisposable
{
	public Size Size => _size;
	public Surface Framebuffer => _framebuffer;
	public RFBState State => _state;
	public OpusEncoder? AudioEncoder { get; set; }
	public LEDState LEDState => _ledState;
	public event EventHandler<RFBState>? StateChanged;
	public event EventHandler<Size>? NewSize;
	public event EventHandler<Rect>? FramebufferUpdate;
	public event EventHandler<LEDState>? LEDStateChanged;

	private static readonly int[] RfbEncodings =
	[
		0, // Raw
		1, // CopyRect
		-223, // DesktopSize
		-259, // QEMU Audio
		-261, // QEMU LED State
	];

	private readonly ILogger _logger;
	private Size _size;
	private Socket? _socket;
	private readonly CancellationTokenSource _cts;
	private RFBState _state;
	private string? _rfbVersion;
	private Surface _framebuffer;
	private LEDState _ledState = new();
	private readonly Timer _frameTimer;
	private readonly List<Rect> _rects;
	private readonly object _rectLock = new();
	private readonly SemaphoreSlim _sendLock = new(1, 1);

	public VNCDisplay(
		AddressFamily addrFamily,
		SocketType socketType,
		ProtocolType protocolType,
		ILoggerFactory loggerFactory,
		int fps
	)
	{
		_logger = loggerFactory.CreateLogger("CollabVM.VNCDisplay");
		_socket = new Socket(addrFamily, socketType, protocolType);
		_size = new Size { Width = 0, Height = 0 };
		_cts = new CancellationTokenSource();
		_state = RFBState.Disconnected;
		_framebuffer = new Surface();
		_frameTimer = new Timer { Interval = 1000.0 / fps, AutoReset = true };
		_rects = new List<Rect>();

		_frameTimer.Elapsed += (_, _) =>
		{
			Rect[] rects;
			lock (_rectLock)
			{
				if (_rects.Count == 0)
				{
					return;
				}
				rects = _rects.ToArray();
				_rects.Clear();
			}

			FramebufferUpdate?.Invoke(this, RectBatcher.Batch(rects, Size));
		};
	}

	private void SetState(RFBState state)
	{
		_state = state;
		StateChanged?.Invoke(this, state);
	}

	public async Task ConnectAsync(EndPoint endpoint)
	{
		if (_socket == null)
		{
			throw new ObjectDisposedException("Socket");
		}

		await _socket.ConnectAsync(endpoint);
		SetState(RFBState.Open);
		_ = Task.Run(MessageLoop);
	}

	public async ValueTask DisposeAsync()
	{
		_frameTimer.Dispose();
		if (_state != RFBState.Disconnected)
		{
			SetState(RFBState.Disconnected);
		}
		if (!_cts.IsCancellationRequested)
		{
			_cts.Cancel();
		}
		if (_socket != null)
		{
			if (_socket.Connected)
			{
				try
				{
					await _socket.DisconnectAsync(false);
				}
				catch
				{
					// ignore
				}
			}
			_socket.Dispose();
			_socket = null;
		}
	}

	public void Dispose()
	{
		_frameTimer.Dispose();
		if (_state != RFBState.Disconnected)
		{
			SetState(RFBState.Disconnected);
		}
		if (!_cts.IsCancellationRequested)
		{
			_cts.Cancel();
		}
		if (_socket != null)
		{
			if (_socket.Connected)
			{
				try
				{
					_socket.Disconnect(false);
				}
				catch
				{
					// ignore
				}
			}
			_socket.Dispose();
			_socket = null;
		}
	}

	private async Task MessageLoop()
	{
		while (!_cts.Token.IsCancellationRequested)
		{
			try
			{
				switch (_state)
				{
					case RFBState.Open:
					{
						var vb = await ReadBytesAsync(12);
						var version = Encoding.ASCII.GetString(vb);
						if (RFBVersion.IsValidRFBVersion(version))
						{
							_rfbVersion = version;
							_logger.LogDebug("RFB Version: {ver}", version);
							SetState(RFBState.NegotiateSecurityType);
							await Send(vb);
						}
						else
						{
							throw new InvalidDataException("Invalid RFB version");
						}
						break;
					}
					case RFBState.NegotiateSecurityType:
					{
						var typesCount = await ReadUInt8Async();
						var types = await ReadBytesAsync(typesCount);
						if (Array.IndexOf(types, (byte)1) != -1)
						{
							await Send([(byte)1]);
							if (_rfbVersion == RFBVersion.RFB3_8)
							{
								SetState(RFBState.SecurityResult);
							}
							else
							{
								await SendClientInitAsync();
								SetState(RFBState.ServerInit);
							}
						}
						else
						{
							throw new NotSupportedException("No supported security types");
						}
						break;
					}
					case RFBState.SecurityResult:
					{
						var result = await ReadUInt32BEAsync();
						if (result == 0)
						{
							SetState(RFBState.ServerInit);
							await SendClientInitAsync();
						}
						else
						{
							throw new Exception("RFB Security failed: " + result);
						}
						break;
					}
					case RFBState.ServerInit:
					{
						_size.Width = await ReadUInt16BEAsync();
						_size.Height = await ReadUInt16BEAsync();
						_framebuffer.Resize(_size);
						NewSize?.Invoke(this, _size);

						await ReadBytesAsync(16); // pixel format

						var nameLength = await ReadUInt32BEAsync();
						_ = Encoding.UTF8.GetString(await ReadBytesAsync((int)nameLength));
						SetState(RFBState.Connected);

						await SendEncodings();
						await SetPixelFormatRGB888();
						await RequestFramebufferUpdate(false);
						_frameTimer.Start();
						break;
					}
					case RFBState.Connected:
					{
						var messageType = await ReadUInt8Async();
						switch (messageType)
						{
							case 0:
								await HandleFramebufferUpdate();
								break;
							case 2:
								break; // Bell
							case 3:
								await ReadBytesAsync(3);
								var length = await ReadUInt32BEAsync();
								await ReadBytesAsync((int)length);
								break;
							case 255:
								var subMessageType = await ReadUInt8Async();
								if (subMessageType == 1)
								{
									await HandleQemuAudioAsync();
								}
								break;
							default:
								break;
						}
						break;
					}
				}
			}
			catch (OperationCanceledException) { }
			catch (Exception e)
			{
				_logger.LogWarning("Exception {type} in message loop: {e}", e.GetType().ToString(), e.Message);
				await DisposeAsync();
				return;
			}
		}
	}

	private async Task HandleFramebufferUpdate()
	{
		await ReadBytesAsync(1);
		var numRects = await ReadUInt16BEAsync();
		var updateRects = new List<Rect>();
		for (var i = 0; i < numRects; i++)
		{
			var rect = new Rect
			{
				X = await ReadUInt16BEAsync(),
				Y = await ReadUInt16BEAsync(),
				Width = await ReadUInt16BEAsync(),
				Height = await ReadUInt16BEAsync(),
			};
			var encoding = await ReadInt32BEAsync();
			switch (encoding)
			{
				case 0:
				{
					// Receive into a temp buffer so socket I/O doesn't hold the framebuffer
					// lock, then blit atomically to avoid racing with TakeRect.
					using var tmp = new UnmanagedArray<Pixel>((nuint)(rect.Width * rect.Height));
					await Task.Run(() =>
					{
						var bytes = MemoryMarshal.AsBytes(tmp.AsSpan());
						var offset = 0;
						while (offset < bytes.Length)
							offset += _socket!.Receive(bytes.Slice(offset));
						var span = tmp.AsSpan();
						for (var j = 0; j < span.Length; j++)
							span[j].A = 255;
					});
					unsafe
					{
						_framebuffer.Blit(tmp.GetNativePointer(), rect);
					}
					updateRects.Add(rect);
					break;
				}
				case 1:
				{
					var srcX = await ReadUInt16BEAsync();
					var srcY = await ReadUInt16BEAsync();
					// Copy-within-framebuffer: snapshot the source rect first, then blit
					// to the destination so TakeRect can't see a torn state.
					var copyRect = new Rect
					{
						X = srcX,
						Y = srcY,
						Width = rect.Width,
						Height = rect.Height,
					};
					using var tmp = _framebuffer.TakeRect(copyRect);
					unsafe
					{
						_framebuffer.Blit(tmp.GetNativePointer(), rect);
					}
					updateRects.Add(rect);
					break;
				}
				case -223:
					_size.Width = rect.Width;
					_size.Height = rect.Height;
					_framebuffer.Resize(_size);
					NewSize?.Invoke(this, _size);
					break;
				case -259:
					await SetQemuAudioFormatAsync();
					await SetQemuAudioAsync(true);
					break;
				case -261:
					_ledState = new LEDState(await ReadUInt8Async());
					LEDStateChanged?.Invoke(this, _ledState);
					break;
			}
		}

		// Commit all dirty rects from this update atomically so the frame timer
		// never snapshots a partial state (e.g. CopyRect applied but the Raw rect
		// that clears the old position not yet blitted — the ghost-window artifact).
		if (updateRects.Count > 0)
		{
			lock (_rectLock)
			{
				_rects.AddRange(updateRects);
			}
		}

		await RequestFramebufferUpdate(true);
	}

	private async Task Send(byte[] data)
	{
		if (_socket == null)
		{
			throw new ObjectDisposedException("Socket");
		}
		await _sendLock.WaitAsync(_cts.Token);
		try
		{
			await _socket.SendAsync(new ArraySegment<byte>(data), SocketFlags.None);
		}
		finally
		{
			_sendLock.Release();
		}
	}

	public async Task SendMouseEventAsync(int x, int y, int buttons)
	{
		var buffer = new byte[6];
		buffer[0] = 5;
		buffer[1] = (byte)buttons;
		BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(2), (ushort)x);
		BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(4), (ushort)y);
		await Send(buffer);
	}

	public async Task SendKeyEventAsync(int keysym, bool down)
	{
		var buffer = new byte[8];
		buffer[0] = 4;
		buffer[1] = down ? (byte)1 : (byte)0;
		BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(4), (uint)keysym);
		await Send(buffer);
	}

	public Task RequestFullUpdateAsync()
	{
		return RequestFramebufferUpdate(false);
	}

	private async Task HandleQemuAudioAsync()
	{
		var operation = await ReadUInt16BEAsync();
		switch (operation)
		{
			case 1:
				_logger.LogDebug("QEMU audio stream started");
				break;
			case 0:
				_logger.LogDebug("QEMU audio stream stopped");
				break;
			case 2:
				var length = await ReadUInt32BEAsync();
				_logger.LogDebug("QEMU audio data: {len} bytes", length);
				using (var buffer = new UnmanagedArray<short>((nuint)(length / 2)))
				{
					await ReadBytesAsync(buffer);
					if (AudioEncoder != null)
					{
						await Task.Run(() => AudioEncoder.WriteAudioDataAsync(buffer.AsSpan()));
					}
				}
				break;
		}
	}

	private async Task SetQemuAudioFormatAsync()
	{
		var buffer = new byte[10];
		buffer[0] = 255;
		buffer[1] = 1;
		BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(2), 2);
		buffer[4] = 3;
		buffer[5] = 2;
		BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(6), 48000);
		await Send(buffer);
	}

	private async Task SetQemuAudioAsync(bool enabled)
	{
		var buffer = new byte[4];
		buffer[0] = 255;
		buffer[1] = 1;
		BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(2), (ushort)(enabled ? 0 : 1));
		await Send(buffer);
	}

	private Task SendClientInitAsync()
	{
		return Send([(byte)1]);
	}

	private async Task SendEncodings()
	{
		var buffer = new byte[4 + (RfbEncodings.Length * 4)];
		buffer[0] = 2;
		BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(2), (ushort)RfbEncodings.Length);
		for (var i = 0; i < RfbEncodings.Length; i++)
		{
			BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(4 + (i * 4)), RfbEncodings[i]);
		}
		await Send(buffer);
	}

	private async Task SetPixelFormatRGB888()
	{
		var buffer = new byte[20];
		buffer[0] = 0;
		buffer[4] = 32;
		buffer[5] = 24;
		buffer[6] = 0;
		buffer[7] = 1;
		BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(8), 255);
		BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(10), 255);
		BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(12), 255);
		buffer[14] = 0;
		buffer[15] = 8;
		buffer[16] = 16;
		await Send(buffer);
	}

	private async Task RequestFramebufferUpdate(
		bool incremental = true,
		int x = 0,
		int y = 0,
		int width = 0,
		int height = 0
	)
	{
		if (width == 0)
		{
			width = _size.Width;
		}
		if (height == 0)
		{
			height = _size.Height;
		}

		var buffer = new byte[10];
		buffer[0] = 3;
		buffer[1] = incremental ? (byte)1 : (byte)0;
		BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(2), (ushort)x);
		BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(4), (ushort)y);
		BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(6), (ushort)width);
		BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(8), (ushort)height);
		await Send(buffer);
	}

	private async Task<byte[]> ReadBytesAsync(int count)
	{
		if (_socket == null)
		{
			throw new ObjectDisposedException("Socket");
		}
		var buffer = new byte[count];
		var offset = 0;
		while (offset < count)
		{
			var bytesRead = await _socket.ReceiveAsync(
				new ArraySegment<byte>(buffer, offset, count - offset),
				SocketFlags.None,
				_cts.Token
			);
			if (bytesRead == 0)
			{
				throw new EndOfStreamException();
			}
			offset += bytesRead;
		}
		return buffer;
	}

	private async Task ReadBytesAsync<T>(UnmanagedArray<T> buffer)
		where T : unmanaged
	{
		if (_socket == null)
		{
			throw new ObjectDisposedException("Socket");
		}
		await Task.Run(() =>
		{
			var bytes = MemoryMarshal.AsBytes(buffer.AsSpan());
			int bytesToRead = bytes.Length;
			int offset = 0;
			while (offset < bytesToRead)
			{
				int bytesRead = _socket.Receive(bytes.Slice(offset));
				if (bytesRead == 0)
				{
					throw new EndOfStreamException();
				}
				offset += bytesRead;
			}
		});
	}

	private async Task<byte> ReadUInt8Async()
	{
		if (_socket == null)
		{
			throw new ObjectDisposedException("Socket");
		}
		var b = new byte[1];
		await _socket.ReceiveAsync(new ArraySegment<byte>(b), SocketFlags.None, _cts.Token);
		return b[0];
	}

	private async Task<ushort> ReadUInt16BEAsync()
	{
		var b = await ReadBytesAsync(2);
		return BinaryPrimitives.ReadUInt16BigEndian(b);
	}

	private async Task<uint> ReadUInt32BEAsync()
	{
		var b = await ReadBytesAsync(4);
		return BinaryPrimitives.ReadUInt32BigEndian(b);
	}

	private async Task<int> ReadInt32BEAsync()
	{
		var b = await ReadBytesAsync(4);
		return BinaryPrimitives.ReadInt32BigEndian(b);
	}
}

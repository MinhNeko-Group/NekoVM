using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading.Channels;
using Computernewb.CollabVM.Common;
using Computernewb.CollabVM.NodeWorker.Audio;
using Computernewb.CollabVM.NodeWorker.Display;
using Computernewb.CollabVM.NodeWorker.Display.VNC;
using Computernewb.CollabVM.NodeWorker.Hypervisors;
using Microsoft.Extensions.Logging;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;

namespace Computernewb.CollabVM.NodeWorker;

public sealed class VmInstance
{
	public VmConfig Config { get; }
	public int? ExitCode => _hypervisor.ExitCode;

	public event EventHandler<WorkerFrameEvent>? FrameReady;
	public event EventHandler<byte[]>? AudioReady;

	private readonly IHypervisor _hypervisor;
	private VNCDisplay? _display;
	private OpusEncoder? _audioEncoder;
	private System.Timers.Timer? _fullFrameTimer;
	private readonly CancellationTokenSource _frameEncodeCts = new();
	private readonly Channel<FrameEncodeWork> _frameEncodeQueue;
	private readonly Task _frameEncodeTask;
	private readonly ILoggerFactory _loggerFactory = new LoggerFactory();

	public VmInstance(VmConfig config)
	{
		Config = config;
		_hypervisor = HypervisorFactory.Create(config);
		_frameEncodeQueue = Channel.CreateBounded<FrameEncodeWork>(
			new BoundedChannelOptions(2)
			{
				SingleReader = true,
				SingleWriter = false,
				FullMode = BoundedChannelFullMode.Wait,
			}
		);
		_frameEncodeTask = Task.Run(EncodeFrameLoopAsync);
	}

	public Task<bool> StartAsync() => _hypervisor.StartAsync();

	public Task WaitForExitAsync(CancellationToken ct) => _hypervisor.WaitForExitAsync(ct);

	public Task ResetAsync() => _hypervisor.ResetAsync();

	public async Task ConnectVncAsync(CancellationToken ct = default)
	{
		var endpoint = Config.VncEndpoint;
		if (string.IsNullOrWhiteSpace(endpoint))
			return;

		var parts = endpoint.Split(':', 2);
		if (parts.Length != 2 || !int.TryParse(parts[1], out var port))
		{
			Console.Error.WriteLine($"[vnc {Config.Id}] invalid VNC endpoint: {endpoint}");
			return;
		}

		var host = parts[0];
		EndPoint ep;
		if (IPAddress.TryParse(host, out var ip))
			ep = new IPEndPoint(ip, port);
		else
		{
			var addresses = await Dns.GetHostAddressesAsync(host, ct);
			ep = new IPEndPoint(addresses[0], port);
		}

		_display = new VNCDisplay(ep.AddressFamily, SocketType.Stream, ProtocolType.Tcp, _loggerFactory, fps: 12);
		_display.FramebufferUpdate += (_, rect) =>
		{
			// Snapshot pixels synchronously on the timer thread — rect and pixels are
			// captured together so a resize between now and encode time can't make
			// the rect stale or out-of-bounds.
			var size = _display.Size;
			if (size.Width == 0 || size.Height == 0 || rect.Width == 0 || rect.Height == 0)
				return;
			var snapshot = _display.Framebuffer.TakeRect(rect);
			EnqueueFrame(rect, size, snapshot);
		};
		_display.NewSize += (_, size) =>
			FrameReady?.Invoke(
				this,
				new WorkerFrameEvent(
					IsResize: true,
					X: 0,
					Y: 0,
					Width: (int)size.Width,
					Height: (int)size.Height,
					DisplayWidth: (int)size.Width,
					DisplayHeight: (int)size.Height,
					Png: null
				)
			);

		if (Config.AudioEnabled)
		{
			_audioEncoder = new OpusEncoder(_loggerFactory);
			_audioEncoder.AudioStream += (_, data) => AudioReady?.Invoke(this, data.ToByteArray());
			_audioEncoder.StartAudioThread();
			_display.AudioEncoder = _audioEncoder;
		}

		await _display.ConnectAsync(ep);
		Console.WriteLine($"[vnc {Config.Id}] connected to {endpoint}");

		_fullFrameTimer = new System.Timers.Timer(3000) { AutoReset = true };
		_fullFrameTimer.Elapsed += (_, _) =>
		{
			var display = _display;
			if (display != null)
				_ = display.RequestFullUpdateAsync();
		};
		_fullFrameTimer.Start();
	}

	public async Task SendKeyEventAsync(uint keysym, bool down)
	{
		if (_display != null)
			await _display.SendKeyEventAsync((int)keysym, down);
	}

	public async Task SendMouseEventAsync(int x, int y, uint buttons)
	{
		if (_display != null)
			await _display.SendMouseEventAsync(x, y, (int)buttons);
	}

	public async Task StopAsync()
	{
		_fullFrameTimer?.Stop();
		_fullFrameTimer?.Dispose();
		_fullFrameTimer = null;
		_frameEncodeCts.Cancel();
		_frameEncodeQueue.Writer.TryComplete();
		try
		{
			await _frameEncodeTask;
		}
		catch (OperationCanceledException) { }

		if (_audioEncoder != null)
			await _audioEncoder.StopAudioThread();

		_display?.Dispose();
		_display = null;

		await _hypervisor.StopAsync();
	}

	private void EnqueueFrame(Rect rect, Size size, UnmanagedArray<Pixel> snapshot)
	{
		if (_frameEncodeQueue.Writer.TryWrite(new FrameEncodeWork(rect, size, snapshot)))
			return;

		snapshot.Dispose();
		var display = _display;
		if (display != null)
			_ = display.RequestFullUpdateAsync();
	}

	private async Task EncodeFrameLoopAsync()
	{
		await foreach (var work in _frameEncodeQueue.Reader.ReadAllAsync(_frameEncodeCts.Token))
		{
			await EncodeAndBroadcastFrameAsync(work);
		}
	}

	private async Task EncodeAndBroadcastFrameAsync(FrameEncodeWork work)
	{
		using var _ = work.Snapshot;
		var rect = work.Rect;
		var size = work.Size;
		try
		{
			var bytes = CopyRectToBytes(work.Snapshot, rect.Width, rect.Height);
			using var image = SixLabors.ImageSharp.Image.LoadPixelData<Rgba32>(bytes, rect.Width, rect.Height);
			using var output = new MemoryStream();
			await image.SaveAsync(output, new PngEncoder());
			var png = output.ToArray();

			var isFullFrame = rect.X == 0 && rect.Y == 0 && rect.Width == size.Width && rect.Height == size.Height;

			FrameReady?.Invoke(
				this,
				new WorkerFrameEvent(
					IsResize: false,
					X: (int)rect.X,
					Y: (int)rect.Y,
					Width: (int)rect.Width,
					Height: (int)rect.Height,
					DisplayWidth: (int)size.Width,
					DisplayHeight: (int)size.Height,
					Png: png,
					IsFullFrame: isFullFrame
				)
			);
		}
		catch { }
	}

	private static unsafe byte[] CopyRectToBytes(UnmanagedArray<Pixel> rectPixels, int width, int height)
	{
		var bytes = new byte[checked(width * height * 4)];
		if (bytes.Length == 0)
			return bytes;
		fixed (byte* dst = bytes)
		{
			NativeMemory.Copy(rectPixels.GetNativePointer(), dst, (nuint)bytes.Length);
		}
		return bytes;
	}
}

public sealed record WorkerFrameEvent(
	bool IsResize,
	int X,
	int Y,
	int Width,
	int Height,
	int DisplayWidth,
	int DisplayHeight,
	byte[]? Png,
	bool IsFullFrame = false
);

internal readonly record struct FrameEncodeWork(Rect Rect, Size Size, UnmanagedArray<Pixel> Snapshot);

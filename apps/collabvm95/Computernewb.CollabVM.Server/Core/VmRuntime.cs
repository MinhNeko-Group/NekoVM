using System.Collections.Concurrent;
using System.Threading.Channels;
using Computernewb.CollabVM.Common;

namespace Computernewb.CollabVM.Server.Core;

public sealed class VmRuntime
{
	public VmRuntime(VmConfig config)
	{
		Config = config;
	}

	public VmConfig Config { get; }
	public string Status { get; set; } = "stopped";
	public string? VncEndpoint { get; set; }

	public byte[]? LastFramePng { get; private set; }
	public int DisplayWidth { get; private set; }
	public int DisplayHeight { get; private set; }

	private readonly ConcurrentDictionary<Guid, VmFrameSubscription> _frameSubs = new();
	private readonly ConcurrentDictionary<Guid, Channel<byte[]>> _audioSubs = new();

	public void PushFrame(WorkerFrame frame)
	{
		if (frame.IsFullFrame && frame.Png != null)
		{
			LastFramePng = frame.Png;
			DisplayWidth = frame.DisplayWidth;
			DisplayHeight = frame.DisplayHeight;
		}

		if (frame.IsResize)
		{
			DisplayWidth = frame.DisplayWidth;
			DisplayHeight = frame.DisplayHeight;
		}

		foreach (var sub in _frameSubs.Values)
		{
			if (sub.NeedsFullFrame)
			{
				var png = LastFramePng;
				var w = DisplayWidth;
				var h = DisplayHeight;

				if (png == null || w == 0 || h == 0)
					continue; // no full frame available yet — wait for the next push

				var recovery = new WorkerFrame(
					IsResize: false,
					X: 0,
					Y: 0,
					Width: w,
					Height: h,
					DisplayWidth: w,
					DisplayHeight: h,
					Png: png,
					IsFullFrame: true
				);
				if (!sub.TryPush(recovery))
					continue;

				sub.NeedsFullFrame = false;
				// The recovery frame is a complete snapshot. Skip the triggering dirty
				// rect — pushing it on top of the recovery would apply a partial update
				// that may be missing its paired "erase old cursor" rect (which was
				// dropped), causing a ghost cursor until the next full frame arrives.
				continue;
			}

			if (!sub.TryPush(frame))
				sub.NeedsFullFrame = true;
		}
	}

	public void PushAudio(byte[] opus)
	{
		foreach (var sub in _audioSubs.Values)
		{
			sub.Writer.TryWrite(opus);
		}
	}

	public VmFrameSubscription SubscribeFrames()
	{
		var id = Guid.NewGuid();
		// DropWrite so TryPush returns false on overflow, letting us detect the drop
		// and schedule a recovery full frame for this subscriber.
		var channel = Channel.CreateBounded<WorkerFrame>(
			new BoundedChannelOptions(2) { FullMode = BoundedChannelFullMode.DropWrite }
		);
		var sub = new VmFrameSubscription(channel, () => _frameSubs.TryRemove(id, out _));
		_frameSubs[id] = sub;
		return sub;
	}

	public VmAudioSubscription SubscribeAudio()
	{
		var id = Guid.NewGuid();
		var channel = Channel.CreateBounded<byte[]>(
			new BoundedChannelOptions(8) { FullMode = BoundedChannelFullMode.DropOldest }
		);
		_audioSubs[id] = channel;
		return new VmAudioSubscription(channel, () => _audioSubs.TryRemove(id, out _));
	}
}

public readonly record struct WorkerFrame(
	bool IsResize,
	int X,
	int Y,
	int Width,
	int Height,
	int DisplayWidth,
	int DisplayHeight,
	byte[]? Png,
	bool IsFullFrame
);

public sealed class VmFrameSubscription : IAsyncDisposable
{
	private readonly Channel<WorkerFrame> _channel;
	private readonly Action _unsubscribe;

	internal bool NeedsFullFrame;

	internal VmFrameSubscription(Channel<WorkerFrame> channel, Action unsubscribe)
	{
		_channel = channel;
		_unsubscribe = unsubscribe;
	}

	internal bool TryPush(WorkerFrame frame) => _channel.Writer.TryWrite(frame);

	public ValueTask<WorkerFrame> ReadAsync(CancellationToken ct) => _channel.Reader.ReadAsync(ct);

	public ValueTask DisposeAsync()
	{
		_unsubscribe();
		return ValueTask.CompletedTask;
	}
}

public sealed class VmAudioSubscription : IAsyncDisposable
{
	private readonly Channel<byte[]> _channel;
	private readonly Action _unsubscribe;

	internal VmAudioSubscription(Channel<byte[]> channel, Action unsubscribe)
	{
		_channel = channel;
		_unsubscribe = unsubscribe;
	}

	public ValueTask<byte[]> ReadAsync(CancellationToken ct) => _channel.Reader.ReadAsync(ct);

	public ValueTask DisposeAsync()
	{
		_unsubscribe();
		return ValueTask.CompletedTask;
	}
}

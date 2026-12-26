using System.Runtime.InteropServices;
using Computernewb.CollabVM.NodeWorker;
using Computernewb.CollabVM.NodeWorker.Display;
using Google.Protobuf;
using Microsoft.Extensions.Logging;

namespace Computernewb.CollabVM.NodeWorker.Audio;

public sealed class OpusEncoder : IDisposable
{
	[DllImport("libopus")]
	private static extern unsafe IntPtr opus_encoder_create(
		int sampleRate,
		int channels,
		int application,
		ref int error
	);

	[DllImport("libopus")]
	private static extern void opus_encoder_destroy(IntPtr encoder);

	[DllImport("libopus")]
	private static extern int opus_encoder_ctl(IntPtr encoder, OpusRequest request, int value);

	[DllImport("libopus")]
	private static extern unsafe int opus_encode(
		IntPtr encoder,
		short* pcm,
		int frameSize,
		byte* data,
		int maxDataBytes
	);

	private enum OpusRequest
	{
		OPUS_SET_BITRATE = 4002,
	}

	public event EventHandler<ByteString>? AudioStream;
	private const int OpusBitrate = 64000;
	private const int FrameSize = 960;
	private IntPtr _encoder;
	private UnmanagedArray<byte> _audioEncodeBuffer;
	private UnmanagedRingBuffer<short> _audioRingBuffer;
	private readonly AutoResetEvent _dataReady = new(false);
	private readonly AutoResetEvent _spaceAvailable = new(false);
	private Task? _audioThreadTask;
	private CancellationTokenSource _audioThreadCts = new();
	private readonly ILogger _logger;

	public OpusEncoder(ILoggerFactory factory)
	{
		_logger = factory.CreateLogger<OpusEncoder>();
		int error = 0;
		_encoder = opus_encoder_create(48000, 2, 2049, ref error);
		if (error != 0)
		{
			_logger.LogError("Failed to create Opus encoder: {error}", error);
			throw new Exception("Failed to create Opus encoder.");
		}

		SetBitrate(OpusBitrate);
		_audioRingBuffer = new UnmanagedRingBuffer<short>(FrameSize * 2 * 10);
		_audioEncodeBuffer = new UnmanagedArray<byte>(3 * 1276);
	}

	private int SetBitrate(int bitrate)
	{
		return opus_encoder_ctl(_encoder, OpusRequest.OPUS_SET_BITRATE, bitrate);
	}

	public void StartAudioThread()
	{
		if (_audioThreadTask != null && !_audioThreadTask.IsCompleted)
		{
			return;
		}
		_audioThreadCts = new CancellationTokenSource();
		_audioThreadTask = Task.Run(AudioThreadEntry);
	}

	public async Task StopAudioThread()
	{
		if (_audioThreadTask == null || _audioThreadTask.IsCompleted)
		{
			return;
		}
		_audioThreadCts.Cancel();
		_dataReady.Set();
		await _audioThreadTask;
	}

	private unsafe void AudioThreadEntry()
	{
		UnmanagedArray<short> pcmData = new((nuint)(FrameSize * 2));
		while (!_audioThreadCts.Token.IsCancellationRequested)
		{
			_dataReady.WaitOne();
			if (_audioThreadCts.Token.IsCancellationRequested)
				break;
			while (_audioRingBuffer.ReadAvailable >= (nuint)(FrameSize * 2))
			{
				var copied = _audioRingBuffer.Pop(pcmData.AsSpan());
				if (copied < (nuint)(FrameSize * 2))
					break;
				int length = opus_encode(
					_encoder,
					pcmData.GetNativePointer(),
					FrameSize,
					_audioEncodeBuffer.GetNativePointer(),
					(int)_audioEncodeBuffer.GetLength()
				);
				if (length >= 0)
				{
					var opus = ByteString.CopyFrom(_audioEncodeBuffer.AsSpan().Slice(0, length));
					AudioStream?.Invoke(this, opus);
				}
				_spaceAvailable.Set();
			}
		}
	}

	public void WriteAudioDataAsync(Span<short> pcm)
	{
		if (_audioThreadTask == null || _audioThreadTask.IsCompleted)
			return;
		nuint pushed = 0;
		while (pushed < (nuint)pcm.Length)
		{
			nuint n = _audioRingBuffer.Push(pcm.Slice((int)pushed));
			pushed += n;
			if (n > 0)
				_dataReady.Set();
			else
				_spaceAvailable.WaitOne();
		}
	}

	public void Dispose()
	{
		if (_encoder != IntPtr.Zero)
		{
			opus_encoder_destroy(_encoder);
			_encoder = IntPtr.Zero;
		}
	}
}

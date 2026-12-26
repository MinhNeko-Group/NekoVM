using System.Collections.Concurrent;
using Computernewb.CollabVM.Common.Rpc.NodeWorker;
using Computernewb.CollabVM.Server.Core;
using Grpc.Core;

namespace Computernewb.CollabVM.Server.Rpc;

public sealed class NodeWorkerGrpcServer : NodeWorkerService.NodeWorkerServiceBase, INodeWorkerControl
{
	private readonly Func<string, Common.VmConfig?> _getConfig;
	private readonly Func<string, Common.VmConfig?> _getConfigByToken;
	private readonly Action<VmStatus> _onStatus;
	private readonly Action<FrameUpdate> _onFrame;
	private readonly Action<AudioFrame> _onAudio;
	private readonly ConcurrentDictionary<string, WorkerSession> _sessions = new();

	public NodeWorkerGrpcServer(
		Func<string, Common.VmConfig?> getConfig,
		Func<string, Common.VmConfig?> getConfigByToken,
		Action<VmStatus> onStatus,
		Action<FrameUpdate> onFrame,
		Action<AudioFrame> onAudio
	)
	{
		_getConfig = getConfig;
		_getConfigByToken = getConfigByToken;
		_onStatus = onStatus;
		_onFrame = onFrame;
		_onAudio = onAudio;
	}

	public override async Task Session(
		IAsyncStreamReader<WorkerToNode> requestStream,
		IServerStreamWriter<NodeToWorker> responseStream,
		ServerCallContext context
	)
	{
		string? vmId = null;
		await foreach (var msg in requestStream.ReadAllAsync(context.CancellationToken))
		{
			switch (msg.PayloadCase)
			{
				case WorkerToNode.PayloadOneofCase.Hello:
					var hello = msg.Hello;
					var cfg = !string.IsNullOrEmpty(hello.Token)
						? _getConfigByToken(hello.Token)
						: _getConfig(hello.VmId);
					if (cfg == null)
						continue;
					vmId = cfg.Id;

					var session = new WorkerSession(responseStream);
					_sessions[vmId] = session;

					await session.SendAsync(
						new NodeToWorker { Hello = new NodeHello { Config = ToProtoConfig(cfg) } },
						context.CancellationToken
					);
					break;

				case WorkerToNode.PayloadOneofCase.Status:
					_onStatus(msg.Status);
					break;

				case WorkerToNode.PayloadOneofCase.Frame:
					try
					{
						_onFrame(msg.Frame);
					}
					catch (Exception ex)
					{
						Console.Error.WriteLine($"[rpc] onFrame error: {ex.Message}");
					}
					break;

				case WorkerToNode.PayloadOneofCase.AudioFrame:
					try
					{
						_onAudio(msg.AudioFrame);
					}
					catch (Exception ex)
					{
						Console.Error.WriteLine($"[rpc] onAudio error: {ex.Message}");
					}
					break;
			}
		}

		if (vmId != null)
		{
			_sessions.TryRemove(vmId, out _);
		}
	}

	public async Task<bool> TrySendControlAsync(string vmId, ControlCommand command, CancellationToken ct)
	{
		if (!_sessions.TryGetValue(vmId, out var session))
		{
			return false;
		}

		await session.SendAsync(new NodeToWorker { Control = command }, ct);
		return true;
	}

	private static VmConfig ToProtoConfig(Common.VmConfig cfg)
	{
		var proto = new VmConfig
		{
			Id = cfg.Id,
			Name = cfg.Name,
			Description = cfg.Description,
			Owner = cfg.Owner,
			VncEndpoint = cfg.VncEndpoint,
			Hypervisor = cfg.Hypervisor,
			QemuPath = cfg.QemuPath,
			TurnTimeSeconds = cfg.TurnTimeSeconds,
			AudioEnabled = cfg.AudioEnabled,
		};
		proto.QemuArgs.AddRange(cfg.QemuArgs);
		return proto;
	}

	private sealed class WorkerSession
	{
		private readonly IServerStreamWriter<NodeToWorker> _writer;
		private readonly SemaphoreSlim _sendLock = new(1, 1);

		public WorkerSession(IServerStreamWriter<NodeToWorker> writer)
		{
			_writer = writer;
		}

		public async Task SendAsync(NodeToWorker message, CancellationToken ct)
		{
			await _sendLock.WaitAsync(ct);
			try
			{
				await _writer.WriteAsync(message, ct);
			}
			finally
			{
				_sendLock.Release();
			}
		}
	}
}

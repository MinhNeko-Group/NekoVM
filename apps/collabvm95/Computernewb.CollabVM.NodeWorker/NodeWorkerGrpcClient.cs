using Computernewb.CollabVM.Common.Rpc.NodeWorker;
using Grpc.Core;
using Grpc.Net.Client;

namespace Computernewb.CollabVM.NodeWorker;

public sealed class NodeWorkerGrpcClient : IDisposable
{
	private readonly GrpcChannel _channel;
	private readonly NodeWorkerService.NodeWorkerServiceClient _client;

	public NodeWorkerGrpcClient(GrpcChannel channel)
	{
		_channel = channel;
		_client = new NodeWorkerService.NodeWorkerServiceClient(channel);
	}

	public AsyncDuplexStreamingCall<WorkerToNode, NodeToWorker> StartSession(
		Metadata? headers = null,
		DateTime? deadline = null,
		CancellationToken ct = default
	)
	{
		return _client.Session(headers, deadline, ct);
	}

	public void Dispose()
	{
		_channel.Dispose();
	}
}

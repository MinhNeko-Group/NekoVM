using Computernewb.CollabVM.Common.Rpc.NodeWorker;

namespace Computernewb.CollabVM.Server.Rpc;

public interface INodeWorkerControl
{
	Task<bool> TrySendControlAsync(string vmId, ControlCommand command, CancellationToken ct);
}

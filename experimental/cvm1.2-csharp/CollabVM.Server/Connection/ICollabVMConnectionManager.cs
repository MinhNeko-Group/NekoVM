using CollabVM.Server.NetworkLayer;
using CollabVM.Server.ProtocolLayer;
using Microsoft.Extensions.DependencyInjection;

namespace CollabVM.Server.Connection;

public interface ICollabVMConnectionManager {
    public IReadOnlyCollection<CollabVMClientConnection> Clients { get; }
    public Task RunConnectionAsync(ICollabVMNetworkLayer networkLayer, ICollabVMProtocol protocol, IServiceScope scope);
}

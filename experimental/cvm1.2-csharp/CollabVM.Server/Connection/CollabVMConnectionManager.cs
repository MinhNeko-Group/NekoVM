using CollabVM.Server.NetworkLayer;
using CollabVM.Server.ProtocolLayer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CollabVM.Server.Connection;

public class CollabVMConnectionManager : ICollabVMConnectionManager {
    public IReadOnlyCollection<CollabVMClientConnection> Clients => _clients;
    private readonly LinkedList<CollabVMClientConnection> _clients;
    private readonly ILogger<CollabVMConnectionManager> _logger;
    private bool _shuttingDown = false;
    public CollabVMConnectionManager(ILogger<CollabVMConnectionManager> logger, IHostApplicationLifetime lifetime) {
        _clients = new();
        _logger = logger;
        lifetime.ApplicationStopping.Register(Shutdown);
    }

    public async Task RunConnectionAsync(ICollabVMNetworkLayer networkLayer, ICollabVMProtocol protocol, IServiceScope scope) {
        var client = new CollabVMClientConnection(networkLayer, protocol, scope);
        var node = _clients.AddLast(client);
        _logger.LogInformation("New connection from {ip} using protocol {proto}", networkLayer.RemoteIPAddress, protocol.WebSocketSubProtocol);
        await client.RunReceiveLoop();
        _logger.LogInformation("Disconnect from {ip}", networkLayer.RemoteIPAddress);
        if (client.Node != null) {
            await client.Node.RemoveUser(client, _shuttingDown, CancellationToken.None);
        }
        _clients.Remove(node);
    }

    public async Task ShutdownAsync() {
        _shuttingDown = true;
        var tasks = _clients.ToArray().Select(c => c.CloseAsync());
        await Task.WhenAll(tasks);
    }

    public void Shutdown() {
        ShutdownAsync().GetAwaiter().GetResult();
    }
}

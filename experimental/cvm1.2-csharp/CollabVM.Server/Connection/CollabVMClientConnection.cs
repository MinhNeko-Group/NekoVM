using CollabVM.Server.Identity;
using CollabVM.Server.NetworkLayer;
using CollabVM.Server.Node;
using CollabVM.Server.ProtocolLayer;
using CollabVM.Server.Types;
using Microsoft.Extensions.DependencyInjection;

namespace CollabVM.Server.Connection;

public class CollabVMClientConnection {
    public string? Username { get; set; }
    public CollabVMRank Rank { get; set; }
    public CollabVMNode? Node { get; set; }
    public ICollabVMNetworkLayer NetworkLayer { get; }
    public ICollabVMProtocol Protocol { get; set; }
    public INopTimeout NopTimeout { get; set; }
    private readonly IServiceScope _serviceScope;

    public CollabVMClientConnection(ICollabVMNetworkLayer networkLayer, ICollabVMProtocol protocol, IServiceScope serviceScope) {
        NetworkLayer = networkLayer;
        Protocol = protocol;
        _serviceScope = serviceScope;
        Rank = CollabVMRank.Unregistered;

        NopTimeout = _serviceScope.ServiceProvider.GetRequiredService<INopTimeout>();
        NopTimeout.SendNop += async (_, _) => await Protocol.SendNop(this);
        NopTimeout.Timeout += async (_, _) => await CloseAsync();
    }

    public async Task RunReceiveLoop(CancellationToken ct = default) {
        NopTimeout.Start();
        while (!ct.IsCancellationRequested) {
            // Read from the socket
            var msg = await NetworkLayer.ReceiveAsync(ct);
            // Connection closed
            if (msg == null) {
                break;
            }
            // Pass to protocol for handling
            if (msg.IsBinary) {
                await Protocol.HandleBinaryAsync(this, msg.Bytes!.Value, ct);
            }
            else {
                await Protocol.HandleTextAsync(this, msg.Text!, ct);
            }
        }
        NopTimeout.Stop();
    }

    public async Task CloseAsync(CancellationToken ct = default) {
        await NetworkLayer.CloseAsync(ct);
    }

    public void AssignGuestUsername(ICollabVMNode? node = null) {
        node ??= this.Node;
        var guestUsernameProvider = _serviceScope.ServiceProvider.GetRequiredService<GuestUsernameProvider>();

        string username;
        do {
            username = guestUsernameProvider.GenerateGuestUsername();
        } while (node != null && node.Clients.Any(c => c.Username == username));

        this.Username = username;
    }
}

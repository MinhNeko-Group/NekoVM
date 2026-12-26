using System.Net;

namespace CollabVM.Server.NetworkLayer;

public interface ICollabVMNetworkLayer {
    public bool IsConnected { get; }
    public IPAddress RemoteIPAddress { get; }
    public Task SendTextAsync(string data, CancellationToken ct = default);
    public Task SendBinaryAsync(Memory<byte> data, CancellationToken ct = default);
    public Task<CollabVMIncomingMessage?> ReceiveAsync(CancellationToken ct = default);
    public Task CloseAsync(CancellationToken ct = default);
}

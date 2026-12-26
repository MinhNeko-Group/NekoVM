using CollabVM.Server.Connection;

namespace CollabVM.Server.ProtocolLayer;

public interface IProtocolMessageHandler {
    public Task OnNop(CollabVMClientConnection client, CancellationToken ct = default);
    public Task OnList(CollabVMClientConnection client, CancellationToken ct = default);
    public Task OnRename(CollabVMClientConnection client, string? username, CancellationToken ct = default);
    public Task OnConnect(CollabVMClientConnection client, string vm, CancellationToken ct = default);
    public Task OnChat(CollabVMClientConnection client, string message, CancellationToken ct = default);
}
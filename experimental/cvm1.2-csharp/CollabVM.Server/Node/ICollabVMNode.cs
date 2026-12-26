using CollabVM.Server.Connection;

namespace CollabVM.Server.Node;

public interface ICollabVMNode : IDisposable {
    public CollabVMNodeConfiguration Configuration { get; }
    public IEnumerable<CollabVMClientConnection> Clients { get; }
    
    public Task AddUser(CollabVMClientConnection client, CancellationToken ct);
    public Task RemoveUser(CollabVMClientConnection client, bool shuttingDown, CancellationToken ct);
    public Task RenameUser(CollabVMClientConnection client, string? requestedUsername, CancellationToken ct);
    public Task SendChatMessage(CollabVMClientConnection client, string message, CancellationToken ct = default);
}
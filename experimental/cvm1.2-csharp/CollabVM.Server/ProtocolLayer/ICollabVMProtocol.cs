using CollabVM.Server.Connection;
using CollabVM.Server.Types;

namespace CollabVM.Server.ProtocolLayer;

public interface ICollabVMProtocol {
    public string WebSocketSubProtocol { get; }
    public Task HandleTextAsync(CollabVMClientConnection client, string data, CancellationToken ct = default);
    public Task HandleBinaryAsync(CollabVMClientConnection client, Memory<byte> data, CancellationToken ct = default);

    public Task SendNop(CollabVMClientConnection client, CancellationToken ct = default);
    public Task SendList(CollabVMClientConnection client, CollabVMListNode[] list, CancellationToken ct = default);
    public Task SendClientRenamed(CollabVMClientConnection client, string username, CollabVMRenameStatus status, CancellationToken ct = default);
    public Task SendConnectOKResponse(CollabVMClientConnection client, bool hasVotes, CancellationToken ct = default);
    public Task SendConnectFailResponse(CollabVMClientConnection client, CancellationToken ct = default);
    public Task SendAddUser(CollabVMClientConnection client, CollabVMUserData[] users, CancellationToken ct = default);
    public Task SendRemoveUser(CollabVMClientConnection client, string username, CancellationToken ct = default);
    public Task SendUserRenamed(CollabVMClientConnection client, string oldUsername, string newUsername, CancellationToken ct = default);
    public Task SendSystemMessage(CollabVMClientConnection client, string message, CancellationToken ct = default);
    public Task SendChatMessage(CollabVMClientConnection client, CollabVMChatMessage message, CancellationToken ct = default);
    public Task SendChatHistory(CollabVMClientConnection client, CollabVMChatMessage[] history, CancellationToken ct = default);
}

using CollabVM.Server.Connection;
using CollabVM.Server.Identity;
using CollabVM.Server.Types;
using Microsoft.Extensions.DependencyInjection;

namespace CollabVM.Server.Node;

public class CollabVMNode : ICollabVMNode {
    public CollabVMNodeConfiguration Configuration { get; }
    public IEnumerable<CollabVMClientConnection> Clients => _clients.ToArray();
    private readonly IServiceProvider _serviceProvider;
    private readonly LinkedList<CollabVMClientConnection> _clients;
    private readonly ChatHistory _chatHistory;

    public CollabVMNode(CollabVMNodeConfiguration config, IServiceProvider serviceProvider) {
        Configuration = config;
        _serviceProvider = serviceProvider;
        _clients = new();
        _chatHistory = new ChatHistory(10);
    }

    public void Dispose() {
        
    }

    public async Task RenameUser(CollabVMClientConnection client, string? requestedUsername, CancellationToken ct) {
        var identityProvider = _serviceProvider.GetRequiredService<ICollabVMIdentityProvider>();
        var oldUsername = client.Username!;
        CollabVMRenameStatus status = CollabVMRenameStatus.Success;

        if (requestedUsername == null) {
            client.AssignGuestUsername();
        } else {
            status = await identityProvider.CanRename(client, requestedUsername);

            if (status == CollabVMRenameStatus.Success) {
                client.Username = requestedUsername;
            }
        }

        await client.Protocol.SendClientRenamed(client, client.Username!, status, ct);

        if (status == CollabVMRenameStatus.Success) {
            await Task.WhenAll(Clients.Select(c => c.Protocol.SendUserRenamed(c, oldUsername, client.Username!, ct)));
        }
    }

    public async Task AddUser(CollabVMClientConnection client, CancellationToken ct) {
        // Ensure valid username.
        // We allow null usernames here in case a future protocol implementation does not do username at handshake time
        if (client.Username == null || this.Clients.Any(c => c.Username!.Equals(client.Username!, StringComparison.OrdinalIgnoreCase))) {
            client.AssignGuestUsername(this);
            await client.Protocol.SendClientRenamed(client, client.Username!, CollabVMRenameStatus.Success, ct);
        }

        client.Node = this;
        this._clients.AddLast(client);

        await client.Protocol.SendConnectOKResponse(client, false, ct);
        if (Configuration.Motd != null) {
            await client.Protocol.SendSystemMessage(client, Configuration.Motd, ct);
        }
        
        // user list
        await client.Protocol.SendAddUser(client, Clients.Select(c => new CollabVMUserData {
            Username = c.Username!,
            Rank = c.Rank
        }).ToArray(), ct);

        // chat history
        await client.Protocol.SendChatHistory(client, _chatHistory.ToArray(), ct);

        var clientData = new CollabVMUserData {
            Username = client.Username!,
            Rank = client.Rank
        };
        await Task.WhenAll(Clients.Where(u => u != client).Select(user => user.Protocol.SendAddUser(user, [clientData], ct)));
    }

    public async Task RemoveUser(CollabVMClientConnection client, bool shuttingDown, CancellationToken ct) {
        this._clients.Remove(client);

        if (!shuttingDown) {
            await Task.WhenAll(Clients.Select(c => c.Protocol.SendRemoveUser(c, client.Username!, ct)));
        }
    }

    public async Task SendChatMessage(CollabVMClientConnection client, string message, CancellationToken ct = default) {
        if (message.Length == 0) {
            return;
        }
        if (message.Length > Configuration.MaxChatMessageLength) {
            message = message[..(int)Configuration.MaxChatMessageLength];
        }

        var msg = new CollabVMChatMessage {
            Username = client.Username!,
            Message = message
        };
        _chatHistory.Push(msg);
        await Task.WhenAll(Clients.Select(c => c.Protocol.SendChatMessage(c, msg, ct)));
    }
}
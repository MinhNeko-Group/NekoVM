using CollabVM.Server.Connection;
using CollabVM.Server.Identity;
using CollabVM.Server.Node;
using CollabVM.Server.Types;
using Microsoft.Extensions.DependencyInjection;

namespace CollabVM.Server.ProtocolLayer;

public class ProtocolMessageHandler : IProtocolMessageHandler {
    private readonly IServiceProvider _serviceProvider;
    public ProtocolMessageHandler(IServiceProvider serviceProvider) {
        _serviceProvider = serviceProvider;
    }

    public Task OnNop(CollabVMClientConnection client, CancellationToken ct = default) {
        client.NopTimeout.NopReceived();
        return Task.CompletedTask;
    }

    public async Task OnList(CollabVMClientConnection client, CancellationToken ct = default) {
        var nodeManager = _serviceProvider.GetRequiredService<ICollabVMNodeManager>();

        var list = nodeManager.ListNodes().Select(n => new CollabVMListNode {
            Id = n.Configuration.Id!,
            DisplayName = n.Configuration.DisplayName!,
            Thumbnail = Array.Empty<byte>()
        }).ToArray();

        await client.Protocol.SendList(client, list, ct);
    }

    public async Task OnRename(CollabVMClientConnection client, string? username, CancellationToken ct = default) {
        if (client.Node != null) {
            await client.Node.RenameUser(client, username, ct);
        } else {
            var identityProvider = _serviceProvider.GetRequiredService<ICollabVMIdentityProvider>();
            if (username == null || await identityProvider.CanRename(client, username) != CollabVMRenameStatus.Success) {
                client.AssignGuestUsername();
            } else {
                client.Username = username;
            }

            await client.Protocol.SendClientRenamed(client, client.Username!, CollabVMRenameStatus.Success, ct);
        }
    }

    public async Task OnConnect(CollabVMClientConnection client, string vm, CancellationToken ct = default) {
        var nodeManager = _serviceProvider.GetRequiredService<ICollabVMNodeManager>();

        var node = nodeManager.GetNode(vm);

        if (node != null) {
            await node.AddUser(client, ct);
        } else {
            await client.Protocol.SendConnectFailResponse(client, ct);
        }
    }

    public async Task OnChat(CollabVMClientConnection client, string message, CancellationToken ct = default) {
        if (client.Node == null) {
            return;
        }

        await client.Node.SendChatMessage(client, message, ct);
    }
}
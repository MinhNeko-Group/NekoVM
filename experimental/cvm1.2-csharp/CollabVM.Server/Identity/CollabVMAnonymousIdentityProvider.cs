using System.Text.RegularExpressions;
using CollabVM.Server.Connection;
using CollabVM.Server.Types;

namespace CollabVM.Server.Identity;

/// <summary>
/// A simple identity provider for VMs without accounts. It allows any properly-formed username that is not taken on the current VM. Staff authenticate with a static password.
/// </summary>
public partial class CollabVMAnonymousIdentityProvider : ICollabVMIdentityProvider {
    [GeneratedRegex("^[a-zA-Z0-9 \\-_\\.]{3,20}$")]
    private static partial Regex ValidateUsernameRegex();
    public Task<CollabVMRenameStatus> CanRename(CollabVMClientConnection client, string requestedUsername) {
        // Check if username is taken on VM
        if (client.Node != null && client.Node.Clients.Any(c => c.Username!.Equals(requestedUsername, StringComparison.OrdinalIgnoreCase))) {
            return Task.FromResult(CollabVMRenameStatus.UsernameTaken);
        }
        // Validate username
        if (requestedUsername.StartsWith(' ') || requestedUsername.EndsWith(' ') || !ValidateUsernameRegex().IsMatch(requestedUsername)) {
            return Task.FromResult(CollabVMRenameStatus.UsernameInvalid);
        }

        return Task.FromResult(CollabVMRenameStatus.Success);
    }

    public Task HandleLogin(CollabVMClientConnection client, string token) {
        // This provider does not use the login opcode at all
        return Task.CompletedTask;
    }

    public Task HandlePassword(CollabVMClientConnection client, string password) {
        // TODO
        return Task.CompletedTask;
    }
}
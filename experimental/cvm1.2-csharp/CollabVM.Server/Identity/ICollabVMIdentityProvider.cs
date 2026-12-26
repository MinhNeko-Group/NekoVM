using CollabVM.Server.Connection;
using CollabVM.Server.Types;

namespace CollabVM.Server.Identity;

public interface ICollabVMIdentityProvider {
    public Task<CollabVMRenameStatus> CanRename(CollabVMClientConnection client, string requestedUsername);
    public Task HandleLogin(CollabVMClientConnection client, string token);
    public Task HandlePassword(CollabVMClientConnection client, string password);
}
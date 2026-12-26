using Microsoft.Extensions.DependencyInjection;

namespace CollabVM.Server.ProtocolLayer;

public interface ICollabVMProtocolFactory {
    public ICollabVMProtocol? GetCollabVMProtocol(IList<string> protocols, IServiceScope serviceScope);
}

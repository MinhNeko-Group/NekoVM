using System.Collections.ObjectModel;
using Microsoft.Extensions.DependencyInjection;

namespace CollabVM.Server.ProtocolLayer;

public class CollabVMProtocolFactory : ICollabVMProtocolFactory {
    public static readonly ReadOnlyDictionary<string, Type> WebSocketProtocols = new Dictionary<string, Type> {
        { "guacamole", typeof(CollabVMGuacamoleProtocol) }
    }.AsReadOnly();

    public ICollabVMProtocol? GetCollabVMProtocol(IList<string> protocols, IServiceScope serviceScope) {
        var selectedProtocol = protocols.FirstOrDefault(p => WebSocketProtocols.ContainsKey(p));

        if (selectedProtocol == null) {
            return null;
        }

        var protocolType = WebSocketProtocols[selectedProtocol];

        return (ICollabVMProtocol)serviceScope.ServiceProvider.GetRequiredService(protocolType);
    }
}

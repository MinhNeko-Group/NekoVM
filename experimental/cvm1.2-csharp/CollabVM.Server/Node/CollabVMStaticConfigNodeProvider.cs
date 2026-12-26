
using Microsoft.Extensions.Configuration;

namespace CollabVM.Server.Node;

public class CollabVMStaticConfigNodeProvider : ICollabVMNodeProvider {
    private readonly IConfiguration _configuration;
    public CollabVMStaticConfigNodeProvider(IConfiguration configuration) {
        _configuration = configuration;
    }
    public Task<IEnumerable<CollabVMNodeConfiguration>> GetNodes() {
        var section = _configuration.GetRequiredSection("VMs");
        var vms = section.Get<CollabVMNodeConfiguration[]>()
            ?? [];

        return Task.FromResult<IEnumerable<CollabVMNodeConfiguration>>(vms);
    }
}

using Microsoft.Extensions.Logging;

namespace CollabVM.Server.Node;

public class CollabVMNodeManager : ICollabVMNodeManager {
    private readonly ICollabVMNodeProvider _nodeProvider;
    private readonly ILogger<CollabVMNodeManager> _logger;
    private readonly Dictionary<string, ICollabVMNode> _nodes;
    private readonly IServiceProvider _serviceProvider;
    public CollabVMNodeManager(ICollabVMNodeProvider nodeProvider, ILogger<CollabVMNodeManager> logger, IServiceProvider serviceProvider) {
        _nodeProvider = nodeProvider;
        _logger = logger;
        _nodes = new();
        _serviceProvider = serviceProvider;
    }

    public ICollabVMNode? GetNode(string nodeId) {
        return _nodes.GetValueOrDefault(nodeId);
    }

    public ICollabVMNode[] ListNodes() {
        return this._nodes.Values.ToArray();
    }

    public async Task StartAll() {
        var nodeConfigs = await _nodeProvider.GetNodes();

        foreach (var nodeConfig in nodeConfigs) {
            if (nodeConfig.Id == null) {
                throw new InvalidOperationException("Node ID was null.");
            }
            if (_nodes.ContainsKey(nodeConfig.Id)) {
                throw new InvalidOperationException($"Tried to add node with duplicate key {nodeConfig.Id}");
            }
            _logger.LogDebug("Starting VM {id}", nodeConfig.Id);
            var node = new CollabVMNode(nodeConfig, _serviceProvider);
            _nodes.Add(nodeConfig.Id, node);
            _logger.LogInformation("Started VM {id}", nodeConfig.Id);
        }
    }

    public Task StopAll() {
        foreach (var node in _nodes) {
            node.Value.Dispose();
            _nodes.Remove(node.Key);
        }
        return Task.CompletedTask;
    }
}
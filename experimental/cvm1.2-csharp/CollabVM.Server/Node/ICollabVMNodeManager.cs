namespace CollabVM.Server.Node;

public interface ICollabVMNodeManager {
    public Task StartAll();
    public Task StopAll();
    public ICollabVMNode[] ListNodes();
    public ICollabVMNode? GetNode(string nodeId);
}

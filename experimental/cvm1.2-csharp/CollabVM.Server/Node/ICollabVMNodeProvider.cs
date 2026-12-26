namespace CollabVM.Server.Node;

public interface ICollabVMNodeProvider {
    public Task<IEnumerable<CollabVMNodeConfiguration>> GetNodes();
}
namespace CollabVM.Server.Types;

public class CollabVMListNode {
    public required string Id { get; set; }
    public required string DisplayName { get; set; }
    public required byte[] Thumbnail { get; set; }
}
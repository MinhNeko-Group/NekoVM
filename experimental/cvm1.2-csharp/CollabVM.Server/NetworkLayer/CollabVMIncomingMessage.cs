namespace CollabVM.Server.NetworkLayer;

public class CollabVMIncomingMessage {
    public bool IsBinary { get; set; }
    public string? Text { get; set; }
    public Memory<byte>? Bytes { get; set; }
}

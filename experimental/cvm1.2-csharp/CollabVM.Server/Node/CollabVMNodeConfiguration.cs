namespace CollabVM.Server.Node;

public class CollabVMNodeConfiguration {
    public string? Id { get; set; }
    public string? DisplayName { get; set; }
    public string? Motd { get; set; }
    public uint MaxChatMessageLength { get; set; }
    public uint TurnLength { get; set; }
    public uint VoteLength { get; set; }
    public uint VoteCooldownLength { get; set; }
    public bool TurnsEnabled { get; set; }
}

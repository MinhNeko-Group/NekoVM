namespace Computernewb.CollabVM.Server.Http;

// client->server messages
public abstract record ClientMessage
{
	public string Type { get; init; }

	protected ClientMessage(string type)
	{
		Type = type;
	}
}

public sealed record ListVmsMessage() : ClientMessage("list_vms");

public sealed record ConnectVmMessage() : ClientMessage("connect_vm")
{
	public string VmId { get; init; } = "";
}

public sealed record StartStreamMessage() : ClientMessage("start_stream")
{
	public string VmId { get; init; } = "";
}

public sealed record StopStreamMessage() : ClientMessage("stop_stream");

public sealed record QueueJoinMessage() : ClientMessage("queue_join")
{
	public string VmId { get; init; } = "";
}

public sealed record QueueLeaveMessage() : ClientMessage("queue_leave")
{
	public string VmId { get; init; } = "";
}

public sealed record MouseEventMessage() : ClientMessage("mouse")
{
	public string VmId { get; init; } = "";
	public int X { get; init; }
	public int Y { get; init; }
	public int Buttons { get; init; }
}

public sealed record KeyEventMessage() : ClientMessage("key")
{
	public string VmId { get; init; } = "";
	public int Keysym { get; init; }
	public bool Down { get; init; }
}

public sealed record AudioEnableMessage() : ClientMessage("audio_enable")
{
	public string VmId { get; init; } = "";
	public bool Enabled { get; init; }
}

public sealed record AuthMessage() : ClientMessage("auth")
{
	public string Token { get; init; } = "";
}

// server->client messages
public abstract record ServerMessage
{
	public string Type { get; init; }

	protected ServerMessage(string type)
	{
		Type = type;
	}
}

public sealed record VmListMessage() : ServerMessage("vm_list")
{
	public List<VmInfo> Vms { get; init; } = new();
}

public sealed record VmInfo
{
	public string Id { get; init; } = "";
	public string Name { get; init; } = "";
	public string Description { get; init; } = "";
	public string Owner { get; init; } = "";
	public string Domain { get; init; } = "";
	public string Status { get; init; } = "";
}

public sealed record VmStatusMessage() : ServerMessage("vm_status")
{
	public string VmId { get; init; } = "";
	public string Status { get; init; } = "";
	public string? Detail { get; init; }
}

public sealed record ConnectedMessage() : ServerMessage("connected")
{
	public string VmId { get; init; } = "";
}

public sealed record GuestInfoMessage() : ServerMessage("guest")
{
	public string Id { get; init; } = "";
	public string Name { get; init; } = "";
}

public sealed record QueueUpdateMessage() : ServerMessage("queue_update")
{
	public string VmId { get; init; } = "";
	public string? CurrentId { get; init; }
	public List<GuestInfoMessage> Queue { get; init; } = new();
	public List<GuestInfoMessage> Users { get; init; } = new();
	public string? State { get; init; }
	public int? TurnTimeMs { get; init; }
	public int? CurrentTurnTimeMs { get; init; }
}

public sealed record TurnMessage() : ServerMessage("turn")
{
	public string VmId { get; init; } = "";
	public string UserId { get; init; } = "";
	public bool Active { get; init; }
}

public sealed record FrameMessage() : ServerMessage("frame")
{
	public string VmId { get; init; } = "";
	public int X { get; init; }
	public int Y { get; init; }
	public int Width { get; init; }
	public int Height { get; init; }
	public string DataUrl { get; init; } = "";
}

public sealed record AudioFrameMessage() : ServerMessage("audio")
{
	public string VmId { get; init; } = "";
	public string Codec { get; init; } = "opus";
	public string Data { get; init; } = "";
}

public sealed record ResizeMessage() : ServerMessage("resize")
{
	public string VmId { get; init; } = "";
	public int Width { get; init; }
	public int Height { get; init; }
}

public sealed record ErrorMessage() : ServerMessage("error")
{
	public string Error { get; init; } = "";
	public int? RetryMs { get; init; }
}

public sealed record AuthResultMessage() : ServerMessage("auth")
{
	public bool Ok { get; init; }
	public string? UserId { get; init; }
	public string? Username { get; init; }
	public List<string>? Permissions { get; init; }
	public string? Error { get; init; }
}

public sealed record TurnAdminMessage() : ClientMessage("turn_admin")
{
	public string VmId { get; init; } = "";
	public string Action { get; init; } = "";
}

public sealed record ChatSendMessage() : ClientMessage("chat")
{
	public string VmId { get; init; } = "";
	public string Message { get; init; } = "";
}

public sealed record ChatBroadcastMessage() : ServerMessage("chat")
{
	public string VmId { get; init; } = "";
	public string UserId { get; init; } = "";
	public string Username { get; init; } = "";
	public string Message { get; init; } = "";
}

namespace Computernewb.CollabVM.Server.Http;

public sealed partial class WebSocketHandler
{
	private async Task HandleChatAsync(WebSocketClient client, ChatSendMessage msg, CancellationToken ct)
	{
		if (!client.HasPermission(PermVmChat))
		{
			await client.SendAsync(new ErrorMessage { Error = "forbidden" }, ct);
			return;
		}

		if (string.IsNullOrWhiteSpace(msg.VmId) || client.ConnectedVmId != msg.VmId)
		{
			return;
		}

		var text = msg.Message?.Trim() ?? "";
		if (string.IsNullOrEmpty(text) || text.Length > 500)
		{
			return;
		}

		await BroadcastToVmAsync(
			msg.VmId,
			new ChatBroadcastMessage
			{
				VmId = msg.VmId,
				UserId = client.EffectiveId,
				Username = client.DisplayName,
				Message = text,
			}
		);
	}
}

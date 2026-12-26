using Computernewb.CollabVM.Server.Auth;

namespace Computernewb.CollabVM.Server.Http;

public sealed partial class WebSocketHandler
{
	private const string PermVmTurn = "vm.turn";
	private const string PermVmManageTurns = "vm.manage_turns";
	private const string PermVmBypassRateLimit = "vm.bypass_ratelimit";
	private const string PermVmChat = "vm.chat";

	private async Task HandleAuthAsync(WebSocketClient client, AuthMessage msg, CancellationToken ct)
	{
		if (client.IsAuthenticated)
		{
			await client.SendAsync(new AuthResultMessage { Ok = false, Error = "already_authenticated" }, ct);
			return;
		}

		if (string.IsNullOrWhiteSpace(msg.Token))
		{
			await client.SendAsync(new AuthResultMessage { Ok = false, Error = "missing_token" }, ct);
			return;
		}

		try
		{
			if (TryHandleDevToken(client, msg.Token))
			{
				await client.SendAsync(
					new AuthResultMessage
					{
						Ok = true,
						UserId = client.UserId,
						Username = client.Username,
						Permissions = client.GetPermissionList(),
					},
					ct
				);
				return;
			}

			await client.SendAsync(new AuthResultMessage { Ok = false, Error = "auth_not_implemented" }, ct);
			await CloseClientAsync(client, "auth_failed");
		}
		catch (Exception ex)
		{
			Console.Error.WriteLine($"[ws] auth error: {ex.Message}");
			await client.SendAsync(new AuthResultMessage { Ok = false, Error = "auth_error" }, ct);
			await CloseClientAsync(client, "auth_error");
		}
	}

	private static async Task CloseClientAsync(WebSocketClient client, string reason)
	{
		try
		{
			if (client.Socket.State == System.Net.WebSockets.WebSocketState.Open)
			{
				await client.Socket.CloseAsync(
					System.Net.WebSockets.WebSocketCloseStatus.PolicyViolation,
					reason,
					CancellationToken.None
				);
			}
		}
		catch
		{
			// ignore
		}
	}

	private static bool TryHandleDevToken(WebSocketClient client, string token)
	{
		if (!IsDebugModeEnabled() || string.IsNullOrWhiteSpace(token))
		{
			return false;
		}

		if (token == "admin")
		{
			client.IsAuthenticated = true;
			client.UserId = "admin";
			client.Username = "admin";
			client.SetPermissions([
				new Permission { Scope = PermissionScope.VM, Id = "turn" },
				new Permission { Scope = PermissionScope.VM, Id = "manage_turns" },
				new Permission { Scope = PermissionScope.VM, Id = "bypass_ratelimit" },
				new Permission { Scope = PermissionScope.VM, Id = "chat" },
			]);
			return true;
		}

		if (token == "user")
		{
			client.IsAuthenticated = true;
			client.UserId = "user";
			client.Username = "user";
			client.SetPermissions([
				new Permission { Scope = PermissionScope.VM, Id = "turn" },
				new Permission { Scope = PermissionScope.VM, Id = "chat" },
			]);
			return true;
		}

		if (token == "guest")
		{
			client.IsAuthenticated = true;
			client.UserId = "guest";
			client.Username = "guest";
			client.SetPermissions([]);
			return true;
		}

		return false;
	}

	private static bool IsDebugModeEnabled()
	{
		var devAuth = Environment.GetEnvironmentVariable("COLLABVM_DEV_AUTH");
		if (
			string.Equals(devAuth, "1", StringComparison.OrdinalIgnoreCase)
			|| string.Equals(devAuth, "true", StringComparison.OrdinalIgnoreCase)
		)
		{
			return true;
		}

		var value = Environment.GetEnvironmentVariable("DEBUG_MODE");
		return string.Equals(value, "1", StringComparison.OrdinalIgnoreCase)
			|| string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
	}
}

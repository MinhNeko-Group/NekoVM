using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Computernewb.CollabVM.Server.Auth;
using Computernewb.CollabVM.Server.Core;
using Computernewb.CollabVM.Server.Rpc;

namespace Computernewb.CollabVM.Server.Http;

public sealed partial class WebSocketHandler
{
	private readonly IVmRegistry _vms;
	private readonly INodeWorkerControl _rpc;
	private readonly string? _nodeHostname;
	private readonly ConcurrentDictionary<string, WebSocketClient> _clients = new();
	private readonly ConcurrentDictionary<string, TurnQueue<WebSocketClient>> _turns = new();
	private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, RateLimiter.State>> _turnLimits = new();
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
		PropertyNameCaseInsensitive = true,
	};

	public WebSocketHandler(IVmRegistry vms, INodeWorkerControl rpc, string? nodeHostname = null)
	{
		_vms = vms;
		_rpc = rpc;
		_nodeHostname = nodeHostname;
	}

	public async Task HandleAsync(WebSocket socket, string remoteIp, CancellationToken ct)
	{
		var client = new WebSocketClient(socket, remoteIp);
		_clients.TryAdd(client.Id, client);

		using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, client.ConnectionCts.Token);
		var linkedCt = linkedCts.Token;

		try
		{
			var buffer = new byte[8192];
			while (!linkedCt.IsCancellationRequested && socket.State == WebSocketState.Open)
			{
				using var ms = new MemoryStream();
				WebSocketReceiveResult result;
				do
				{
					result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), linkedCt);
					if (result.MessageType == WebSocketMessageType.Close)
					{
						await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "closed", CancellationToken.None);
						return;
					}
					if (result.MessageType == WebSocketMessageType.Text)
						ms.Write(buffer, 0, result.Count);
				} while (!result.EndOfMessage);

				if (ms.Length > 0)
					await HandleMessageAsync(client, Encoding.UTF8.GetString(ms.ToArray()), linkedCt);
			}
		}
		catch (OperationCanceledException)
		{
			// shutting down or disconnected
		}
		catch (WebSocketException ex)
		{
			Console.Error.WriteLine($"[ws] error: {ex.Message}");
		}
		finally
		{
			var connectedVmId = client.ConnectedVmId;
			_clients.TryRemove(client.Id, out _);
			CleanupClientTurnLimits(client);
			StopStream(client);
			StopAudio(client);
			RemoveClientFromTurns(client);
			if (!string.IsNullOrWhiteSpace(connectedVmId))
			{
				await SendQueueUpdateAsync(connectedVmId, CancellationToken.None);
			}
			client.ConnectionCts.Dispose();
			if (socket.State == WebSocketState.Open)
			{
				try
				{
					await socket.CloseAsync(WebSocketCloseStatus.InternalServerError, "error", CancellationToken.None);
				}
				catch
				{
					// ignore
				}
			}
			socket.Dispose();
		}
	}

	public async Task BroadcastVmStatusAsync(string vmId, string status, string? detail)
	{
		var msg = new VmStatusMessage
		{
			VmId = vmId,
			Status = status,
			Detail = detail,
		};

		await BroadcastAsync(msg);
	}

	private async Task HandleMessageAsync(WebSocketClient client, string json, CancellationToken ct)
	{
		try
		{
			using var doc = JsonDocument.Parse(json);
			if (!doc.RootElement.TryGetProperty("type", out var typeElement))
			{
				await client.SendAsync(new ErrorMessage { Error = "missing_type" }, ct);
				return;
			}

			var type = typeElement.GetString();
			switch (type)
			{
				case "list_vms":
					await HandleListVmsAsync(client, ct);
					break;

				case "connect_vm":
					var msg = JsonSerializer.Deserialize<ConnectVmMessage>(json, JsonOptions);
					if (msg != null)
					{
						await HandleConnectVmAsync(client, msg.VmId, ct);
					}
					break;

				case "queue_join":
					var joinMsg = JsonSerializer.Deserialize<QueueJoinMessage>(json, JsonOptions);
					if (joinMsg != null)
					{
						await HandleQueueJoinAsync(client, joinMsg.VmId, ct);
					}
					break;

				case "queue_leave":
					var leaveMsg = JsonSerializer.Deserialize<QueueLeaveMessage>(json, JsonOptions);
					if (leaveMsg != null)
					{
						await HandleQueueLeaveAsync(client, leaveMsg.VmId, ct);
					}
					break;

				case "mouse":
					var mouseMsg = JsonSerializer.Deserialize<MouseEventMessage>(json, JsonOptions);
					if (mouseMsg != null)
					{
						await HandleMouseEventAsync(client, mouseMsg, ct);
					}
					break;

				case "key":
					var keyMsg = JsonSerializer.Deserialize<KeyEventMessage>(json, JsonOptions);
					if (keyMsg != null)
					{
						await HandleKeyEventAsync(client, keyMsg, ct);
					}
					break;

				case "audio_enable":
					var audioMsg = JsonSerializer.Deserialize<AudioEnableMessage>(json, JsonOptions);
					if (audioMsg != null)
					{
						await HandleAudioEnableAsync(client, audioMsg, ct);
					}
					break;

				case "auth":
					var authMsg = JsonSerializer.Deserialize<AuthMessage>(json, JsonOptions);
					if (authMsg != null)
					{
						await HandleAuthAsync(client, authMsg, ct);
					}
					break;

				case "turn_admin":
					var adminMsg = JsonSerializer.Deserialize<TurnAdminMessage>(json, JsonOptions);
					if (adminMsg != null)
					{
						await HandleTurnAdminAsync(client, adminMsg, ct);
					}
					break;

				case "chat":
					var chatMsg = JsonSerializer.Deserialize<ChatSendMessage>(json, JsonOptions);
					if (chatMsg != null)
					{
						await HandleChatAsync(client, chatMsg, ct);
					}
					break;

				case "start_stream":
					var startMsg = JsonSerializer.Deserialize<StartStreamMessage>(json, JsonOptions);
					if (startMsg != null)
					{
						await StartStreamAsync(client, startMsg.VmId, ct);
					}
					break;

				case "stop_stream":
					StopStream(client);
					break;

				default:
					await client.SendAsync(new ErrorMessage { Error = $"unknown_type: {type}" }, ct);
					break;
			}
		}
		catch (Exception ex)
		{
			Console.Error.WriteLine($"[ws] message error: {ex.Message}");
			await client.SendAsync(new ErrorMessage { Error = "invalid_message" }, ct);
		}
	}

	private async Task HandleListVmsAsync(WebSocketClient client, CancellationToken ct)
	{
		var vms = _vms.GetAll()
			.Select(vm => new VmInfo
			{
				Id = vm.Config.Id,
				Name = vm.Config.Name,
				Description = vm.Config.Description,
				Owner = vm.Config.Owner,
				Domain = vm.Config.Domain,
				Status = vm.Status,
			})
			.ToList();

		await client.SendAsync(new VmListMessage { Vms = vms }, ct);
	}

	private async Task HandleConnectVmAsync(WebSocketClient client, string vmId, CancellationToken ct)
	{
		if (!_vms.Contains(vmId))
		{
			await client.SendAsync(new ErrorMessage { Error = "vm_not_found" }, ct);
			return;
		}

		var previousVmId = client.ConnectedVmId;
		client.ConnectedVmId = vmId;
		await client.SendAsync(new ConnectedMessage { VmId = vmId }, ct);
		await client.SendAsync(new GuestInfoMessage { Id = client.EffectiveId, Name = client.DisplayName }, ct);
		if (!string.IsNullOrWhiteSpace(previousVmId) && previousVmId != vmId)
		{
			await SendQueueUpdateAsync(previousVmId, ct);
		}
		await SendQueueUpdateAsync(vmId, ct);
		await StartStreamAsync(client, vmId, ct);
	}

	private async Task HandleMouseEventAsync(WebSocketClient client, MouseEventMessage msg, CancellationToken ct)
	{
		if (!client.HasPermission(PermVmTurn))
		{
			return;
		}

		if (
			client.ConnectedVmId != msg.VmId
			|| !_turns.TryGetValue(msg.VmId, out var turnQueue)
			|| turnQueue.CurrentTurn != client
		)
		{
			return;
		}

		await _rpc.TrySendControlAsync(
			msg.VmId,
			new Common.Rpc.NodeWorker.ControlCommand
			{
				VmId = msg.VmId,
				Mouse = new Common.Rpc.NodeWorker.MouseEvent
				{
					X = msg.X,
					Y = msg.Y,
					Buttons = (uint)msg.Buttons,
				},
			},
			ct
		);
	}

	private async Task HandleKeyEventAsync(WebSocketClient client, KeyEventMessage msg, CancellationToken ct)
	{
		if (!client.HasPermission(PermVmTurn))
		{
			return;
		}

		if (
			client.ConnectedVmId != msg.VmId
			|| !_turns.TryGetValue(msg.VmId, out var turnQueue)
			|| turnQueue.CurrentTurn != client
		)
		{
			return;
		}

		await _rpc.TrySendControlAsync(
			msg.VmId,
			new Common.Rpc.NodeWorker.ControlCommand
			{
				VmId = msg.VmId,
				Key = new Common.Rpc.NodeWorker.KeyboardEvent { Keysym = (uint)msg.Keysym, Pressed = msg.Down },
			},
			ct
		);
	}

	private async Task HandleAudioEnableAsync(WebSocketClient client, AudioEnableMessage msg, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(msg.VmId))
		{
			return;
		}

		if (msg.Enabled)
		{
			await StartAudioAsync(client, msg.VmId, ct);
		}
		else
		{
			StopAudio(client);
		}
	}

	private async Task BroadcastAsync(ServerMessage message)
	{
		var tasks = new List<Task>();
		foreach (var client in _clients.Values)
		{
			if (client.Socket.State == WebSocketState.Open)
			{
				tasks.Add(client.SendAsync(message, CancellationToken.None));
			}
		}

		await Task.WhenAll(tasks);
	}

	private async Task BroadcastToVmAsync(string vmId, ServerMessage message)
	{
		var tasks = new List<Task>();
		foreach (var client in _clients.Values)
		{
			if (client.Socket.State == WebSocketState.Open && client.ConnectedVmId == vmId)
			{
				tasks.Add(client.SendAsync(message, CancellationToken.None));
			}
		}

		await Task.WhenAll(tasks);
	}

	private sealed class WebSocketClient
	{
		public WebSocket Socket { get; }
		public string Id { get; } = Guid.NewGuid().ToString("N");
		public string? UserId { get; set; }
		public string? Username { get; set; }
		public bool IsAuthenticated { get; set; }
		private HashSet<string> _permissions = new(StringComparer.Ordinal);
		public string DisplayName => !string.IsNullOrWhiteSpace(Username) ? Username : $"Guest{Id[..6]}";
		public string EffectiveId => !string.IsNullOrWhiteSpace(UserId) ? UserId : Id;
		public string? ConnectedVmId { get; set; }
		public CancellationTokenSource? StreamCts { get; set; }
		public VmFrameSubscription? FrameSubscription { get; set; }
		public CancellationTokenSource? AudioCts { get; set; }
		public VmAudioSubscription? AudioSubscription { get; set; }
		public string RemoteIp { get; }
		public CancellationTokenSource ConnectionCts { get; } = new();
		private readonly SemaphoreSlim _sendLock = new(1, 1);

		public WebSocketClient(WebSocket socket, string remoteIp)
		{
			Socket = socket;
			RemoteIp = remoteIp;
		}

		public async Task SendAsync(ServerMessage message, CancellationToken ct)
		{
			await _sendLock.WaitAsync(ct);
			try
			{
				if (Socket.State != WebSocketState.Open)
				{
					return;
				}
				var json = JsonSerializer.Serialize(message, message.GetType(), JsonOptions);
				var bytes = Encoding.UTF8.GetBytes(json);
				await Socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct);
			}
			catch (ObjectDisposedException)
			{
				// ignore
			}
			catch (WebSocketException)
			{
				// ignore
			}
			finally
			{
				_sendLock.Release();
			}
		}

		public bool HasPermission(string key)
		{
			return _permissions.Contains(key);
		}

		public void SetPermissions(IEnumerable<Permission> permissions)
		{
			var set = new HashSet<string>(StringComparer.Ordinal);
			foreach (var p in permissions)
			{
				var scope = p.Scope switch
				{
					PermissionScope.System => "system",
					PermissionScope.Domain => "domain",
					PermissionScope.VM => "vm",
					_ => "unknown",
				};
				set.Add($"{scope}.{p.Id}");
			}
			_permissions = set;
		}

		public List<string> GetPermissionList()
		{
			return _permissions.Order(StringComparer.Ordinal).ToList();
		}
	}
}

using System.Collections.Concurrent;
using Computernewb.CollabVM.Server.Core;

namespace Computernewb.CollabVM.Server.Http;

public sealed partial class WebSocketHandler
{
	private async Task HandleQueueJoinAsync(WebSocketClient client, string vmId, CancellationToken ct)
	{
		if (!client.HasPermission(PermVmTurn))
		{
			await client.SendAsync(new ErrorMessage { Error = "auth_required" }, ct);
			return;
		}

		if (!_vms.Contains(vmId))
		{
			await client.SendAsync(new ErrorMessage { Error = "vm_not_found" }, ct);
			return;
		}

		if (!BypassTurnRateLimit(client) && !TryTakeTurnRateLimit(vmId, client, out var cooldown))
		{
			await client.SendAsync(
				new ErrorMessage
				{
					Error = "turn_rate_limited",
					RetryMs = (int)Math.Max(0, cooldown.TotalMilliseconds),
				},
				ct
			);
			return;
		}

		var queue = GetOrCreateTurnQueue(vmId);
		queue.Add(client);
	}

	private Task HandleQueueLeaveAsync(WebSocketClient client, string vmId, CancellationToken ct)
	{
		if (_turns.TryGetValue(vmId, out var queue))
			queue.Remove(client);
		return Task.CompletedTask;
	}

	private void CleanupClientTurnLimits(WebSocketClient client)
	{
		var key = client.EffectiveId;
		foreach (var perVm in _turnLimits.Values)
			perVm.TryRemove(key, out _);
	}

	private async Task SendQueueUpdateAsync(string vmId, CancellationToken ct)
	{
		var users = GetConnectedUsers(vmId);
		if (!_turns.TryGetValue(vmId, out var turnQueue))
		{
			await BroadcastToVmAsync(
				vmId,
				new QueueUpdateMessage
				{
					VmId = vmId,
					CurrentId = null,
					Queue = new List<GuestInfoMessage>(),
					Users = users,
					State = QueueState.Paused.ToString(),
					TurnTimeMs = 0,
					CurrentTurnTimeMs = 0,
				}
			);
			return;
		}

		List<GuestInfoMessage> queue;
		string? currentId;
		queue = turnQueue
			.ToArray()
			.Select(c => new GuestInfoMessage { Id = c.EffectiveId, Name = c.DisplayName })
			.ToList();
		currentId = turnQueue.CurrentTurn?.EffectiveId;

		await BroadcastToVmAsync(
			vmId,
			new QueueUpdateMessage
			{
				VmId = vmId,
				CurrentId = currentId,
				Queue = queue,
				Users = users,
				State = turnQueue.State.ToString(),
				TurnTimeMs = (int)turnQueue.TurnTimeSeconds * 1000,
				CurrentTurnTimeMs = (int)turnQueue.CurrentTurnTimeSeconds * 1000,
			}
		);
	}

	private List<GuestInfoMessage> GetConnectedUsers(string vmId)
	{
		return _clients
			.Values.Where(c => c.ConnectedVmId == vmId)
			.Select(c => new GuestInfoMessage { Id = c.EffectiveId, Name = c.DisplayName })
			.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
			.ToList();
	}

	private void RemoveClientFromTurns(WebSocketClient client)
	{
		foreach (var kvp in _turns)
		{
			kvp.Value.Remove(client);
		}
	}

	private TurnQueue<WebSocketClient> GetOrCreateTurnQueue(string vmId)
	{
		return _turns.GetOrAdd(
			vmId,
			id =>
			{
				var turnTime = _vms.TryGet(id, out var vm) ? vm.Config.TurnTimeSeconds : 18u;
				var queue = new TurnQueue<WebSocketClient>(turnTime);
				queue.QueueChanged += (_, _) => _ = SendQueueUpdateAsync(id, CancellationToken.None);
				queue.TurnChanged += (_, e) =>
				{
					if (e.Previous != null)
					{
						_ = BroadcastToVmAsync(
							id,
							new TurnMessage
							{
								VmId = id,
								UserId = e.Previous.EffectiveId,
								Active = false,
							}
						);
					}

					if (e.Current != null)
					{
						_ = BroadcastToVmAsync(
							id,
							new TurnMessage
							{
								VmId = id,
								UserId = e.Current.EffectiveId,
								Active = true,
							}
						);
					}
				};
				return queue;
			}
		);
	}

	private async Task HandleTurnAdminAsync(WebSocketClient client, TurnAdminMessage msg, CancellationToken ct)
	{
		if (!client.HasPermission(PermVmManageTurns))
		{
			await client.SendAsync(new ErrorMessage { Error = "forbidden" }, ct);
			return;
		}

		if (string.IsNullOrWhiteSpace(msg.VmId))
		{
			await client.SendAsync(new ErrorMessage { Error = "missing_vm" }, ct);
			return;
		}

		var queue = GetOrCreateTurnQueue(msg.VmId);
		switch (msg.Action)
		{
			case "end_turn":
				queue.NextTurn();
				break;
			case "bypass":
				queue.BypassQueue(client);
				break;
			case "indefinite":
				queue.IndefiniteTurn(client);
				break;
			case "clear":
				queue.Clear();
				break;
			default:
				await client.SendAsync(new ErrorMessage { Error = "unknown_action" }, ct);
				break;
		}
	}

	private bool BypassTurnRateLimit(WebSocketClient client)
	{
		return client.HasPermission(PermVmBypassRateLimit);
	}

	private bool TryTakeTurnRateLimit(string vmId, WebSocketClient client, out TimeSpan cooldown)
	{
		cooldown = TimeSpan.Zero;
		if (!_vms.TryGet(vmId, out var vm))
		{
			return true;
		}

		var limiter = new RateLimiter(
			Math.Max(1, vm.Config.TurnRateMaxEvents),
			TimeSpan.FromSeconds(Math.Max(1, vm.Config.TurnRateMaxRateSeconds)),
			TimeSpan.FromSeconds(Math.Max(1, vm.Config.TurnRateCooldownSeconds))
		);

		var perVm = _turnLimits.GetOrAdd(vmId, _ => new ConcurrentDictionary<string, RateLimiter.State>());
		var key = client.EffectiveId;
		var state = perVm.GetOrAdd(key, _ => new RateLimiter.State());
		return limiter.TryTake(state, out cooldown);
	}
}

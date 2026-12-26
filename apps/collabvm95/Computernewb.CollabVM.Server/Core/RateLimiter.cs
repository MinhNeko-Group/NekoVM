namespace Computernewb.CollabVM.Server.Core;

public sealed class RateLimiter
{
	private readonly int _maxEvents;
	private readonly TimeSpan _window;
	private readonly TimeSpan _cooldown;

	public RateLimiter(int maxEvents, TimeSpan window, TimeSpan cooldown)
	{
		_maxEvents = maxEvents;
		_window = window;
		_cooldown = cooldown;
	}

	public bool TryTake(State state, out TimeSpan cooldownLeft)
	{
		var now = DateTimeOffset.UtcNow;
		if (state.CooldownUntil > now)
		{
			cooldownLeft = state.CooldownUntil - now;
			return false;
		}

		state.Prune(now - _window);
		if (state.Count >= _maxEvents)
		{
			state.CooldownUntil = now + _cooldown;
			cooldownLeft = _cooldown;
			return false;
		}

		state.Add(now);
		cooldownLeft = TimeSpan.Zero;
		return true;
	}

	public sealed class State
	{
		private readonly Queue<DateTimeOffset> _events = new();
		public DateTimeOffset CooldownUntil { get; set; }
		public int Count => _events.Count;

		public void Add(DateTimeOffset when) => _events.Enqueue(when);

		public void Prune(DateTimeOffset cutoff)
		{
			while (_events.Count > 0 && _events.Peek() < cutoff)
			{
				_events.Dequeue();
			}
		}
	}
}

using Timer = System.Timers.Timer;

namespace Computernewb.CollabVM.Server.Core;

public enum QueueState
{
	Active,
	Paused,
	PausedSoleUser,
	PausedAdmin,
}

public sealed class TurnQueue<T> : IDisposable
	where T : class
{
	public uint TurnTimeSeconds => _turnTimeSeconds;
	public uint CurrentTurnTimeSeconds => _currentTurnSeconds;
	public T? CurrentTurn => _queue.Count > 0 ? _queue.Peek() : null;
	public int Count => _queue.Count;
	public QueueState State
	{
		get
		{
			if (_queue.Count == 0)
			{
				return QueueState.Paused;
			}
			if (_indefiniteTurn)
			{
				return QueueState.PausedAdmin;
			}
			return _queue.Count == 1 ? QueueState.PausedSoleUser : QueueState.Active;
		}
	}

	public event EventHandler? QueueChanged;
	public event EventHandler<TurnChangedEventArgs<T>>? TurnChanged;

	private readonly object _lock = new();
	private readonly Timer _tick;
	private Queue<T> _queue = new();
	private uint _turnTimeSeconds;
	private uint _currentTurnSeconds;
	private bool _indefiniteTurn;

	public TurnQueue(uint turnTimeSeconds)
	{
		_turnTimeSeconds = turnTimeSeconds == 0 ? 18u : turnTimeSeconds;
		_tick = new Timer(1000);
		_tick.AutoReset = true;
		_tick.Elapsed += (_, _) => Tick();
		QueueChanged += delegate { };
		TurnChanged += delegate { };
	}

	public void Add(T client)
	{
		lock (_lock)
		{
			if (_queue.Contains(client))
			{
				return;
			}

			var hadCurrent = _queue.Count > 0;
			_queue.Enqueue(client);
			if (!hadCurrent)
			{
				_currentTurnSeconds = _turnTimeSeconds;
				_tick.Start();
				RaiseTurnChanged(null, client);
			}
		}

		RaiseQueueChanged();
	}

	public void Remove(T client)
	{
		lock (_lock)
		{
			if (_queue.Count == 0 || !_queue.Contains(client))
			{
				return;
			}

			if (ReferenceEquals(_queue.Peek(), client))
			{
				NextTurnInternal();
				return;
			}

			_queue = new Queue<T>(_queue.Where(c => !ReferenceEquals(c, client)));
		}

		RaiseQueueChanged();
	}

	public void NextTurn()
	{
		lock (_lock)
		{
			NextTurnInternal();
		}
	}

	public void Clear()
	{
		lock (_lock)
		{
			_queue.Clear();
			_currentTurnSeconds = 0;
			_indefiniteTurn = false;
			_tick.Stop();
			RaiseTurnChanged(CurrentTurn, null);
		}

		RaiseQueueChanged();
	}

	public void BypassQueue(T client)
	{
		lock (_lock)
		{
			_indefiniteTurn = false;
			var others = _queue.Where(c => !ReferenceEquals(c, client)).ToArray();
			_queue.Clear();
			_queue.Enqueue(client);
			foreach (var o in others)
			{
				_queue.Enqueue(o);
			}
			_currentTurnSeconds = _turnTimeSeconds;
			_tick.Start();
			RaiseTurnChanged(null, client);
		}

		RaiseQueueChanged();
	}

	public void IndefiniteTurn(T client)
	{
		BypassQueue(client);
		_indefiniteTurn = true;
		_currentTurnSeconds = _turnTimeSeconds;
		RaiseQueueChanged();
	}

	public bool Contains(T client) => _queue.Contains(client);

	public int IndexOf(T client) => Array.IndexOf(_queue.ToArray(), client);

	public T[] ToArray() => _queue.ToArray();

	public void Dispose()
	{
		_tick.Dispose();
	}

	private void Tick()
	{
		lock (_lock)
		{
			if (_queue.Count <= 1 || _indefiniteTurn)
			{
				return;
			}

			if (_currentTurnSeconds > 0)
			{
				_currentTurnSeconds--;
			}

			if (_currentTurnSeconds == 0)
			{
				NextTurnInternal();
			}
		}
	}

	private void NextTurnInternal()
	{
		if (_queue.Count == 0)
		{
			return;
		}

		var previous = _queue.Dequeue();
		if (_indefiniteTurn)
		{
			_indefiniteTurn = false;
		}

		if (_queue.Count == 0)
		{
			_currentTurnSeconds = 0;
			_tick.Stop();
			RaiseTurnChanged(previous, null);
			RaiseQueueChanged();
			return;
		}

		_currentTurnSeconds = _turnTimeSeconds;
		_tick.Start();
		RaiseTurnChanged(previous, _queue.Peek());
		RaiseQueueChanged();
	}

	private void RaiseQueueChanged()
	{
		QueueChanged?.Invoke(this, EventArgs.Empty);
	}

	private void RaiseTurnChanged(T? previous, T? current)
	{
		TurnChanged?.Invoke(this, new TurnChangedEventArgs<T>(previous, current));
	}
}

public sealed class TurnChangedEventArgs<T> : EventArgs
	where T : class
{
	public TurnChangedEventArgs(T? previous, T? current)
	{
		Previous = previous;
		Current = current;
	}

	public T? Previous { get; }
	public T? Current { get; }
}

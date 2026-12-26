using Computernewb.CollabVM.Server.Core;
using Xunit;

namespace Computernewb.CollabVM.Server.Tests;

public sealed class TurnQueueTests
{
	private sealed class Client
	{
		public Client(string id) => Id = id;

		public string Id { get; }
	}

	[Fact]
	public void Add_FirstClientBecomesCurrent()
	{
		using var queue = new TurnQueue<Client>(turnTimeSeconds: 5);
		var a = new Client("a");

		queue.Add(a);

		Assert.Equal(a, queue.CurrentTurn);
		Assert.Equal(QueueState.PausedSoleUser, queue.State);
		Assert.Equal(1, queue.Count);
	}

	[Fact]
	public void NextTurn_RotatesQueue()
	{
		using var queue = new TurnQueue<Client>(turnTimeSeconds: 5);
		var a = new Client("a");
		var b = new Client("b");

		queue.Add(a);
		queue.Add(b);
		queue.NextTurn();

		Assert.Equal(b, queue.CurrentTurn);
		Assert.Equal(2, queue.Count);
	}

	[Fact]
	public void IndefiniteTurn_PausesQueue()
	{
		using var queue = new TurnQueue<Client>(turnTimeSeconds: 5);
		var a = new Client("a");
		var b = new Client("b");

		queue.Add(a);
		queue.Add(b);
		queue.IndefiniteTurn(a);

		Assert.Equal(a, queue.CurrentTurn);
		Assert.Equal(QueueState.PausedAdmin, queue.State);
	}
}

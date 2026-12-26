namespace Computernewb.CollabVM.NodeWorker.Hypervisors;

/// <summary>
/// Stub hypervisor for user-managed VMs. The VM process is owned by the user;
/// we only handle VNC streaming. Nothing to start, stop, or reset on our end.
/// </summary>
public sealed class ExternalHypervisor : IHypervisor
{
	public int? ExitCode => null;

	public Task<bool> StartAsync() => Task.FromResult(true);

	public Task StopAsync() => Task.CompletedTask;

	public async Task WaitForExitAsync(CancellationToken ct)
	{
		try
		{
			await Task.Delay(Timeout.Infinite, ct);
		}
		catch (OperationCanceledException) { }
	}

	public Task ResetAsync()
	{
		Console.WriteLine("[external] reset is not supported for user VMs");
		return Task.CompletedTask;
	}
}

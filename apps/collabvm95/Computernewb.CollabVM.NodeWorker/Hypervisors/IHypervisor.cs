using Computernewb.CollabVM.Common;

namespace Computernewb.CollabVM.NodeWorker.Hypervisors;

public interface IHypervisor
{
	int? ExitCode { get; }
	Task<bool> StartAsync();
	Task StopAsync();
	Task WaitForExitAsync(CancellationToken ct);
	Task ResetAsync();
}

public static class HypervisorFactory
{
	public static IHypervisor Create(VmConfig config) =>
		config.Hypervisor?.ToLowerInvariant() switch
		{
			null or "" or "qemu" => new QemuHypervisor(config),
			"external" => new ExternalHypervisor(),
			_ => throw new NotSupportedException($"unknown hypervisor: {config.Hypervisor}"),
		};
}

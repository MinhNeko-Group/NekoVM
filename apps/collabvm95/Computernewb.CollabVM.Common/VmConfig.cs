namespace Computernewb.CollabVM.Common;

public sealed class VmConfig
{
	public string Id { get; set; } = "";
	public string Name { get; set; } = "";
	public string Description { get; set; } = "";
	public string Owner { get; set; } = "CollabVM";
	public string VncEndpoint { get; set; } = "";
	public string Hypervisor { get; set; } = "qemu"; // Post-RTM feature: Support for VMWare, VirtualBox, Parallels etc?
	public string QemuPath { get; set; } = "qemu-system-x86_64";
	public string[] QemuArgs { get; set; } = Array.Empty<string>();
	public uint TurnTimeSeconds { get; set; } = 18;
	public int TurnRateMaxEvents { get; set; } = 10;
	public int TurnRateMaxRateSeconds { get; set; } = 5;
	public int TurnRateCooldownSeconds { get; set; } = 10;
	public bool AudioEnabled { get; set; } = false;
	public string Domain { get; set; } = "main";
}

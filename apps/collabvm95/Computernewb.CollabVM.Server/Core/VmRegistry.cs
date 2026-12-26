using System.Collections.Concurrent;

namespace Computernewb.CollabVM.Server.Core;

public interface IVmRegistry
{
	IEnumerable<VmRuntime> GetAll();
	bool TryGet(string id, out VmRuntime vm);
	bool Contains(string id);
	void Set(string id, VmRuntime vm);
}

public sealed class VmRegistry : IVmRegistry
{
	private readonly ConcurrentDictionary<string, VmRuntime> _vms = new();

	public IEnumerable<VmRuntime> GetAll() => _vms.Values;

	public bool TryGet(string id, out VmRuntime vm) => _vms.TryGetValue(id, out vm!);

	public bool Contains(string id) => _vms.ContainsKey(id);

	public void Set(string id, VmRuntime vm) => _vms[id] = vm;
}

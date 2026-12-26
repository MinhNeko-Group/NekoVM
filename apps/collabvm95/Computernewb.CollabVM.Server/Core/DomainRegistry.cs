using System.Collections.Concurrent;
using Computernewb.CollabVM.Common;

namespace Computernewb.CollabVM.Server.Core;

public interface IDomainRegistry
{
	IEnumerable<DomainConfig> GetAll();
	bool TryGet(string id, out DomainConfig domain);
	void Set(string id, DomainConfig domain);
}

public sealed class DomainRegistry : IDomainRegistry
{
	private readonly ConcurrentDictionary<string, DomainConfig> _domains = new();

	public IEnumerable<DomainConfig> GetAll() => _domains.Values;

	public bool TryGet(string id, out DomainConfig domain) => _domains.TryGetValue(id, out domain!);

	public void Set(string id, DomainConfig domain) => _domains[id] = domain;
}

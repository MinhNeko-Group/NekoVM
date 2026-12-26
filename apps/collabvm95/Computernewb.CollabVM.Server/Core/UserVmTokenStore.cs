using System.Collections.Concurrent;
using System.Security.Cryptography;
using Computernewb.CollabVM.Common;

namespace Computernewb.CollabVM.Server.Core;

public sealed record UserVmToken(
	string VmId,
	string Name,
	string Description,
	string VncEndpoint,
	string DomainId,
	DateTimeOffset CreatedAt
);

public sealed class UserVmTokenStore
{
	private readonly ConcurrentDictionary<string, UserVmToken> _tokens = new();

	public (string Token, string VmId) Create(string name, string description, string vncEndpoint, string domainId)
	{
		var token = GenerateToken();
		var vmId = $"uservm-{Guid.NewGuid():N}";
		_tokens[token] = new UserVmToken(vmId, name, description, vncEndpoint, domainId, DateTimeOffset.UtcNow);
		return (token, vmId);
	}

	/// <summary>Returns the VmConfig for a given token, or null if the token is unknown.</summary>
	public VmConfig? GetConfig(string token)
	{
		if (!_tokens.TryGetValue(token, out var info))
			return null;

		return new VmConfig
		{
			Id = info.VmId,
			Name = info.Name,
			Description = info.Description,
			Owner = "UserVM",
			VncEndpoint = info.VncEndpoint,
			Hypervisor = "external",
			TurnTimeSeconds = 18,
			Domain = info.DomainId,
		};
	}

	private static string GenerateToken()
	{
		var bytes = new byte[32];
		RandomNumberGenerator.Fill(bytes);
		return Convert.ToHexString(bytes).ToLowerInvariant();
	}
}

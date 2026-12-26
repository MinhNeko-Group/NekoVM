using System.CommandLine;
using System.Net;
using Computernewb.CollabVM.Common;
using Computernewb.CollabVM.Server.Core;
using Computernewb.CollabVM.Server.Http;
using Computernewb.CollabVM.Server.Rpc;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;

namespace Computernewb.CollabVM.Server;

public class Program
{
	public static async Task<int> Main(string[] args)
	{
		var rootCommand = new RootCommand("CollabVM Server");

		var rpcEndpointOption = new Option<string>("--rpc")
		{
			Description = "Address for the RPC server to listen on",
			DefaultValueFactory = (_) => "127.0.0.1:5001",
		};
		rootCommand.Options.Add(rpcEndpointOption);

		var httpPrefixOption = new Option<string>("--http")
		{
			Description = "Address for the HTTP server to listen on",
			DefaultValueFactory = (_) => "127.0.0.1:57777",
		};
		rootCommand.Options.Add(httpPrefixOption);

		var configPathOption = new Option<string>("--config")
		{
			Description = "Path to the configuration file",
			DefaultValueFactory = (_) => "./config.toml",
		};
		rootCommand.Options.Add(configPathOption);

		var nodeHostnameOption = new Option<string>("--node-hostname")
		{
			Description = "Hostname for this node",
			DefaultValueFactory = (_) => Dns.GetHostName(),
		};
		rootCommand.Options.Add(nodeHostnameOption);

		var parseResult = rootCommand.Parse(args);

		if (parseResult.Errors.Count > 0)
		{
			foreach (var error in parseResult.Errors)
			{
				Console.WriteLine(error.Message);
			}
			return 1;
		}

		var rpcEndpoint = parseResult.GetRequiredValue(rpcEndpointOption);
		var httpEndpoint = parseResult.GetRequiredValue(httpPrefixOption);
		var configPath = parseResult.GetRequiredValue(configPathOption);
		var nodeHostname = parseResult.GetRequiredValue(nodeHostnameOption);

		var configs = LoadVmConfigs(configPath);
		IVmRegistry vms = new VmRegistry();
		IDomainRegistry domains = new DomainRegistry();

		// "Main" is the permanent domain for VMs hosted on this server.
		domains.Set(
			"main",
			new Computernewb.CollabVM.Common.DomainConfig
			{
				Id = "main",
				Name = "Main",
				Description = "Official CollabVM VMs",
				Owner = "CollabVM",
			}
		);

		foreach (var cfg in configs)
		{
			vms.Set(cfg.Id, new VmRuntime(cfg) { VncEndpoint = cfg.VncEndpoint });
		}

		var tokenStore = new UserVmTokenStore();

		WebSocketHandler? wsHandler = null;

		var grpcServer = new NodeWorkerGrpcServer(
			vmId => vms.TryGet(vmId, out var vm) ? vm.Config : null,
			token => tokenStore.GetConfig(token),
			status =>
			{
				if (!vms.TryGet(status.VmId, out var vm))
				{
					return;
				}

				vm.Status = status.State;
				_ = wsHandler?.BroadcastVmStatusAsync(status.VmId, status.State, status.Detail);
			},
			frame =>
			{
				if (!vms.TryGet(frame.VmId, out var vm))
				{
					return;
				}

				vm.PushFrame(
					new WorkerFrame(
						IsResize: frame.IsFullFrame && frame.Payload.IsEmpty,
						X: (int)frame.Rect.X,
						Y: (int)frame.Rect.Y,
						Width: (int)frame.Rect.Width,
						Height: (int)frame.Rect.Height,
						DisplayWidth: (int)(frame.Size?.Width ?? 0),
						DisplayHeight: (int)(frame.Size?.Height ?? 0),
						Png: frame.Payload.IsEmpty ? null : frame.Payload.ToByteArray(),
						IsFullFrame: frame.IsFullFrame
					)
				);
			},
			audio =>
			{
				if (!vms.TryGet(audio.VmId, out var vm))
				{
					return;
				}

				vm.PushAudio(audio.Payload.ToByteArray());
			}
		);

		wsHandler = new WebSocketHandler(vms, grpcServer, nodeHostname);

		var (httpHost, httpPort) = ParseEndpoint(httpEndpoint);
		var httpBuilder = WebApplication.CreateBuilder([]);
		httpBuilder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Parse(httpHost), httpPort));
		var app = httpBuilder.Build();
		app.MapCollabVmApi(vms, domains, grpcServer, wsHandler, tokenStore);

		var grpcApp = BuildGrpcServer(rpcEndpoint, grpcServer);
		app.Lifetime.ApplicationStopping.Register(() => grpcApp.Lifetime.StopApplication());

		Console.WriteLine($"rpc on {rpcEndpoint}");
		Console.WriteLine($"api on http://{httpEndpoint}");

		await grpcApp.StartAsync();
		await app.RunAsync();
		await grpcApp.StopAsync();

		Console.WriteLine("shutdown finished");
		return 0;
	}

	private static WebApplication BuildGrpcServer(string endpoint, NodeWorkerGrpcServer grpcServer)
	{
		var (host, port) = ParseEndpoint(endpoint);
		var builder = WebApplication.CreateBuilder();
		builder.WebHost.ConfigureKestrel(options =>
		{
			options.Listen(IPAddress.Parse(host), port, o => o.Protocols = HttpProtocols.Http2);
		});
		builder.Services.AddGrpc();
		builder.Services.AddSingleton(grpcServer);

		var app = builder.Build();
		app.MapGrpcService<NodeWorkerGrpcServer>();
		return app;
	}

	private static (string host, int port) ParseEndpoint(string endpoint)
	{
		var parts = endpoint.Split(':', 2, StringSplitOptions.RemoveEmptyEntries);
		if (parts.Length != 2 || !int.TryParse(parts[1], out var port))
		{
			throw new ArgumentException($"invalid endpoint: {endpoint}");
		}
		return (parts[0], port);
	}

	private static List<VmConfig> LoadVmConfigs(string path)
	{
		if (!File.Exists(path))
		{
			return GetDefaultVmConfigs();
		}

		var toml = File.ReadAllText(path);
		var model = Tomlyn.Toml.ToModel(toml);
		if (
			model is Tomlyn.Model.TomlTable root
			&& root.TryGetValue("vm", out var vmSection)
			&& vmSection is Tomlyn.Model.TomlTableArray vmList
		)
		{
			var result = new List<VmConfig>(vmList.Count);
			foreach (var item in vmList)
			{
				if (item is Tomlyn.Model.TomlTable entry)
				{
					result.Add(ParseVmConfig(entry));
				}
			}
			return result;
		}

		return new List<VmConfig>();
	}

	private static List<VmConfig> GetDefaultVmConfigs() =>
		new()
		{
			new VmConfig
			{
				Id = "vm1",
				Name = "Windows 95",
				Description = "",
				Owner = "CollabVM",
				VncEndpoint = "127.0.0.1:5900",
				Hypervisor = "qemu",
				QemuPath = "qemu-system-x86_64",
				QemuArgs = new[] { "-m 128", "-net none" },
				TurnTimeSeconds = 18,
				AudioEnabled = false,
				Domain = "main",
			},
		};

	private static VmConfig ParseVmConfig(Tomlyn.Model.TomlTable entry)
	{
		var vncEndpoint = NormalizeVncEndpoint(GetString(entry, "vncEndpoint") ?? "");

		return new VmConfig
		{
			Id = GetString(entry, "id") ?? "",
			Name = GetString(entry, "name") ?? "",
			Description = GetString(entry, "description") ?? "",
			Owner = GetString(entry, "owner") ?? "CollabVM",
			VncEndpoint = vncEndpoint,
			Hypervisor = GetString(entry, "hypervisor") ?? "qemu",
			QemuPath = GetString(entry, "qemuPath") ?? "qemu-system-x86_64",
			QemuArgs = GetStringArray(entry, "qemuArgs"),
			TurnTimeSeconds = GetUInt(entry, "turnTimeSeconds") ?? 18,
			TurnRateMaxEvents = GetInt(entry, "turnRateMaxEvents") ?? 10,
			TurnRateMaxRateSeconds = GetInt(entry, "turnRateMaxRateSeconds") ?? 5,
			TurnRateCooldownSeconds = GetInt(entry, "turnRateCooldownSeconds") ?? 10,
			AudioEnabled = GetBool(entry, "audioEnabled") ?? false,
			Domain = GetString(entry, "domain") ?? "main",
		};
	}

	private static string NormalizeVncEndpoint(string vncEndpoint)
	{
		if (
			vncEndpoint.StartsWith(":", StringComparison.Ordinal)
			&& int.TryParse(vncEndpoint.Substring(1), out var display)
		)
		{
			return $"127.0.0.1:{5900 + display}";
		}

		return vncEndpoint;
	}

	private static string? GetString(Tomlyn.Model.TomlTable entry, string key)
	{
		return TryGetValue(entry, key, out var value) && value is string s ? s : null;
	}

	private static string[] GetStringArray(Tomlyn.Model.TomlTable entry, string key)
	{
		if (!TryGetValue(entry, key, out var value) || value is not Tomlyn.Model.TomlArray list)
		{
			return Array.Empty<string>();
		}
		return list.OfType<string>().ToArray();
	}

	private static uint? GetUInt(Tomlyn.Model.TomlTable entry, string key)
	{
		if (!TryGetValue(entry, key, out var value))
		{
			return null;
		}

		return value switch
		{
			long l when l >= 0 && l <= uint.MaxValue => (uint)l,
			int i when i >= 0 => (uint)i,
			uint u => u,
			_ => null,
		};
	}

	private static int? GetInt(Tomlyn.Model.TomlTable entry, string key)
	{
		if (!TryGetValue(entry, key, out var value))
		{
			return null;
		}

		return value switch
		{
			long l when l >= int.MinValue && l <= int.MaxValue => (int)l,
			int i => i,
			_ => null,
		};
	}

	private static bool? GetBool(Tomlyn.Model.TomlTable entry, string key)
	{
		if (!TryGetValue(entry, key, out var value))
		{
			return null;
		}

		return value switch
		{
			bool b => b,
			_ => null,
		};
	}

	private static bool TryGetValue(Tomlyn.Model.TomlTable entry, string key, out object? value)
	{
		if (entry.TryGetValue(key, out value))
		{
			return true;
		}

		foreach (var kvp in entry)
		{
			if (kvp.Key is string k && string.Equals(k, key, StringComparison.OrdinalIgnoreCase))
			{
				value = kvp.Value;
				return true;
			}
		}

		value = null;
		return false;
	}
}

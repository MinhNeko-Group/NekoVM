using Computernewb.CollabVM.Common;
using Computernewb.CollabVM.Common.Rpc.NodeWorker;
using Computernewb.CollabVM.Server.Core;
using Computernewb.CollabVM.Server.Rpc;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Computernewb.CollabVM.Server.Http;

internal static class Api
{
	public static void MapCollabVmApi(
		this WebApplication app,
		IVmRegistry vms,
		IDomainRegistry domains,
		INodeWorkerControl rpc,
		WebSocketHandler wsHandler,
		UserVmTokenStore tokenStore
	)
	{
		app.UseWebSockets();

		app.Map(
			"/api/v0/ws",
			async (HttpContext ctx) =>
			{
				if (!ctx.WebSockets.IsWebSocketRequest)
				{
					ctx.Response.StatusCode = 400;
					return;
				}
				var socket = await ctx.WebSockets.AcceptWebSocketAsync();
				var remoteIp = ctx.Connection.RemoteIpAddress?.ToString() ?? "";
				await wsHandler.HandleAsync(socket, remoteIp, ctx.RequestAborted);
			}
		);

		app.MapGet(
			"/api/v0/vms",
			() =>
				vms.GetAll()
					.Select(vm => new
					{
						id = vm.Config.Id,
						name = vm.Config.Name,
						description = vm.Config.Description,
						owner = vm.Config.Owner,
						domain = vm.Config.Domain,
						hasAudio = vm.Config.AudioEnabled,
						online = 0, // TODO: actually count number of users online
					})
		);

		app.MapGet(
			"/api/v0/vm/{id}",
			(string id) =>
			{
				if (!vms.TryGet(id, out var vm))
					return Results.NotFound(new { error = "VM not found" });

				return Results.Ok(
					new
					{
						id = vm.Config.Id,
						name = vm.Config.Name,
						description = vm.Config.Description,
						owner = vm.Config.Owner,
						domain = vm.Config.Domain,
						hasAudio = vm.Config.AudioEnabled,
						online = 0, // TODO: actually count number of users online
					}
				);
			}
		);

		app.MapPost(
			"/api/v0/vm/{id}/reset",
			async (string id) =>
			{
				if (!vms.Contains(id))
					return Results.NotFound(new { error = "VM not found" });

				var ok = await rpc.TrySendControlAsync(
					id,
					new ControlCommand { VmId = id, Reset = new Reset() },
					CancellationToken.None
				);

				return ok
					? Results.Ok(new { success = true })
					: Results.Json(new { error = "VM not connected" }, statusCode: 503);
			}
		);

		app.MapGet(
			"/api/v0/domains",
			() =>
				domains
					.GetAll()
					.Select(d => new
					{
						id = d.Id,
						name = d.Name,
						description = d.Description,
						owner = d.Owner,
					})
		);

		app.MapGet(
			"/api/v0/domain/{id}",
			(string id) =>
			{
				if (!domains.TryGet(id, out var domain))
					return Results.NotFound(new { error = "Domain not found" });

				var domainVms = vms.GetAll()
					.Where(vm => vm.Config.Domain == id)
					.Select(vm => new
					{
						id = vm.Config.Id,
						name = vm.Config.Name,
						description = vm.Config.Description,
						owner = vm.Config.Owner,
						hasAudio = vm.Config.AudioEnabled,
						online = 0, // TODO: actually count number of users online
					})
					.ToList();

				return Results.Ok(
					new
					{
						id = domain.Id,
						name = domain.Name,
						description = domain.Description,
						owner = domain.Owner,
						vms = domainVms,
					}
				);
			}
		);

		app.MapPost(
			"/api/v0/uservm/token",
			(CreateUserVmRequest body) =>
			{
				if (string.IsNullOrWhiteSpace(body.Name) || string.IsNullOrWhiteSpace(body.VncEndpoint))
					return Results.BadRequest(new { error = "name and vncEndpoint are required" });

				// Resolve or create the domain for this UserVM.
				string domainId;
				if (!string.IsNullOrWhiteSpace(body.DomainId) && domains.TryGet(body.DomainId, out _))
				{
					// Join an existing domain.
					domainId = body.DomainId.Trim();
				}
				else
				{
					// Create a new domain. Use provided name, or generate a temporary one.
					domainId = string.IsNullOrWhiteSpace(body.DomainId)
						? $"domain-{Guid.NewGuid():N}"
						: body.DomainId.Trim();

					var domainName = !string.IsNullOrWhiteSpace(body.DomainName)
						? body.DomainName.Trim()
						: $"Domain {domainId[..8]}";

					domains.Set(
						domainId,
						new DomainConfig
						{
							Id = domainId,
							Name = domainName,
							Description = body.DomainDescription?.Trim() ?? "",
							Owner = "UserVM",
						}
					);
				}

				var (token, vmId) = tokenStore.Create(
					body.Name.Trim(),
					body.Description?.Trim() ?? "",
					body.VncEndpoint.Trim(),
					domainId
				);

				// Pre-register the VM so it appears in the list immediately.
				var cfg = tokenStore.GetConfig(token)!;
				vms.Set(vmId, new VmRuntime(cfg));

				return Results.Ok(
					new
					{
						token,
						vmId,
						domainId,
					}
				);
			}
		);

		app.MapGet(
			"/api/v0/screenshot/{id}",
			(string id) =>
			{
				if (!vms.TryGet(id, out var vm))
					return Results.NotFound(new { error = "VM not found" });

				var png = vm.LastFramePng;
				if (png == null)
					return Results.Json(new { error = "no_frame_yet" }, statusCode: 503);

				return Results.File(png, "image/png");
			}
		);
	}
}

internal sealed record CreateUserVmRequest(
	string Name,
	string? Description,
	string VncEndpoint,
	string? DomainId,
	string? DomainName,
	string? DomainDescription
);

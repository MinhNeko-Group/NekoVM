namespace Computernewb.CollabVM.Server.Auth;

public class Permission
{
	public required PermissionScope Scope { get; set; }
	public required string Id { get; set; }
}

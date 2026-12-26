namespace Computernewb.CollabVM.NodeWorker.Display.VNC;

public static class RFBVersion
{
	public static string RFB3_3 => "RFB 003.003\n";
	public static string RFB3_7 => "RFB 003.007\n";
	public static string RFB3_8 => "RFB 003.008\n";

	public static bool IsValidRFBVersion(string version)
	{
		return version == RFB3_3 || version == RFB3_7 || version == RFB3_8;
	}
}

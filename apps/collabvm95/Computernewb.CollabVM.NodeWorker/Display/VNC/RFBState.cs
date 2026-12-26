namespace Computernewb.CollabVM.NodeWorker.Display.VNC;

public enum RFBState
{
	Disconnected,
	Open,
	NegotiateSecurityType,
	SecurityResult,
	ServerInit,
	Connected,
}

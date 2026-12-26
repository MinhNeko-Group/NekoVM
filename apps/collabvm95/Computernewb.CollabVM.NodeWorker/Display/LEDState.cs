namespace Computernewb.CollabVM.NodeWorker.Display
{
	public class LEDState
	{
		public bool ScrollLock { get; }
		public bool NumLock { get; }
		public bool CapsLock { get; }

		public LEDState(bool scrollLock = false, bool numLock = false, bool capsLock = false)
		{
			CapsLock = capsLock;
			NumLock = numLock;
			ScrollLock = scrollLock;
		}

		public LEDState(byte ledState)
		{
			ScrollLock = (ledState & 1) != 0;
			NumLock = (ledState & 2) != 0;
			CapsLock = (ledState & 4) != 0;
		}
	}
}

namespace Computernewb.CollabVM.NodeWorker.Display
{
	/// <summary>
	/// Provides Keyboard/Video/Mouse functionality for a VM.
	/// </summary>
	public interface IVMDisplay
	{
		/// <summary>
		/// A direct reference to the framebuffer.
		/// </summary>
		public Surface Framebuffer { get; }

		/// <summary>
		/// State of the keyboard LEDs.
		/// </summary>
		public LEDState LEDState { get; }

		/// <summary>
		/// Fires when the size of the framebuffer changes.
		/// </summary>
		public event EventHandler<Size> NewSize;

		/// <summary>
		/// Fires when the framebuffer is updated.
		/// </summary>
		public event EventHandler<Rect> FramebufferUpdate;

		/// <summary>
		/// Fires when the state of the keyboard LEDs changes.
		/// </summary>
		public event EventHandler<LEDState> LEDStateChanged;

		/// <summary>
		/// Send a mouse event to the VM.
		/// </summary>
		/// <param name="x">The X coordinate for the mouse event</param>
		/// <param name="y">The Y coordinate for the mouse event</param>
		/// <param name="buttons">A bitmask of the mouse buttons being pressed, as defined by https://github.com/rfbproto/rfbproto/blob/master/rfbproto.rst#pointerevent</param>
		public Task SendMouseEvent(int x, int y, int buttons);

		/// <summary>
		/// Send a keyboard event to the VM.
		/// </summary>
		/// <param name="keysym">The key being pressed, as defined by https://www.x.org/releases/X11R7.7/doc/xproto/x11protocol.html#keysym_encoding</param>
		/// <param name="down">True to press the key, False to release it</param>
		public Task SendKeyboardEvent(int keysym, bool down);
	}
}

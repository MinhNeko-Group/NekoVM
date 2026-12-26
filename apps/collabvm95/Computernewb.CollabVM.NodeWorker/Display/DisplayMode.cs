namespace Computernewb.CollabVM.NodeWorker.Display
{
	public enum DisplayMode
	{
		/// <summary>
		/// The server will not send any display updates.
		/// </summary>
		None,

		/// <summary>
		/// The display is provided in JPEG dirty rectangles.
		/// </summary>
		Jpeg,

		/// <summary>
		/// The display is provided in H264 video stream.
		/// </summary>
		StreamH264,
	}
}

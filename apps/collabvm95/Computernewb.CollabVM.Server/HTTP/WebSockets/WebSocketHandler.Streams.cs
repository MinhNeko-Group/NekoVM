using Computernewb.CollabVM.Server.Core;

namespace Computernewb.CollabVM.Server.Http;

public sealed partial class WebSocketHandler
{
	private async Task StartStreamAsync(WebSocketClient client, string vmId, CancellationToken ct)
	{
		StopStream(client);

		if (!_vms.TryGet(vmId, out var vm))
		{
			await client.SendAsync(new ErrorMessage { Error = "vm_not_found" }, ct);
			return;
		}

		var streamCts = new CancellationTokenSource();
		client.StreamCts = streamCts;
		client.FrameSubscription = vm.SubscribeFrames();

		// send the last known frame immediately so the canvas is correct on connect
		var lastPng = vm.LastFramePng;
		var displayW = vm.DisplayWidth;
		var displayH = vm.DisplayHeight;
		if (lastPng != null && displayW > 0 && displayH > 0)
		{
			_ = Task.Run(
				async () =>
				{
					try
					{
						await client.SendAsync(
							new ResizeMessage
							{
								VmId = vmId,
								Width = displayW,
								Height = displayH,
							},
							streamCts.Token
						);
						var dataUrl = $"data:image/png;base64,{Convert.ToBase64String(lastPng)}";
						await client.SendAsync(
							new FrameMessage
							{
								VmId = vmId,
								X = 0,
								Y = 0,
								Width = displayW,
								Height = displayH,
								DataUrl = dataUrl,
							},
							streamCts.Token
						);
					}
					catch
					{
						// ignore
					}
				},
				streamCts.Token
			);
		}

		_ = Task.Run(
			async () =>
			{
				while (
					!streamCts.IsCancellationRequested
					&& client.Socket.State == System.Net.WebSockets.WebSocketState.Open
				)
				{
					try
					{
						var frame = await client.FrameSubscription!.ReadAsync(streamCts.Token);

						if (frame.IsResize)
						{
							await client.SendAsync(
								new ResizeMessage
								{
									VmId = vmId,
									Width = frame.DisplayWidth,
									Height = frame.DisplayHeight,
								},
								streamCts.Token
							);
							continue;
						}

						if (frame.Png != null)
						{
							var dataUrl = $"data:image/png;base64,{Convert.ToBase64String(frame.Png)}";
							await client.SendAsync(
								new FrameMessage
								{
									VmId = vmId,
									X = frame.X,
									Y = frame.Y,
									Width = frame.Width,
									Height = frame.Height,
									DataUrl = dataUrl,
								},
								streamCts.Token
							);
						}
					}
					catch (OperationCanceledException)
					{
						break;
					}
					catch (Exception ex)
					{
						await client.SendAsync(
							new ErrorMessage { Error = $"stream_error: {ex.Message}" },
							CancellationToken.None
						);
					}
				}
			},
			streamCts.Token
		);
	}

	private async Task StartAudioAsync(WebSocketClient client, string vmId, CancellationToken ct)
	{
		StopAudio(client);

		if (!_vms.TryGet(vmId, out var vm))
		{
			await client.SendAsync(new ErrorMessage { Error = "vm_not_found" }, ct);
			return;
		}

		var audioCts = new CancellationTokenSource();
		client.AudioCts = audioCts;
		client.AudioSubscription = vm.SubscribeAudio();
		Console.WriteLine($"[audio] start {vmId} for {client.DisplayName}");

		_ = Task.Run(
			async () =>
			{
				while (
					!audioCts.IsCancellationRequested
					&& client.Socket.State == System.Net.WebSockets.WebSocketState.Open
				)
				{
					try
					{
						var opus = await client.AudioSubscription!.ReadAsync(audioCts.Token);
						var data = Convert.ToBase64String(opus);
						await client.SendAsync(
							new AudioFrameMessage
							{
								VmId = vmId,
								Codec = "opus",
								Data = data,
							},
							audioCts.Token
						);
					}
					catch (OperationCanceledException)
					{
						break;
					}
					catch (Exception ex)
					{
						await client.SendAsync(
							new ErrorMessage { Error = $"audio_error: {ex.Message}" },
							CancellationToken.None
						);
					}
				}
			},
			audioCts.Token
		);
	}

	private static void StopStream(WebSocketClient client)
	{
		if (client.StreamCts == null)
		{
			return;
		}

		try
		{
			client.StreamCts.Cancel();
		}
		catch
		{
			// ignore
		}
		finally
		{
			client.StreamCts.Dispose();
			client.StreamCts = null;
		}

		if (client.FrameSubscription != null)
		{
			_ = client.FrameSubscription.DisposeAsync();
			client.FrameSubscription = null;
		}
	}

	private static void StopAudio(WebSocketClient client)
	{
		if (client.AudioCts == null)
		{
			return;
		}

		try
		{
			client.AudioCts.Cancel();
		}
		catch
		{
			// ignore
		}
		finally
		{
			client.AudioCts.Dispose();
			client.AudioCts = null;
		}

		if (client.AudioSubscription != null)
		{
			_ = client.AudioSubscription.DisposeAsync();
			client.AudioSubscription = null;
		}
	}
}

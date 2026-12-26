using System.CommandLine;
using System.Threading.Channels;
using Computernewb.CollabVM.Common.Rpc.NodeWorker;
using Google.Protobuf;
using Grpc.Net.Client;

namespace Computernewb.CollabVM.NodeWorker;

public class Program
{
	public static async Task<int> Main(string[] args)
	{
		var rootCommand = new RootCommand("CollabVM Node Worker");

		var rpcEndpointOption = new Option<string>("--rpc")
		{
			Description = "RPC server to connect to",
			DefaultValueFactory = (_) => "127.0.0.1:5001",
		};
		rootCommand.Options.Add(rpcEndpointOption);

		var vmIdOption = new Option<string?>("--vm-id") { Description = "ID for this VM (managed VM)" };
		rootCommand.Options.Add(vmIdOption);

		var tokenOption = new Option<string?>("--token") { Description = "Auth token for a user VM" };
		rootCommand.Options.Add(tokenOption);

		var parseResult = rootCommand.Parse(args);

		if (parseResult.Errors.Count > 0)
		{
			foreach (var error in parseResult.Errors)
				Console.WriteLine(error.Message);
			return 1;
		}

		AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);

		var rpcEndpoint = parseResult.GetRequiredValue(rpcEndpointOption);
		var vmIdArg = parseResult.GetValue(vmIdOption);
		var token = parseResult.GetValue(tokenOption);

		if (vmIdArg == null && token == null)
		{
			Console.Error.WriteLine("error: either --vm-id or --token is required");
			return 1;
		}

		using var cts = new CancellationTokenSource();
		Console.CancelKeyPress += (_, e) =>
		{
			e.Cancel = true;
			cts.Cancel();
		};

		var channel = GrpcChannel.ForAddress(ToGrpcAddress(rpcEndpoint));
		using var client = new NodeWorkerGrpcClient(channel);
		using var call = client.StartSession(ct: cts.Token);

		var hello = new WorkerHello { WorkerId = Environment.MachineName, Version = "dev" };
		if (token != null)
			hello.Token = token;
		else
			hello.VmId = vmIdArg!;

		await call.RequestStream.WriteAsync(new WorkerToNode { Hello = hello }, cts.Token);

		Common.VmConfig? config = null;
		while (await call.ResponseStream.MoveNext(cts.Token))
		{
			var msg = call.ResponseStream.Current;
			if (msg.PayloadCase == NodeToWorker.PayloadOneofCase.Hello)
			{
				config = FromProtoConfig(msg.Hello.Config);
				break;
			}
		}
		if (config == null)
		{
			Console.Error.WriteLine($"[worker] no config received from server");
			return 1;
		}

		// Use the server-assigned ID as the authoritative vmId for all subsequent messages.
		var vmId = config.Id;
		Console.WriteLine($"[worker {vmId}] config received, hypervisor={config.Hypervisor}");

		var vm = new VmInstance(config);

		var reliable = Channel.CreateUnbounded<WorkerToNode>();
		var keyframes = Channel.CreateBounded<WorkerToNode>(
			new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest }
		);
		var media = Channel.CreateBounded<WorkerToNode>(
			new BoundedChannelOptions(8) { FullMode = BoundedChannelFullMode.DropOldest }
		);

		var drainTask = Task.Run(async () =>
		{
			while (true)
			{
				try
				{
					if (reliable.Reader.TryRead(out var msg))
					{
						await call.RequestStream.WriteAsync(msg, cts.Token);
						continue;
					}

					if (keyframes.Reader.TryRead(out msg))
					{
						await call.RequestStream.WriteAsync(msg, cts.Token);
						continue;
					}

					if (media.Reader.TryRead(out msg))
					{
						await call.RequestStream.WriteAsync(msg, cts.Token);
						continue;
					}

					if (
						reliable.Reader.Completion.IsCompleted
						&& keyframes.Reader.Completion.IsCompleted
						&& media.Reader.Completion.IsCompleted
					)
					{
						break;
					}

					await Task.WhenAny(
						reliable.Reader.WaitToReadAsync(cts.Token).AsTask(),
						keyframes.Reader.WaitToReadAsync(cts.Token).AsTask(),
						media.Reader.WaitToReadAsync(cts.Token).AsTask()
					);
				}
				catch (OperationCanceledException)
				{
					break;
				}
				catch (Exception ex)
				{
					Console.Error.WriteLine($"[worker {vmId}] stream write error: {ex.Message}");
				}
			}
		});

		vm.FrameReady += (_, frame) =>
		{
			var update = new FrameUpdate
			{
				VmId = vmId,
				Codec = FrameCodec.Png,
				Rect = new Rect
				{
					X = (uint)frame.X,
					Y = (uint)frame.Y,
					Width = (uint)frame.Width,
					Height = (uint)frame.Height,
				},
				IsFullFrame = frame.IsFullFrame || frame.IsResize,
			};

			if (frame.IsResize || frame.IsFullFrame)
			{
				update.Size = new DisplaySize { Width = (uint)frame.DisplayWidth, Height = (uint)frame.DisplayHeight };
			}

			if (frame.Png != null)
				update.Payload = ByteString.CopyFrom(frame.Png);

			var message = new WorkerToNode { Frame = update };
			if (frame.IsResize || frame.IsFullFrame)
				keyframes.Writer.TryWrite(message);
			else
				media.Writer.TryWrite(message);
		};

		vm.AudioReady += (_, opus) =>
		{
			media.Writer.TryWrite(
				new WorkerToNode
				{
					AudioFrame = new AudioFrame
					{
						VmId = vmId,
						Codec = AudioCodec.Opus,
						Payload = ByteString.CopyFrom(opus),
					},
				}
			);
		};

		_ = Task.Run(
			async () =>
			{
				try
				{
					while (await call.ResponseStream.MoveNext(cts.Token))
					{
						var msg = call.ResponseStream.Current;
						if (msg.PayloadCase != NodeToWorker.PayloadOneofCase.Control)
							continue;

						var control = msg.Control;
						switch (control.CommandCase)
						{
							case ControlCommand.CommandOneofCase.Reset:
								await vm.ResetAsync();
								break;

							case ControlCommand.CommandOneofCase.Key:
								await vm.SendKeyEventAsync(control.Key.Keysym, control.Key.Pressed);
								break;

							case ControlCommand.CommandOneofCase.Mouse:
								await vm.SendMouseEventAsync(control.Mouse.X, control.Mouse.Y, control.Mouse.Buttons);
								break;
						}
					}
				}
				catch (OperationCanceledException) { }
			},
			cts.Token
		);

		reliable.Writer.TryWrite(BuildStatus(vmId, "starting", null));
		var started = await vm.StartAsync();
		if (!started)
		{
			reliable.Writer.TryWrite(BuildStatus(vmId, "error", "start_failed"));
			reliable.Writer.Complete();
			keyframes.Writer.Complete();
			media.Writer.Complete();
			await drainTask;
			await call.RequestStream.CompleteAsync();
			return 1;
		}

		reliable.Writer.TryWrite(BuildStatus(vmId, "running", null));

		await vm.ConnectVncAsync(cts.Token);

		await vm.WaitForExitAsync(cts.Token);
		reliable.Writer.TryWrite(BuildStatus(vmId, "exited", vm.ExitCode?.ToString()));
		reliable.Writer.Complete();
		keyframes.Writer.Complete();
		media.Writer.Complete();
		await drainTask;
		await call.RequestStream.CompleteAsync();
		return 1;
	}

	private static (string host, int port) ParseEndpoint(string endpoint)
	{
		var parts = endpoint.Split(':', 2, StringSplitOptions.RemoveEmptyEntries);
		if (parts.Length != 2 || !int.TryParse(parts[1], out var port))
			throw new ArgumentException($"invalid endpoint: {endpoint}");
		return (parts[0], port);
	}

	private static string ToGrpcAddress(string endpoint)
	{
		var (host, port) = ParseEndpoint(endpoint);
		return $"http://{host}:{port}";
	}

	private static Common.VmConfig FromProtoConfig(VmConfig proto)
	{
		return new Common.VmConfig
		{
			Id = proto.Id,
			Name = proto.Name,
			Description = proto.Description,
			Owner = proto.Owner,
			VncEndpoint = proto.VncEndpoint,
			Hypervisor = proto.Hypervisor,
			QemuPath = proto.QemuPath,
			QemuArgs = proto.QemuArgs.ToArray(),
			TurnTimeSeconds = proto.TurnTimeSeconds == 0 ? 18u : proto.TurnTimeSeconds,
			AudioEnabled = proto.AudioEnabled,
		};
	}

	private static WorkerToNode BuildStatus(string vmId, string state, string? detail) =>
		new WorkerToNode
		{
			Status = new VmStatus
			{
				VmId = vmId,
				State = state,
				Detail = detail ?? "",
			},
		};
}

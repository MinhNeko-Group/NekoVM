using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Computernewb.CollabVM.Common;

namespace Computernewb.CollabVM.NodeWorker.Hypervisors;

public sealed class QemuHypervisor : IHypervisor
{
	private static readonly TimeSpan QmpSocketTimeout = TimeSpan.FromSeconds(5);
	private static readonly TimeSpan QmpCommandTimeout = TimeSpan.FromSeconds(5);
	private static readonly TimeSpan QemuStopTimeout = TimeSpan.FromSeconds(2);

	private readonly VmConfig _config;
	private readonly string _qmpSocketPath;

	private Process? _qemuProcess;
	private Socket? _qmpSocket;
	private readonly SemaphoreSlim _qmpSendLock = new(1, 1);
	private readonly ConcurrentDictionary<string, TaskCompletionSource<string?>> _qmpPending = new();
	private CancellationTokenSource? _qmpReadCts;
	private Task? _qmpReadTask;
	private int _nextQmpCommandId;
	private bool _autoRestart = true;

	public QemuHypervisor(VmConfig config)
	{
		_config = config;
		_qmpSocketPath = $"/tmp/qmp-{config.Id}.sock";
	}

	public int? ExitCode => _qemuProcess?.HasExited == true ? _qemuProcess.ExitCode : null;

	public async Task<bool> StartAsync()
	{
		try
		{
			if (File.Exists(_qmpSocketPath))
				File.Delete(_qmpSocketPath);

			var args = QemuArgs.Expand(_config.QemuArgs).ToList();
			if (!args.Contains("-no-shutdown"))
				args.Add("-no-shutdown");
			AddVncArg(args, _config.VncEndpoint, _config.AudioEnabled, _config.Id);
			args.AddRange(new[] { "-qmp", $"unix:{_qmpSocketPath},server,nowait" });

			var psi = new ProcessStartInfo
			{
				FileName = _config.QemuPath,
				Arguments = string.Join(' ', args.Select(EscapeArg)),
				UseShellExecute = false,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
			};

			_qemuProcess = new Process { StartInfo = psi };
			_qemuProcess.OutputDataReceived += (_, e) =>
			{
				if (!string.IsNullOrWhiteSpace(e.Data))
					Console.WriteLine($"[qemu {_config.Id}] {e.Data}");
			};
			_qemuProcess.ErrorDataReceived += (_, e) =>
			{
				if (!string.IsNullOrWhiteSpace(e.Data))
					Console.Error.WriteLine($"[qemu {_config.Id}] {e.Data}");
			};

			if (!_qemuProcess.Start())
				return false;

			_qemuProcess.BeginOutputReadLine();
			_qemuProcess.BeginErrorReadLine();

			if (!await WaitForQmpSocketAsync())
			{
				Console.Error.WriteLine($"QMP socket never appeared for {_config.Id}?");
				await StopProcessAsync();
				return false;
			}

			if (!await ConnectQmpAsync())
			{
				await StopProcessAsync();
				return false;
			}

			return true;
		}
		catch (Exception ex)
		{
			Console.Error.WriteLine($"failed to start {_config.Id}: {ex.Message}!");
			await StopProcessAsync();
			return false;
		}
	}

	public async Task StopAsync()
	{
		_autoRestart = false;

		if (_qmpSocket != null)
		{
			await SendQmpCommandAsync(new { execute = "quit" });
		}

		await CloseQmpAsync();
		await StopProcessAsync();
	}

	public async Task WaitForExitAsync(CancellationToken ct)
	{
		if (_qemuProcess == null)
			return;
		try
		{
			await _qemuProcess.WaitForExitAsync(ct);
		}
		catch (OperationCanceledException) { }
	}

	public async Task ResetAsync()
	{
		var result = await SendQmpCommandAsync(new { execute = "system_reset" });
		if (result == null)
		{
			Console.Error.WriteLine($"[qmp {_config.Id}] reset failed");
			return;
		}

		Console.WriteLine($"[qmp {_config.Id}] reset: {result}");
	}

	private async Task<bool> WaitForQmpSocketAsync()
	{
		var deadline = DateTimeOffset.UtcNow + QmpSocketTimeout;
		while (DateTimeOffset.UtcNow < deadline)
		{
			if (File.Exists(_qmpSocketPath))
			{
				await Task.Delay(100);
				return true;
			}

			await Task.Delay(100);
		}

		return false;
	}

	private async Task<bool> ConnectQmpAsync()
	{
		try
		{
			_qmpSocket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
			var endpoint = new UnixDomainSocketEndPoint(_qmpSocketPath);
			await _qmpSocket.ConnectAsync(endpoint);

			var buffer = new byte[4096];
			var received = await _qmpSocket.ReceiveAsync(buffer, SocketFlags.None);
			Console.WriteLine($"[qmp {_config.Id}] {Encoding.UTF8.GetString(buffer, 0, received).Trim()}");

			_qmpReadCts = new CancellationTokenSource();
			_qmpReadTask = Task.Run(() => QmpReadLoopAsync(_qmpReadCts.Token));

			return await SendQmpCommandAsync(new { execute = "qmp_capabilities" }) != null;
		}
		catch (Exception ex)
		{
			Console.Error.WriteLine($"QMP connect failed for {_config.Id}: {ex.Message}");
			await CloseQmpAsync();
			return false;
		}
	}

	private async Task QmpReadLoopAsync(CancellationToken ct)
	{
		var leftover = "";
		var buffer = new byte[65536];
		while (!ct.IsCancellationRequested)
		{
			int n;
			try
			{
				var socket = _qmpSocket;
				if (socket == null)
					break;
				n = await socket.ReceiveAsync(buffer, SocketFlags.None, ct);
			}
			catch (OperationCanceledException)
			{
				break;
			}
			catch (Exception ex)
			{
				if (!ct.IsCancellationRequested)
					Console.Error.WriteLine($"[qmp {_config.Id}] read failed: {ex.Message}");
				break;
			}
			if (n == 0)
				break;

			var text = leftover + Encoding.UTF8.GetString(buffer, 0, n);
			var nl = text.IndexOf('\n');
			while (nl >= 0)
			{
				var line = text[..nl].Trim();
				text = text[(nl + 1)..];
				nl = text.IndexOf('\n');
				if (!string.IsNullOrEmpty(line))
					DispatchQmpMessage(line);
			}
			leftover = text;
		}

		FailPendingQmpCommands("QMP connection closed");
	}

	private void DispatchQmpMessage(string json)
	{
		try
		{
			using var doc = JsonDocument.Parse(json);
			var root = doc.RootElement;

			if (root.TryGetProperty("event", out var evtProp))
			{
				if (evtProp.GetString() == "STOP" && _autoRestart)
				{
					Console.WriteLine($"[qmp {_config.Id}] guest stopped, auto-restarting");
					_ = RestartStoppedGuestAsync();
				}
			}
			else if (root.TryGetProperty("return", out _) || root.TryGetProperty("error", out _))
			{
				if (
					root.TryGetProperty("id", out var idProp)
					&& idProp.GetString() is { } id
					&& _qmpPending.TryRemove(id, out var tcs)
				)
				{
					tcs.TrySetResult(json);
				}
			}
			// else: unrecognized message (QMP banner, etc.), ignore
		}
		catch (JsonException ex)
		{
			Console.Error.WriteLine($"[qmp {_config.Id}] invalid JSON: {ex.Message}");
		}
	}

	private async Task<string?> SendQmpCommandAsync(object command)
	{
		var socket = _qmpSocket;
		if (socket == null || !socket.Connected)
			return null;

		var id = Interlocked.Increment(ref _nextQmpCommandId).ToString();
		var tcs = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
		_qmpPending[id] = tcs;

		try
		{
			await _qmpSendLock.WaitAsync();
			try
			{
				var bytes = SerializeQmpCommand(command, id);
				await socket.SendAsync(bytes, SocketFlags.None);
			}
			finally
			{
				_qmpSendLock.Release();
			}

			return await tcs.Task.WaitAsync(QmpCommandTimeout);
		}
		catch (Exception ex)
		{
			_qmpPending.TryRemove(id, out _);
			Console.Error.WriteLine($"QMP command failed: {ex.Message}");
			return null;
		}
	}

	private async Task RestartStoppedGuestAsync()
	{
		try
		{
			await SendQmpCommandAsync(new { execute = "system_reset" });
			await SendQmpCommandAsync(new { execute = "cont" });
		}
		catch (Exception ex)
		{
			Console.Error.WriteLine($"[qmp {_config.Id}] auto-restart failed: {ex.Message}");
		}
	}

	private async Task CloseQmpAsync()
	{
		_qmpReadCts?.Cancel();
		_qmpSocket?.Close();

		if (_qmpReadTask != null)
		{
			try
			{
				await _qmpReadTask;
			}
			catch (OperationCanceledException) { }
		}

		_qmpReadTask = null;
		_qmpReadCts?.Dispose();
		_qmpReadCts = null;
		_qmpSocket?.Dispose();
		_qmpSocket = null;
		FailPendingQmpCommands("QMP connection closed");
	}

	private async Task StopProcessAsync()
	{
		if (_qemuProcess == null)
			return;

		if (!_qemuProcess.HasExited)
		{
			try
			{
				await _qemuProcess.WaitForExitAsync().WaitAsync(QemuStopTimeout);
			}
			catch (TimeoutException) { }
		}

		if (!_qemuProcess.HasExited)
		{
			_qemuProcess.Kill(entireProcessTree: true);
			await _qemuProcess.WaitForExitAsync();
		}

		_qemuProcess.Dispose();
		_qemuProcess = null;
	}

	private void FailPendingQmpCommands(string reason)
	{
		foreach (var kvp in _qmpPending)
		{
			if (_qmpPending.TryRemove(kvp.Key, out var tcs))
				tcs.TrySetException(new IOException(reason));
		}
	}

	private static byte[] SerializeQmpCommand(object command, string id)
	{
		if (JsonSerializer.SerializeToNode(command) is not JsonObject obj)
			throw new ArgumentException("QMP command must serialize to a JSON object.", nameof(command));

		obj["id"] = id;
		return Encoding.UTF8.GetBytes(obj.ToJsonString() + "\n");
	}

	private static string? ConvertEndpointToDisplay(string endpoint)
	{
		if (string.IsNullOrWhiteSpace(endpoint))
			return null;

		if (endpoint.StartsWith(":", StringComparison.Ordinal))
			return endpoint;

		var lastColon = endpoint.LastIndexOf(':');
		if (lastColon < 0)
			return null;

		var host = endpoint[..lastColon];
		if (!int.TryParse(endpoint[(lastColon + 1)..], out var port))
			return null;

		var display = port - 5900;
		return display < 0 ? null : $"{host}:{display}";
	}

	private static void AddVncArg(List<string> args, string? vncEndpoint, bool audioEnabled, string vmId)
	{
		RemoveArg(args, "-vnc", 1);

		var qemuValue = vncEndpoint == null ? null : ConvertEndpointToDisplay(vncEndpoint);
		if (string.IsNullOrWhiteSpace(qemuValue))
			return;

		if (audioEnabled)
		{
			var audioDevId = BuildAudioDevId(vmId);
			EnsureAudioArgs(args, audioDevId);
			if (!qemuValue.Contains("audiodev=", StringComparison.Ordinal))
				qemuValue = $"{qemuValue},audiodev={audioDevId}";
		}

		args.Add("-vnc");
		args.Add(qemuValue);
	}

	private static string BuildAudioDevId(string vmId)
	{
		if (string.IsNullOrWhiteSpace(vmId))
			return "collabvm95.audio";
		var safe = new string(vmId.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
		return $"{safe}.audio";
	}

	private static void EnsureAudioArgs(List<string> args, string audioDevId)
	{
		if (args.Contains("-audiodev"))
			return;
		args.Add("-audiodev");
		args.Add($"none,id={audioDevId}");
	}

	private static void RemoveArg(List<string> args, string name, int valueCount)
	{
		for (var i = 0; i < args.Count; i++)
		{
			if (args[i] != name)
				continue;
			args.RemoveAt(i);
			for (var removed = 0; removed < valueCount && i < args.Count; removed++)
				args.RemoveAt(i);
			i--;
		}
	}

	private static string EscapeArg(string arg)
	{
		if (arg.IndexOf(' ') < 0 && arg.IndexOf('"') < 0)
			return arg;
		return $"\"{arg.Replace("\"", "\\\"")}\"";
	}
}

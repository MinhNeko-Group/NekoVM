using System.Net;
using System.Net.WebSockets;
using System.Text;

namespace CollabVM.Server.NetworkLayer.WebSockets;

public class CollabVMWebSocketNetworkLayer : ICollabVMNetworkLayer {
    const int INITIAL_RECV_BUF_SIZE = 8192;
    const int MAX_RECV_BUF_SIZE = 12288;

    public bool IsConnected => _socket.State == WebSocketState.Open;
    public IPAddress RemoteIPAddress { get; }
    private readonly WebSocket _socket;
    private byte[] _recvBuf;
    public CollabVMWebSocketNetworkLayer(WebSocket socket, IPAddress ipAddress) {
        _socket = socket;
        RemoteIPAddress = ipAddress;
        _recvBuf = new byte[INITIAL_RECV_BUF_SIZE];
    }

    public async Task CloseAsync(CancellationToken ct = default) {
        if (_socket.State == WebSocketState.Open || _socket.State == WebSocketState.CloseReceived) {
            await _socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, ct);
        }
    }

    public async Task<CollabVMIncomingMessage?> ReceiveAsync(CancellationToken ct = default) {
        if (!IsConnected) {
            return null;
        }

        WebSocketReceiveResult result;
        var offset = 0;
        do {
            result = await _socket.ReceiveAsync(new(_recvBuf, offset, _recvBuf.Length - offset), ct);

            offset += result.Count;

            if ((!result.EndOfMessage) && offset >= _recvBuf.Length - 1) {
                var newSize = _recvBuf.Length + INITIAL_RECV_BUF_SIZE;

                if (newSize >= MAX_RECV_BUF_SIZE) {
                    await CloseAsync(ct);
                    return null;
                }

                var newRecvBuf = new byte[newSize];
                _recvBuf.CopyTo(newRecvBuf, 0);
                _recvBuf = newRecvBuf;
            }

        } while (!result.EndOfMessage);

        switch (result.MessageType) {
            case WebSocketMessageType.Close: {
                    await CloseAsync(ct);
                    return null;
                }
            case WebSocketMessageType.Binary: {
                    return new CollabVMIncomingMessage {
                        IsBinary = true,
                        Bytes = _recvBuf.AsMemory(0, offset)
                    };
                }
            case WebSocketMessageType.Text: {
                    var text = Encoding.UTF8.GetString(_recvBuf, 0, offset);
                    return new CollabVMIncomingMessage {
                        IsBinary = false,
                        Text = text
                    };
                }
            default: {
                    throw new InvalidOperationException("result.MessageType is bogus");
                }
        }
    }

    public async Task SendBinaryAsync(Memory<byte> data, CancellationToken ct = default) {
        await _socket.SendAsync(data, WebSocketMessageType.Binary, true, ct);
    }

    public async Task SendTextAsync(string data, CancellationToken ct = default) {
        var bytes = Encoding.UTF8.GetBytes(data);
        await _socket.SendAsync(bytes, WebSocketMessageType.Text, true, ct);
    }
}

using CollabVM.Server.Connection;
using CollabVM.Server.ProtocolLayer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CollabVM.Server.NetworkLayer.WebSockets;

public class CollabVMWebSocketMiddleware {
    private readonly RequestDelegate _next;
    private readonly ILogger<CollabVMWebSocketMiddleware> _logger;
    public CollabVMWebSocketMiddleware(RequestDelegate next, ILogger<CollabVMWebSocketMiddleware> logger) {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ICollabVMProtocolFactory protocolFactory, ICollabVMConnectionManager connectionManager, IServiceProvider serviceProvider) {
        // Filter to only websocket requests
        if (!context.WebSockets.IsWebSocketRequest) {
            await _next.Invoke(context);
            return;
        }

        // Create scope for this connection
        using var scope = serviceProvider.CreateScope();

        // Get WebSocket protocol
        var protocols = context.WebSockets.WebSocketRequestedProtocols;

        var cvmProtocol = protocolFactory.GetCollabVMProtocol(protocols, scope);

        if (cvmProtocol == null) {
            await Results.Text("Unsupported Protocol", statusCode: 400).ExecuteAsync(context);
            return;
        }

        _logger.LogDebug("Selected protocol {proto} for client at {ip}", cvmProtocol.WebSocketSubProtocol, context.Connection.RemoteIpAddress);

        var socket = await context.WebSockets.AcceptWebSocketAsync(cvmProtocol.WebSocketSubProtocol);
        var networkLayer = new CollabVMWebSocketNetworkLayer(socket, context.Connection.RemoteIpAddress!);

        // Await the entire lifetime of the connection.
        // This is due to the way ASP.NET middleware works. The connection is killed automatically once the middleware chain ends
        await connectionManager.RunConnectionAsync(networkLayer, cvmProtocol, scope);
    }
}

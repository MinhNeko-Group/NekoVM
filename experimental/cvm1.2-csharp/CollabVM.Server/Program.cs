using System.Net;
using CollabVM.Server.Connection;
using CollabVM.Server.Graphics;
using CollabVM.Server.Graphics.Jpeg;
using CollabVM.Server.Identity;
using CollabVM.Server.NetworkLayer.WebSockets;
using CollabVM.Server.Node;
using CollabVM.Server.ProtocolLayer;
using CsToml.Extensions.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CollabVM.Server;

class Program {
    static async Task<int> Main(string[] args) {
        var builder = WebApplication.CreateBuilder();

        // Logging
        builder.Services.AddLogging((options) => {
#if DEBUG
            options.SetMinimumLevel(LogLevel.Trace);
#else
            options.SetMinimumLevel(LogLevel.Information);
#endif
        });
        // Configuration
        var configPath = Environment.GetEnvironmentVariable("COLLABVM_CONFIG_FILE") ?? "./config.toml";
        builder.Configuration.AddTomlFile(configPath);
        var httpConfig = builder.Configuration.GetRequiredSection("HTTP").Get<CvmHttpConfig>();
        // Proxying
        if (httpConfig!.Proxying) {
            builder.Services.Configure<ForwardedHeadersOptions>((options) => {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                foreach (var ip in httpConfig.ProxyAllowedIPs!) {
                    options.KnownProxies.Add(IPAddress.Parse(ip));
                }
            });
        }
        // WebSocket options
        builder.Services.Configure<WebSocketOptions>((options) => {
            // Origin header checking
            if (httpConfig.RestrictOrigin) {
                foreach (var origin in httpConfig.AllowedOrigins!) {
                    options.AllowedOrigins.Add(origin);
                }
            }
        });

        builder.Services.AddSingleton<ICollabVMProtocolFactory, CollabVMProtocolFactory>();
        builder.Services.AddSingleton<ICollabVMConnectionManager, CollabVMConnectionManager>();
        builder.Services.AddSingleton<ICollabVMNodeProvider, CollabVMStaticConfigNodeProvider>();
        builder.Services.AddSingleton<ICollabVMNodeManager, CollabVMNodeManager>();

        builder.Services.AddTransient<ISurface, Surface>();
        builder.Services.AddTransient<IJpegCompressor, TurboJpegCompressor>();
        builder.Services.AddTransient<IImageScaler, SkiaSharpImageScaler>();
        
        builder.Services.AddScoped<IProtocolMessageHandler, ProtocolMessageHandler>();
        builder.Services.AddScoped<INopTimeout, NopTimeout>();

        builder.Services.AddSingleton<GuestUsernameProvider>();
        builder.Services.AddSingleton<ICollabVMIdentityProvider, CollabVMAnonymousIdentityProvider>();

        // Protocols
        builder.Services.AddScoped<CollabVMGuacamoleProtocol>();

        var app = builder.Build();
        if (httpConfig.Proxying) {
            app.UseForwardedHeaders();
        }
        app.UseWebSockets();
        app.UseMiddleware<CollabVMWebSocketMiddleware>();
        // should be removed if we add any other endpoints to this server at some point
        app.Use(async (HttpContext context, RequestDelegate next) => {
            await Results.Text("This endpoint only accepts WebSocket Requests.", statusCode: 426).ExecuteAsync(context);
        });

        // Start VMs
        var nodeManager = app.Services.GetRequiredService<ICollabVMNodeManager>();
        await nodeManager.StartAll();

        app.Lifetime.ApplicationStopping.Register(() => nodeManager.StopAll());

        await app.RunAsync();
        return 0;
    }
}

using System.Net;
using Microsoft.Extensions.Options;
using UsbDeck.Server;
using UsbDeck.Server.Adb;
using UsbDeck.Server.Hub;
using UsbDeck.Server.Metrics;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    // Lê o appsettings.json da pasta do executável, mesmo quando iniciado de outro lugar.
    ContentRootPath = AppContext.BaseDirectory,
});

builder.Services.Configure<DeckOptions>(builder.Configuration.GetSection("UsbDeck"));
var port = builder.Configuration.GetValue("UsbDeck:Port", 8765);

// Só aceita conexões locais. O celular chega aqui pelo túnel do adb reverse, nunca pela rede.
builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, port));

builder.Services.AddSingleton<ClientHub>();
builder.Services.AddHostedService<MetricsService>();
builder.Services.AddHostedService<AdbBridge>();

var app = builder.Build();
app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(10) });

app.MapGet("/health", () => Results.Ok(new { status = "ok", protocol = Protocol.Version }));

app.Map("/ws", async (HttpContext ctx, ClientHub hub) =>
{
    if (!ctx.WebSockets.IsWebSocketRequest)
        return Results.BadRequest("Use WebSocket");
    if (!OriginGuard.IsAllowed(ctx.Request.Headers.Origin))
        return Results.StatusCode(StatusCodes.Status403Forbidden);

    using var socket = await ctx.WebSockets.AcceptWebSocketAsync();
    await hub.RunAsync(socket, Protocol.Hello(Environment.MachineName), ctx.RequestAborted);
    return Results.Empty;
});

app.Logger.LogInformation("USB-Deck ouvindo em ws://127.0.0.1:{Port}/ws", port);
app.Run();

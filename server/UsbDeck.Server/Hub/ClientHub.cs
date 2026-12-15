using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;

namespace UsbDeck.Server.Hub;

/// <summary>Mantém os celulares conectados e distribui mensagens para todos.</summary>
public sealed class ClientHub(ILogger<ClientHub> log)
{
    private sealed class Client(WebSocket socket)
    {
        public WebSocket Socket { get; } = socket;
        public SemaphoreSlim SendLock { get; } = new(1, 1);
    }

    private readonly ConcurrentDictionary<Guid, Client> _clients = new();

    public int Count => _clients.Count;

    /// <summary>Última mensagem de métricas, enviada logo que um celular conecta.</summary>
    public string? LastMetrics { get; set; }

    /// <summary>Mensagens recebidas do celular (comandos). Usado a partir da Fase 2.</summary>
    public event Func<string, Task>? MessageReceived;

    public async Task RunAsync(WebSocket socket, string helloJson, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var client = new Client(socket);
        _clients[id] = client;
        log.LogInformation("Celular conectado ({Count} ativo(s))", _clients.Count);

        try
        {
            await SendAsync(client, helloJson, ct);
            if (LastMetrics is { } last) await SendAsync(client, last, ct);

            var buffer = new byte[16 * 1024];
            while (socket.State == WebSocketState.Open && !ct.IsCancellationRequested)
            {
                using var ms = new MemoryStream();
                WebSocketReceiveResult result;
                do
                {
                    result = await socket.ReceiveAsync(buffer, ct);
                    if (result.MessageType == WebSocketMessageType.Close) return;
                    ms.Write(buffer, 0, result.Count);
                    if (ms.Length > 1024 * 1024) return; // mensagem absurda: derruba a conexão
                } while (!result.EndOfMessage);

                if (result.MessageType == WebSocketMessageType.Text && MessageReceived is { } handler)
                    await handler(Encoding.UTF8.GetString(ms.ToArray()));
            }
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException)
        {
            // Cabo removido ou app fechado: normal.
        }
        finally
        {
            _clients.TryRemove(id, out _);
            log.LogInformation("Celular desconectado ({Count} ativo(s))", _clients.Count);
            if (socket.State == WebSocketState.Open)
            {
                try { await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None); }
                catch { /* já caiu */ }
            }
        }
    }

    public async Task BroadcastAsync(string json, CancellationToken ct)
    {
        foreach (var client in _clients.Values)
        {
            try { await SendAsync(client, json, ct); }
            catch (Exception ex) when (ex is WebSocketException or ObjectDisposedException)
            {
                // A conexão será limpa pelo loop de leitura.
            }
        }
    }

    private static async Task SendAsync(Client client, string json, CancellationToken ct)
    {
        if (client.Socket.State != WebSocketState.Open) return;
        var bytes = Encoding.UTF8.GetBytes(json);
        await client.SendLock.WaitAsync(ct);
        try { await client.Socket.SendAsync(bytes, WebSocketMessageType.Text, true, ct); }
        finally { client.SendLock.Release(); }
    }
}

using Microsoft.Extensions.Options;
using UsbDeck.Server.Hub;

namespace UsbDeck.Server.Metrics;

/// <summary>Coleta métricas em intervalo fixo e envia para todos os celulares conectados.</summary>
public sealed class MetricsService(
    ClientHub hub,
    IOptions<DeckOptions> options,
    ILogger<MetricsService> log,
    ILoggerFactory loggerFactory) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        // A LibreHardwareMonitor é síncrona e pode levar alguns segundos para abrir: roda fora do pipeline HTTP.
        await Task.Yield();
        using var provider = await OpenProviderAsync(ct);
        var interval = TimeSpan.FromMilliseconds(Math.Max(250, options.Value.MetricsIntervalMs));
        using var timer = new PeriodicTimer(interval);

        do
        {
            // Sem ninguém conectado, não gasta CPU lendo sensores.
            if (hub.Count == 0) continue;
            try
            {
                var snapshot = provider.Read();
                var json = Protocol.Envelope("metrics", snapshot);
                hub.LastMetrics = json;
                await hub.BroadcastAsync(json, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "Falha ao ler métricas");
            }
        } while (await timer.WaitForNextTickAsync(ct));
    }

    /// <summary>Se a leitura de sensores falhar ao abrir, o servidor continua de pé e tenta de novo.</summary>
    private async Task<LhmMetricsProvider> OpenProviderAsync(CancellationToken ct)
    {
        while (true)
        {
            try
            {
                return new LhmMetricsProvider(loggerFactory.CreateLogger<LhmMetricsProvider>());
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Não consegui abrir os sensores de hardware; tentando de novo em 30s");
                await Task.Delay(TimeSpan.FromSeconds(30), ct);
            }
        }
    }
}

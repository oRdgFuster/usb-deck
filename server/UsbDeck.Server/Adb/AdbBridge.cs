using System.Diagnostics;
using Microsoft.Extensions.Options;

namespace UsbDeck.Server.Adb;

/// <summary>
/// Vigia o adb e, a cada celular plugado, cria o túnel "adb reverse": no celular, 127.0.0.1:porta
/// passa a apontar para 127.0.0.1:porta no PC, pelo cabo USB. Nada de IP ou Wi-Fi.
/// </summary>
public sealed class AdbBridge(IOptions<DeckOptions> options, ILogger<AdbBridge> log) : BackgroundService
{
    private static readonly TimeSpan Refresh = TimeSpan.FromSeconds(20);
    private readonly Dictionary<string, DateTime> _reversed = new();
    private readonly HashSet<string> _warnedUnauthorized = new();

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var opt = options.Value;
        string? adb = null;
        var lastNotFoundLog = DateTime.MinValue;
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(Math.Max(500, opt.AdbPollIntervalMs)));

        do
        {
            adb ??= AdbLocator.Find(opt.AdbPath);
            if (adb is null)
            {
                if (DateTime.UtcNow - lastNotFoundLog > TimeSpan.FromSeconds(30))
                {
                    lastNotFoundLog = DateTime.UtcNow;
                    log.LogWarning("adb.exe não encontrado. Coloque a pasta platform-tools ao lado do servidor ou configure AdbPath.");
                }
                continue;
            }

            try { await TickAsync(adb, opt, ct); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "Erro ao conversar com o adb");
            }
        } while (await timer.WaitForNextTickAsync(ct));
    }

    private async Task TickAsync(string adb, DeckOptions opt, CancellationToken ct)
    {
        var (ok, output) = await RunAsync(adb, "devices", ct);
        if (!ok) return;

        var ready = AdbParser.ReadyDevices(output);

        foreach (var serial in AdbParser.UnauthorizedDevices(output))
            if (_warnedUnauthorized.Add(serial))
                log.LogWarning("Celular {Serial} pediu autorização: aceite o aviso de depuração USB na tela dele.", serial);

        foreach (var gone in _reversed.Keys.Except(ready).ToList())
        {
            _reversed.Remove(gone);
            log.LogInformation("Celular {Serial} desconectado do USB", gone);
        }

        foreach (var serial in ready)
        {
            var isNew = !_reversed.TryGetValue(serial, out var last);
            // Reaplica de tempos em tempos: se o servidor do adb reiniciar, o túnel some sem aviso.
            if (!isNew && DateTime.UtcNow - last < Refresh) continue;

            var port = opt.Port.ToString();
            var (reversedOk, err) = await RunAsync(adb, $"-s {serial} reverse tcp:{port} tcp:{port}", ct);
            if (!reversedOk)
            {
                log.LogWarning("Falha no adb reverse para {Serial}: {Error}", serial, err.Trim());
                continue;
            }
            _reversed[serial] = DateTime.UtcNow;
            _warnedUnauthorized.Remove(serial);

            if (isNew)
            {
                log.LogInformation("Túnel USB ativo para {Serial} (porta {Port})", serial, port);
                if (opt.AutoLaunchApp)
                    await RunAsync(adb, $"-s {serial} shell am start -n {opt.AndroidPackage}/.MainActivity", ct);
            }
        }
    }

    private static async Task<(bool ok, string output)> RunAsync(string adb, string args, CancellationToken ct)
    {
        using var proc = new Process
        {
            StartInfo = new ProcessStartInfo(adb, args)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            },
        };
        proc.Start();
        var stdout = proc.StandardOutput.ReadToEndAsync(ct);
        var stderr = proc.StandardError.ReadToEndAsync(ct);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        try
        {
            await proc.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            try { proc.Kill(entireProcessTree: true); } catch { /* já saiu */ }
            return (false, "tempo esgotado");
        }

        var output = await stdout + await stderr;
        return (proc.ExitCode == 0, output);
    }
}

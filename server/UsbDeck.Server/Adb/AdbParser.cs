namespace UsbDeck.Server.Adb;

public static class AdbParser
{
    /// <summary>
    /// Lê a saída de "adb devices" e devolve os seriais prontos para uso (estado "device").
    /// Estados "unauthorized" e "offline" são ignorados: o celular ainda não aceitou a depuração.
    /// </summary>
    public static IReadOnlyList<string> ReadyDevices(string output) =>
        output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(line => !line.StartsWith("List of devices", StringComparison.OrdinalIgnoreCase) &&
                           !line.StartsWith('*'))
            .Select(line => line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Where(parts => parts.Length >= 2 && parts[1] == "device")
            .Select(parts => parts[0])
            .ToList();

    /// <summary>Lista os seriais em estado "unauthorized" (precisa aceitar o aviso no celular).</summary>
    public static IReadOnlyList<string> UnauthorizedDevices(string output) =>
        output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line => line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Where(parts => parts.Length >= 2 && parts[1] == "unauthorized")
            .Select(parts => parts[0])
            .ToList();
}

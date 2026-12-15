namespace UsbDeck.Server.Metrics;

public enum SensorKind { Load, Temperature, Clock, Data, SmallData, Other }

/// <summary>Leitura de um sensor, desacoplada da LibreHardwareMonitor para poder ser testada.</summary>
public sealed record SensorReading(SensorKind Kind, string Name, float? Value);

public sealed record HardwareReading(string Name, IReadOnlyList<SensorReading> Sensors);

/// <summary>
/// Escolhe, entre os vários sensores que a LibreHardwareMonitor expõe, os que fazem sentido no painel.
/// Os nomes variam entre Intel/AMD e versões de driver, por isso há sempre um plano B.
/// </summary>
public static class SensorSelector
{
    public static CpuInfo Cpu(HardwareReading hw)
    {
        var load = Find(hw, SensorKind.Load, "CPU Total");

        // AMD Ryzen: "Core (Tctl/Tdie)"; Intel: "CPU Package". Senão, a maior temperatura disponível.
        var temp = Find(hw, SensorKind.Temperature, "Core (Tctl/Tdie)", "CPU Package", "Tctl", "Tdie", "Package")
                   ?? Max(hw, SensorKind.Temperature);

        // Clock efetivo: maior clock entre os núcleos (ignora "Bus Speed").
        var clock = hw.Sensors
            .Where(s => s.Kind == SensorKind.Clock && s.Value is > 0 &&
                        !s.Name.Contains("Bus", StringComparison.OrdinalIgnoreCase))
            .Select(s => s.Value)
            .DefaultIfEmpty(null)
            .Max();

        return new CpuInfo(hw.Name, Round(load), Round(temp), Round(clock, 0));
    }

    public static GpuInfo Gpu(HardwareReading hw)
    {
        var load = Find(hw, SensorKind.Load, "GPU Core", "D3D 3D") ?? Max(hw, SensorKind.Load);
        var temp = Find(hw, SensorKind.Temperature, "GPU Core", "GPU Hot Spot") ?? Max(hw, SensorKind.Temperature);
        var used = Find(hw, SensorKind.SmallData, "GPU Memory Used", "D3D Dedicated Memory Used");
        var total = Find(hw, SensorKind.SmallData, "GPU Memory Total", "D3D Dedicated Memory Total");
        return new GpuInfo(hw.Name, Round(load), Round(temp), Round(used, 0), Round(total, 0));
    }

    public static RamInfo Ram(HardwareReading hw)
    {
        var used = Find(hw, SensorKind.Data, "Memory Used");
        var available = Find(hw, SensorKind.Data, "Memory Available");
        var load = Find(hw, SensorKind.Load, "Memory");
        float? total = used is not null && available is not null ? used + available : null;
        return new RamInfo(Round(used), Round(total), Round(load));
    }

    /// <summary>
    /// Em PCs com GPU integrada + dedicada, prefere a que tem mais memória dedicada
    /// (normalmente a placa de vídeo de verdade).
    /// </summary>
    public static HardwareReading? PickMainGpu(IReadOnlyList<HardwareReading> gpus) =>
        gpus.OrderByDescending(g => Find(g, SensorKind.SmallData, "GPU Memory Total", "D3D Dedicated Memory Total") ?? 0f)
            .ThenByDescending(g => g.Sensors.Count)
            .FirstOrDefault();

    private static float? Find(HardwareReading hw, SensorKind kind, params string[] names)
    {
        foreach (var name in names)
        {
            var exact = hw.Sensors.FirstOrDefault(s => s.Kind == kind && s.Value is not null &&
                                                       s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (exact is not null) return exact.Value;
        }
        foreach (var name in names)
        {
            var partial = hw.Sensors.FirstOrDefault(s => s.Kind == kind && s.Value is not null &&
                                                         s.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
            if (partial is not null) return partial.Value;
        }
        return null;
    }

    private static float? Max(HardwareReading hw, SensorKind kind) =>
        hw.Sensors.Where(s => s.Kind == kind && s.Value is not null).Select(s => s.Value).DefaultIfEmpty(null).Max();

    private static float? Round(float? v, int digits = 1) =>
        v is null || float.IsNaN(v.Value) ? null : MathF.Round(v.Value, digits);
}

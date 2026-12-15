using LibreHardwareMonitor.Hardware;

namespace UsbDeck.Server.Metrics;

/// <summary>Lê CPU, GPU e RAM pela LibreHardwareMonitor. Só funciona no Windows.</summary>
public sealed class LhmMetricsProvider : IDisposable
{
    private readonly Computer _computer;
    private readonly ILogger<LhmMetricsProvider> _log;
    private bool _loggedTempWarning;

    public LhmMetricsProvider(ILogger<LhmMetricsProvider> log)
    {
        _log = log;
        _computer = new Computer
        {
            IsCpuEnabled = true,
            IsGpuEnabled = true,
            IsMemoryEnabled = true,
        };
        _computer.Open();
        foreach (var hw in _computer.Hardware)
            _log.LogInformation("Hardware detectado: {Type} {Name}", hw.HardwareType, hw.Name);
    }

    public MetricsSnapshot Read()
    {
        var cpus = new List<HardwareReading>();
        var gpus = new List<HardwareReading>();
        HardwareReading? memory = null;

        foreach (var hw in _computer.Hardware)
        {
            hw.Update();
            foreach (var sub in hw.SubHardware) sub.Update();

            var reading = ToReading(hw);
            switch (hw.HardwareType)
            {
                case HardwareType.Cpu: cpus.Add(reading); break;
                case HardwareType.GpuAmd or HardwareType.GpuNvidia or HardwareType.GpuIntel: gpus.Add(reading); break;
                case HardwareType.Memory when memory is null: memory = reading; break;
            }
        }

        var cpu = cpus.Count > 0 ? SensorSelector.Cpu(cpus[0]) : null;
        var gpuHw = SensorSelector.PickMainGpu(gpus);
        var gpu = gpuHw is null ? null : SensorSelector.Gpu(gpuHw);
        var ram = memory is null ? null : SensorSelector.Ram(memory);

        if (cpu is { Temperature: null } && !_loggedTempWarning)
        {
            _loggedTempWarning = true;
            _log.LogWarning("Temperatura da CPU indisponível. Rode como administrador e confira se o driver PawnIO está instalado (veja o README).");
        }

        return new MetricsSnapshot(cpu, gpu, ram, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
    }

    private static HardwareReading ToReading(IHardware hw)
    {
        var sensors = hw.Sensors.Concat(hw.SubHardware.SelectMany(s => s.Sensors))
            .Select(s => new SensorReading(MapKind(s.SensorType), s.Name, s.Value))
            .ToList();
        return new HardwareReading(hw.Name, sensors);
    }

    private static SensorKind MapKind(SensorType t) => t switch
    {
        SensorType.Load => SensorKind.Load,
        SensorType.Temperature => SensorKind.Temperature,
        SensorType.Clock => SensorKind.Clock,
        SensorType.Data => SensorKind.Data,
        SensorType.SmallData => SensorKind.SmallData,
        _ => SensorKind.Other,
    };

    public void Dispose() => _computer.Close();
}

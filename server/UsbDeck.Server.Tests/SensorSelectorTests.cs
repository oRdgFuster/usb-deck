using UsbDeck.Server.Metrics;

namespace UsbDeck.Server.Tests;

public class SensorSelectorTests
{
    private static SensorReading S(SensorKind k, string n, float? v) => new(k, n, v);

    [Fact]
    public void Cpu_AmdRyzen_UsesTctlTemperatureAndHighestCoreClock()
    {
        var hw = new HardwareReading("AMD Ryzen 5 5600X",
        [
            S(SensorKind.Load, "CPU Core #1", 10),
            S(SensorKind.Load, "CPU Total", 23.456f),
            S(SensorKind.Temperature, "Core (Tctl/Tdie)", 61.24f),
            S(SensorKind.Temperature, "CCD1 (Tdie)", 70),
            S(SensorKind.Clock, "Bus Speed", 100),
            S(SensorKind.Clock, "Core #1", 4450.6f),
            S(SensorKind.Clock, "Core #2", 3700),
        ]);

        var cpu = SensorSelector.Cpu(hw);

        Assert.Equal(23.5f, cpu.Load);
        Assert.Equal(61.2f, cpu.Temperature);
        Assert.Equal(4451f, cpu.ClockMhz);
    }

    [Fact]
    public void Cpu_Intel_UsesPackageTemperature()
    {
        var hw = new HardwareReading("Intel Core i5",
        [
            S(SensorKind.Temperature, "CPU Core #1", 80),
            S(SensorKind.Temperature, "CPU Package", 65),
        ]);
        Assert.Equal(65f, SensorSelector.Cpu(hw).Temperature);
    }

    [Fact]
    public void Cpu_WithoutDriver_ReturnsNullTemperature()
    {
        var hw = new HardwareReading("CPU", [S(SensorKind.Load, "CPU Total", 5), S(SensorKind.Temperature, "Core (Tctl/Tdie)", null)]);
        Assert.Null(SensorSelector.Cpu(hw).Temperature);
    }

    [Fact]
    public void Gpu_Amd_ReadsLoadTemperatureAndVram()
    {
        var hw = new HardwareReading("AMD Radeon RX 6600",
        [
            S(SensorKind.Load, "GPU Core", 47),
            S(SensorKind.Temperature, "GPU Core", 55),
            S(SensorKind.Temperature, "GPU Hot Spot", 70),
            S(SensorKind.SmallData, "GPU Memory Used", 2048.4f),
            S(SensorKind.SmallData, "GPU Memory Total", 8176),
        ]);

        var gpu = SensorSelector.Gpu(hw);

        Assert.Equal(new GpuInfo("AMD Radeon RX 6600", 47, 55, 2048, 8176), gpu);
    }

    [Fact]
    public void PickMainGpu_PrefersDedicatedCardOverIntegrated()
    {
        var integrated = new HardwareReading("AMD Radeon(TM) Graphics", [S(SensorKind.SmallData, "GPU Memory Total", 512)]);
        var dedicated = new HardwareReading("AMD Radeon RX 6600", [S(SensorKind.SmallData, "GPU Memory Total", 8176)]);

        Assert.Same(dedicated, SensorSelector.PickMainGpu([integrated, dedicated]));
        Assert.Null(SensorSelector.PickMainGpu([]));
    }

    [Fact]
    public void Ram_ComputesTotalFromUsedAndAvailable()
    {
        var hw = new HardwareReading("Generic Memory",
        [
            S(SensorKind.Data, "Memory Used", 9.87f),
            S(SensorKind.Data, "Memory Available", 6.13f),
            S(SensorKind.Load, "Memory", 61.7f),
            S(SensorKind.Data, "Virtual Memory Used", 20),
        ]);

        Assert.Equal(new RamInfo(9.9f, 16f, 61.7f), SensorSelector.Ram(hw));
    }
}

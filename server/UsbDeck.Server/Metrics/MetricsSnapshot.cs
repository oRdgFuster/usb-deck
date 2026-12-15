namespace UsbDeck.Server.Metrics;

public sealed record CpuInfo(string Name, float? Load, float? Temperature, float? ClockMhz);

public sealed record GpuInfo(string Name, float? Load, float? Temperature, float? VramUsedMb, float? VramTotalMb);

public sealed record RamInfo(float? UsedGb, float? TotalGb, float? Load);

public sealed record MetricsSnapshot(CpuInfo? Cpu, GpuInfo? Gpu, RamInfo? Ram, long Timestamp);

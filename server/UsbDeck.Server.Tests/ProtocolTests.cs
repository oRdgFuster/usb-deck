using System.Text.Json;
using UsbDeck.Server.Hub;
using UsbDeck.Server.Metrics;

namespace UsbDeck.Server.Tests;

public class ProtocolTests
{
    [Fact]
    public void Metrics_AreSerializedAsCamelCaseEnvelope()
    {
        var snap = new MetricsSnapshot(new CpuInfo("cpu", 1, null, 2), null, new RamInfo(1, 2, 50), 123);
        using var doc = JsonDocument.Parse(Protocol.Envelope("metrics", snap));
        var root = doc.RootElement;

        Assert.Equal("metrics", root.GetProperty("type").GetString());
        var data = root.GetProperty("data");
        Assert.Equal(1, data.GetProperty("cpu").GetProperty("load").GetDouble());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("cpu").GetProperty("temperature").ValueKind);
        Assert.Equal(JsonValueKind.Null, data.GetProperty("gpu").ValueKind);
        Assert.Equal(123, data.GetProperty("timestamp").GetInt64());
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("https://evil.example", false)]
    [InlineData("null", false)]
    public void OriginGuard_RejectsBrowserConnections(string? origin, bool allowed) =>
        Assert.Equal(allowed, OriginGuard.IsAllowed(origin));
}

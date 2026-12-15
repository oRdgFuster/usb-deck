using UsbDeck.Server.Adb;

namespace UsbDeck.Server.Tests;

public class AdbParserTests
{
    private const string Output = """
        * daemon not running; starting now at tcp:5037
        * daemon started successfully
        List of devices attached
        ZY22ABCDEF	device
        emulator-5554	offline
        ZY22XYZ123	unauthorized

        """;

    [Fact]
    public void ReadyDevices_ReturnsOnlyDevicesInDeviceState() =>
        Assert.Equal(["ZY22ABCDEF"], AdbParser.ReadyDevices(Output));

    [Fact]
    public void UnauthorizedDevices_AreReportedSeparately() =>
        Assert.Equal(["ZY22XYZ123"], AdbParser.UnauthorizedDevices(Output));

    [Fact]
    public void ReadyDevices_HandlesWindowsLineEndingsAndEmptyList()
    {
        Assert.Equal(["abc"], AdbParser.ReadyDevices("List of devices attached\r\nabc\tdevice\r\n\r\n"));
        Assert.Empty(AdbParser.ReadyDevices("List of devices attached\r\n\r\n"));
    }
}

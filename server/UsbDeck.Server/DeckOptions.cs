namespace UsbDeck.Server;

/// <summary>Configuração lida da seção "UsbDeck" do appsettings.json.</summary>
public sealed class DeckOptions
{
    public int Port { get; set; } = 8765;
    public int MetricsIntervalMs { get; set; } = 1000;
    /// <summary>Caminho do adb.exe. Vazio = procurar automaticamente.</summary>
    public string AdbPath { get; set; } = "";
    public int AdbPollIntervalMs { get; set; } = 2000;
    /// <summary>Abre o app no celular assim que ele é conectado.</summary>
    public bool AutoLaunchApp { get; set; } = true;
    public string AndroidPackage { get; set; } = "io.usbdeck.app";
}

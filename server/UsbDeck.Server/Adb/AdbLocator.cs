namespace UsbDeck.Server.Adb;

public static class AdbLocator
{
    /// <summary>
    /// Procura o adb.exe, nesta ordem: caminho configurado, pasta platform-tools ao lado do servidor,
    /// PATH do Windows e SDK padrão do Android Studio.
    /// </summary>
    public static string? Find(string? configured)
    {
        var candidates = new List<string>();
        if (!string.IsNullOrWhiteSpace(configured)) candidates.Add(configured);

        candidates.Add(Path.Combine(AppContext.BaseDirectory, "platform-tools", "adb.exe"));

        var path = Environment.GetEnvironmentVariable("PATH") ?? "";
        candidates.AddRange(path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(dir => Path.Combine(dir.Trim('"'), "adb.exe")));

        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!string.IsNullOrEmpty(localAppData))
            candidates.Add(Path.Combine(localAppData, "Android", "Sdk", "platform-tools", "adb.exe"));

        return candidates.FirstOrDefault(File.Exists);
    }
}

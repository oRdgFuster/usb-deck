namespace UsbDeck.Server.Hub;

/// <summary>
/// O servidor escuta só em 127.0.0.1, mas qualquer site aberto no navegador do PC também consegue abrir
/// um WebSocket para localhost. Navegadores sempre mandam o cabeçalho Origin; o app Android não manda.
/// Recusar conexões com Origin impede que uma página web controle o PC pelos atalhos (Fase 4).
/// </summary>
public static class OriginGuard
{
    public static bool IsAllowed(string? origin) => string.IsNullOrWhiteSpace(origin);
}

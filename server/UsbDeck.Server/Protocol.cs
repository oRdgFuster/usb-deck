using System.Text.Json;
using System.Text.Json.Serialization;

namespace UsbDeck.Server;

/// <summary>
/// Protocolo PC ⇄ celular: mensagens JSON no formato { "type": "...", "data": { ... } }.
/// Veja docs/ARQUITETURA.md para a lista completa.
/// </summary>
public static class Protocol
{
    public const int Version = 1;

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public static string Envelope(string type, object data) =>
        JsonSerializer.Serialize(new { type, data }, Json);

    public static string Hello(string hostName) =>
        Envelope("hello", new { protocol = Version, host = hostName });
}

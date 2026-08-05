using System.Text.Json.Serialization;

namespace OpenTaragui.Api.DTOs.MikrotikInterface.Bridge
{
    public class BridgeGetPortResponse
    {
        [JsonPropertyName(".id")]
        public string RemoteId { get; set; } = string.Empty;

        [JsonPropertyName("bridge")]
        public string Bridge { get; set; } = string.Empty;

        [JsonPropertyName("interface")]
        public string Interface { get; set; } = string.Empty;

        [JsonPropertyName("disabled")]
        public string? Disabled { get; set; }
    }
}
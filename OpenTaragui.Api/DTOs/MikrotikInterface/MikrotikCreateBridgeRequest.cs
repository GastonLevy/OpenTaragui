using System.Text.Json.Serialization;

namespace OpenTaragui.Api.DTOs.MikrotikInterface
{
    public class MikrotikCreateBridgeRequest
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("disabled")]
        public string Disabled { get; set; } = "no";

        [JsonPropertyName("comment")]
        public string? Comment { get; set; }
    }
}
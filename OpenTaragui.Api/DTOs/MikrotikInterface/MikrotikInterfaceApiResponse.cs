using System.Text.Json.Serialization;

namespace OpenTaragui.Api.DTOs.MikrotikInterface
{
    public class MikrotikInterfaceApiResponse
    {
        [JsonPropertyName(".id")]
        public string RemoteId { get; set; } = string.Empty;

        [JsonPropertyName("default-name")]
        public string? DefaultName { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("mac-address")]
        public string? MacAddress { get; set; }

        [JsonPropertyName("disabled")]
        public string Disabled { get; set; } = string.Empty;

        [JsonPropertyName("comment")]
        public string? Comment { get; set; }
    }
}
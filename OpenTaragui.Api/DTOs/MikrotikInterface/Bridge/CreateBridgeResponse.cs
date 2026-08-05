using System.Text.Json.Serialization;

namespace OpenTaragui.Api.DTOs.MikrotikInterface.Bridge
{
    public class CreateBridgeResponse
    {
        [JsonPropertyName(".id")]
        public string RemoteId { get; set; } = string.Empty;
    }
}

using System.Text.Json.Serialization;

namespace OpenTaragui.Api.DTOs.MikrotikInterface.Bridge
{
    public class CreateBridgePortResponse
    {
        [JsonPropertyName(".id")]
        public string RemoteId { get; set; } = string.Empty;
    }
}

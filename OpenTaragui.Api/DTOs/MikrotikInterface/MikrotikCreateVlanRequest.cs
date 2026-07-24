using System.Text.Json.Serialization;

public class MikrotikCreateVlanRequest
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = null!;

    [JsonPropertyName("vlan-id")]
    public int VlanId { get; set; }

    [JsonPropertyName("interface")]
    public string ParentInterfaceName { get; set; } = null!;

    [JsonPropertyName("comment")]
    public string? Comment { get; set; }
}
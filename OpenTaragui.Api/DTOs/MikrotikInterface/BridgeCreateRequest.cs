namespace OpenTaragui.Api.DTOs.Bridge
{
    public class BridgeCreateRequest
    {
        public int MikrotikId { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? Comment { get; set; }

        public bool IsDisabled { get; set; }
    }
}
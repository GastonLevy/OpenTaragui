namespace OpenTaragui.Api.DTOs.MikrotikInterface.Bridge
{
    public class BridgeCreateResponse
    {
        public int Id { get; set; }

        public string RemoteId { get; set; } = string.Empty;

        public int MikrotikId { get; set; }

        public string Name { get; set; } = string.Empty;

        public bool IsDisabled { get; set; }

        public string? Comment { get; set; }
    }
}
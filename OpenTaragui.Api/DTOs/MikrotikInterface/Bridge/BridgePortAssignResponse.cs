namespace OpenTaragui.Api.DTOs.MikrotikInterface.Bridge
{
    public class BridgePortAssignResponse
    {
        public int Id { get; set; }

        public string RemoteId { get; set; } = string.Empty;

        public int BridgeId { get; set; }

        public int InterfaceId { get; set; }

        public bool IsDisabled { get; set; }
    }
}
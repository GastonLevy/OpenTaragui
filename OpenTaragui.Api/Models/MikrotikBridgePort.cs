namespace OpenTaragui.Api.Models
{
    public class MikrotikBridgePort
    {
        public int Id { get; set; }

        public string? RemoteId { get; set; }

        public int BridgeId { get; set; }
        public MikrotikInterface Bridge { get; set; } = null!;

        public int InterfaceId { get; set; }
        public MikrotikInterface Interface { get; set; } = null!;

        public bool IsDisabled { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
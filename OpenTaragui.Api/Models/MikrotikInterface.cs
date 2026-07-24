using OpenTaragui.Api.Enums;

namespace OpenTaragui.Api.Models
{
    public class MikrotikInterface
    {
        public int Id { get; set; }
        public string RemoteId { get; set; } = string.Empty;
        public int MikrotikId { get; set; }
        public MikrotikDevice Mikrotik { get; set; } = null!;
        public string Name { get; set; } = string.Empty;
        public bool IsPhysical { get; set; }
        public MikrotikInterfaceType Type { get; set; }
        public string? MacAddress { get; set; }
        public bool IsDisabled { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}

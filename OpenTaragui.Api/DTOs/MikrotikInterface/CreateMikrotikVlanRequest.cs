namespace OpenTaragui.Api.DTOs.Mikrotik.Interfaces
{
    public class CreateMikrotikVlanRequest
    {
        public string Name { get; set; } = string.Empty;

        public int VlanId { get; set; }

        public string ParentInterfaceName { get; set; } = string.Empty;

        public bool IsDisabled { get; set; }

        public string? Comment { get; set; }
    }
}
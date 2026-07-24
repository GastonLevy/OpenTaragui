using OpenTaragui.Api.Enums;
using System.ComponentModel.DataAnnotations;

namespace OpenTaragui.Api.DTOs.MikrotikInterface
{
    public class InterfaceGetOneRequest
    {
        [Range(1, int.MaxValue)]
        public int MikrotikId { get; set; }
        [Required]
        [StringLength(100, MinimumLength = 4)]
        public string Name { get; set; } = string.Empty;
        [Required]
        public MikrotikInterfaceType Type { get; set; }
        public string? MacAddress { get; set; }
        public bool IsDisabled { get; set; } = true;
        public string? Comment { get; set; }
    }
}

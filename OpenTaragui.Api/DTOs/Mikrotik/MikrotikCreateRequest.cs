using System.ComponentModel.DataAnnotations;

namespace OpenTaragui.Api.DTOs.Mikrotik
{
    public class MikrotikCreateRequest
    {
        [Required]
        [StringLength(100, MinimumLength = 1)]
        public string Name { get; set; } = string.Empty;
        [Required]
        [StringLength(100, MinimumLength = 8)]
        public string ManagementIp { get; set; } = string.Empty;
        [Required]
        [StringLength(128, MinimumLength = 3)]
        public string Username { get; set; } = string.Empty;
        [Required]
        [StringLength(128, MinimumLength = 3)]
        public string Password { get; set; } = string.Empty;
        public int? ApiPort { get; set; } = 8729;
        public Boolean IsActive { get; set; } = false;
    }
}


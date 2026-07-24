namespace OpenTaragui.Api.Models
{
    public class MikrotikDevice
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ManagementIp { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public int? ApiPort { get; set; }
        public Boolean IsActive { get; set; }
        public DateTime? LastCheckedAt { get; set; }
        public Boolean isOnline { get; set; } = false;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}

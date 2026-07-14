using Microsoft.EntityFrameworkCore;
using OpenTaragui.Api.Models;

namespace OpenTaragui.Api.Data
{
    public class OpenTaraguiContext : DbContext
    {
        public OpenTaraguiContext(DbContextOptions<OpenTaraguiContext> options) : base(options) { }

        public DbSet<User> Users { get; set; } = null!;
    }
}

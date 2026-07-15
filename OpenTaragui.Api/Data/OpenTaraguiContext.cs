using Microsoft.EntityFrameworkCore;
using OpenTaragui.Api.Models;

namespace OpenTaragui.Api.Data
{
    public class OpenTaraguiContext : DbContext
    {
        public OpenTaraguiContext(DbContextOptions<OpenTaraguiContext> options) : base(options) { }

        public DbSet<User> Users { get; set; } = null!;
        public DbSet<Mikrotik> Mikrotiks { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Mikrotik>()
                .HasIndex(x => x.Name)
                .IsUnique();

            modelBuilder.Entity<Mikrotik>()
                .HasIndex(x => x.ManagementIp)
                .IsUnique();
        }
    }
}

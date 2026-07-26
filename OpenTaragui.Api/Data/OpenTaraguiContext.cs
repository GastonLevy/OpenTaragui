using Microsoft.EntityFrameworkCore;
using OpenTaragui.Api.Models;

namespace OpenTaragui.Api.Data
{
    public class OpenTaraguiContext : DbContext
    {
        public OpenTaraguiContext(DbContextOptions<OpenTaraguiContext> options) : base(options) { }

        public DbSet<User> Users { get; set; } = null!;
        public DbSet<MikrotikDevice> Mikrotiks { get; set; } = null!;
        public DbSet<MikrotikInterface> Interfaces { get; set; } = null!;
        public DbSet<MikrotikBridgePort> MikrotikBridgePorts { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<MikrotikDevice>()
                .HasIndex(x => x.Name)
                .IsUnique();

            modelBuilder.Entity<MikrotikDevice>()
                .HasIndex(x => x.ManagementIp)
                .IsUnique();

            modelBuilder.Entity<MikrotikInterface>()
                .HasIndex(x => new { x.MikrotikId, x.Name })
                .IsUnique();

            modelBuilder.Entity<MikrotikInterface>()
                .HasIndex(x => new { x.MikrotikId, x.MacAddress })
                .IsUnique();

            modelBuilder.Entity<MikrotikInterface>()
                .Property(x => x.Type)
                .HasConversion<string>()
                .HasMaxLength(50);

            modelBuilder.Entity<MikrotikInterface>()
                .HasOne(x => x.Mikrotik)
                .WithMany()
                .HasForeignKey(x => x.MikrotikId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MikrotikInterface>()
                .HasIndex(x => new { x.MikrotikId, x.RemoteId })
                .IsUnique();

            modelBuilder.Entity<MikrotikBridgePort>()
                .HasIndex(x => x.InterfaceId)
                .IsUnique();
        }
    }
}

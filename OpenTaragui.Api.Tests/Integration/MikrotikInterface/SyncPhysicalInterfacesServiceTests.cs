using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OpenTaragui.Api.Data;
using OpenTaragui.Api.DTOs.MikrotikInterface;
using OpenTaragui.Api.Enums;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.Mikro;
using OpenTaragui.Api.Services.MikrotikInterface;
using OpenTaragui.Api.Services.Security;
using OpenTaragui.Api.Tests.Infrastructure;

namespace OpenTaragui.Api.Tests.Integration.MikrotikInterface
{
    public class SyncPhysicalInterfacesServiceTests
        : IClassFixture<OpenTaraguiWebApplicationFactory>
    {
        private readonly OpenTaraguiWebApplicationFactory _factory;

        public SyncPhysicalInterfacesServiceTests(
            OpenTaraguiWebApplicationFactory factory
        )
        {
            _factory = factory;
        }

        [Fact]
        public async Task SyncInterfacesAsync_CreatesPhysicalInterfaces_WhenTheyDoNotExist()
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            OpenTaraguiContext context =
                scope.ServiceProvider
                    .GetRequiredService<OpenTaraguiContext>();

            MikrotikPasswordEncryptionService encryptionService =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikPasswordEncryptionService>();

            MikrotikInterfaceSyncService syncService =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikInterfaceSyncService>();

            MikrotikDevice mikrotik = new MikrotikDevice()
            {
                Name = "Physical Interfaces Test",
                ManagementIp = "192.168.0.206",
                Username = "admin",
                Password = encryptionService.Encrypt("contrasena-correcta"),
                ApiPort = 8443,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            context.Mikrotiks.Add(mikrotik);
            await context.SaveChangesAsync();

            Assert.Empty(
                await context.Interfaces
                    .Where(x =>
                        x.MikrotikId == mikrotik.Id &&
                        x.IsPhysical
                    )
                    .ToListAsync()
            );

            await syncService.SyncInterfacesAsync(mikrotik);

            List<Models.MikrotikInterface> storedInterfaces =
                await context.Interfaces
                    .Where(x =>
                        x.MikrotikId == mikrotik.Id &&
                        x.IsPhysical
                    )
                    .ToListAsync();

            Assert.NotEmpty(storedInterfaces);

            Assert.Contains(
                storedInterfaces,
                x =>
                    x.Name == "ether1" &&
                    x.Type == MikrotikInterfaceType.Ethernet &&
                    !string.IsNullOrWhiteSpace(x.MacAddress)
            );
        }

        [Fact]
        public async Task SyncInterfacesAsync_UpdatesPhysicalInterfaces_WhenTheyAlreadyExist()
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            OpenTaraguiContext context =
                scope.ServiceProvider
                    .GetRequiredService<OpenTaraguiContext>();

            MikrotikPasswordEncryptionService encryptionService =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikPasswordEncryptionService>();

            MikrotikApiClient mikrotikApiClient =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikApiClient>();

            MikrotikInterfaceSyncService syncService =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikInterfaceSyncService>();

            MikrotikDevice? mikrotik =
                await context.Mikrotiks.FirstOrDefaultAsync(x =>
                    x.ManagementIp == "192.168.0.206"
                );

            if (mikrotik == null)
            {
                mikrotik = new MikrotikDevice()
                {
                    Name = "Physical Interfaces Update Test",
                    ManagementIp = "192.168.0.206",
                    Username = "admin",
                    Password = encryptionService.Encrypt("contrasena-correcta"),
                    ApiPort = 8443,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                context.Mikrotiks.Add(mikrotik);
                await context.SaveChangesAsync();
            }

            List<MikrotikInterfaceApiResponse> apiInterfaces =
                await mikrotikApiClient.GetInterfacesAsync(mikrotik);

            MikrotikInterfaceApiResponse ether1 =
                Assert.Single(
                    apiInterfaces,
                    x => x.Name == "ether1"
                );

            await context.Interfaces
                .Where(x =>
                    x.MikrotikId == mikrotik.Id &&
                    x.IsPhysical
                )
                .ExecuteDeleteAsync();

            Models.MikrotikInterface storedInterface =
                new Models.MikrotikInterface()
                {
                    RemoteId = ether1.RemoteId,
                    MikrotikId = mikrotik.Id,
                    Name = "old-ether1",
                    IsPhysical = true,
                    Type = MikrotikInterfaceType.Other,
                    MacAddress = ether1.MacAddress,
                    IsDisabled = !bool.Parse(ether1.Disabled),
                    Comment = "Old comment",
                    CreatedAt = DateTime.UtcNow
                };

            context.Interfaces.Add(storedInterface);
            await context.SaveChangesAsync();

            int storedInterfaceId = storedInterface.Id;

            await syncService.SyncInterfacesAsync(mikrotik);

            context.ChangeTracker.Clear();

            Models.MikrotikInterface updatedInterface =
                await context.Interfaces
                    .SingleAsync(x => x.Id == storedInterfaceId);

            Assert.Equal("ether1", updatedInterface.Name);
            Assert.Equal(MikrotikInterfaceType.Ethernet, updatedInterface.Type);
            Assert.Equal(
                ether1.MacAddress!.ToUpperInvariant(),
                updatedInterface.MacAddress
            );
            Assert.Equal(
                bool.Parse(ether1.Disabled),
                updatedInterface.IsDisabled
            );
            Assert.Equal(ether1.Comment, updatedInterface.Comment);
            Assert.NotNull(updatedInterface.UpdatedAt);
        }
    }
}
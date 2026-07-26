using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OpenTaragui.Api.Data;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.Security;

namespace OpenTaragui.Api.Tests.Infrastructure
{
    public static class MikrotikIntegrationTestHelper
    {
        public static async Task<MikrotikDevice> CreateMikrotikAsync(
            IServiceProvider serviceProvider
        )
        {
            OpenTaraguiContext context =
                serviceProvider
                    .GetRequiredService<OpenTaraguiContext>();

            MikrotikPasswordEncryptionService encryptionService =
                serviceProvider
                    .GetRequiredService<MikrotikPasswordEncryptionService>();

            string uniqueValue =
                Guid.NewGuid().ToString("N");

            MikrotikDevice mikrotik =
                new MikrotikDevice
                {
                    Name =
                        $"Mikrotik integration test {uniqueValue}",

                    ManagementIp =
                        "192.168.0.206",

                    ApiPort =
                        8443,

                    Username =
                        "admin",

                    Password =
                        encryptionService.Encrypt(
                            "contrasena-correcta"
                        ),

                    IsActive =
                        true,

                    CreatedAt =
                        DateTime.UtcNow,

                    UpdatedAt =
                        DateTime.UtcNow
                };

            context.Mikrotiks.Add(mikrotik);
            await context.SaveChangesAsync();

            return mikrotik;
        }

        public static async Task DeleteMikrotikAsync(
            IServiceProvider serviceProvider,
            int mikrotikId
        )
        {
            OpenTaraguiContext context =
                serviceProvider
                    .GetRequiredService<OpenTaraguiContext>();

            List<MikrotikBridgePort> bridgePorts =
                await context.MikrotikBridgePorts
                    .Where(
                        x =>
                            x.Bridge.MikrotikId == mikrotikId ||
                            x.Interface.MikrotikId == mikrotikId
                    )
                    .ToListAsync();

            if (bridgePorts.Count > 0)
            {
                context.MikrotikBridgePorts.RemoveRange(
                    bridgePorts
                );
            }

            List<Api.Models.MikrotikInterface> interfaces =
                await context.Interfaces
                    .Where(
                        x => x.MikrotikId == mikrotikId
                    )
                    .ToListAsync();

            if (interfaces.Count > 0)
            {
                context.Interfaces.RemoveRange(
                    interfaces
                );
            }

            MikrotikDevice? mikrotik =
                await context.Mikrotiks
                    .FirstOrDefaultAsync(
                        x => x.Id == mikrotikId
                    );

            if (mikrotik != null)
            {
                context.Mikrotiks.Remove(mikrotik);
            }

            await context.SaveChangesAsync();
        }
    }
}
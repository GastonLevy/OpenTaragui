using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OpenTaragui.Api.Data;
using OpenTaragui.Api.DTOs.Mikrotik;
using OpenTaragui.Api.Enums;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.MikrotikInterface.Bridge;
using OpenTaragui.Api.Tests.Infrastructure;

namespace OpenTaragui.Api.Tests.Integration.MikrotikInterface.Bridge
{
    public class DeleteNonBridgeInterfaceTests
        : IClassFixture<OpenTaraguiWebApplicationFactory>
    {
        private readonly OpenTaraguiWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public DeleteNonBridgeInterfaceTests(
            OpenTaraguiWebApplicationFactory factory
        )
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task DeleteAsync_Throws_WhenInterfaceIsNotBridge()
        {
            int mikrotikId =
                await CreateMikrotikThroughApiAsync();

            int? interfaceId = null;

            try
            {
                using IServiceScope scope =
                    _factory.Services.CreateScope();

                OpenTaraguiContext context =
                    scope.ServiceProvider
                        .GetRequiredService<OpenTaraguiContext>();

                MikrotikBridgeDelete bridgeDelete =
                    scope.ServiceProvider
                        .GetRequiredService<MikrotikBridgeDelete>();

                Models.MikrotikInterface mikrotikInterface =
                    new Models.MikrotikInterface
                    {
                        RemoteId = $"*test-{Guid.NewGuid():N}",
                        MikrotikId = mikrotikId,
                        Name = $"ether-test-{Guid.NewGuid():N}",
                        IsPhysical = true,
                        Type = MikrotikInterfaceType.Ethernet,
                        MacAddress = null,
                        IsDisabled = false,
                        Comment = "Interfaz física para test",
                        CreatedAt = DateTime.UtcNow
                    };

                context.Interfaces.Add(mikrotikInterface);
                await context.SaveChangesAsync();

                interfaceId = mikrotikInterface.Id;

                InvalidOperationException exception =
                    await Assert.ThrowsAsync<InvalidOperationException>(
                        () => bridgeDelete.DeleteAsync(
                            mikrotikInterface.Id
                        )
                    );

                Assert.Contains(
                    $"La interfaz con ID {mikrotikInterface.Id} no es un bridge",
                    exception.Message
                );

                Assert.True(
                    await context.Interfaces.AnyAsync(
                        x => x.Id == mikrotikInterface.Id
                    )
                );
            }
            finally
            {
                await CleanupAsync(
                    mikrotikId,
                    interfaceId
                );
            }
        }

        private async Task<int> CreateMikrotikThroughApiAsync()
        {
            MikrotikCreateRequest request =
                new MikrotikCreateRequest
                {
                    Name =
                        $"MikroTik non-bridge delete test "
                        + Guid.NewGuid(),

                    ManagementIp = "192.168.0.206",
                    ApiPort = 8443,
                    Username = "admin",
                    Password = "contrasena-correcta",
                    IsActive = true
                };

            HttpResponseMessage response =
                await _client.PostAsJsonAsync(
                    "/api/mikrotik",
                    request
                );

            response.EnsureSuccessStatusCode();

            MikrotikCreateResponse? result =
                await response.Content
                    .ReadFromJsonAsync<MikrotikCreateResponse>();

            Assert.NotNull(result);

            return result.Id;
        }

        private async Task CleanupAsync(
            int mikrotikId,
            int? interfaceId
        )
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            OpenTaraguiContext context =
                scope.ServiceProvider
                    .GetRequiredService<OpenTaraguiContext>();

            if (interfaceId.HasValue)
            {
                Models.MikrotikInterface? mikrotikInterface =
                    await context.Interfaces.FindAsync(
                        interfaceId.Value
                    );

                if (mikrotikInterface != null)
                {
                    context.Interfaces.Remove(
                        mikrotikInterface
                    );
                }
            }

            MikrotikDevice? mikrotik =
                await context.Mikrotiks.FindAsync(
                    mikrotikId
                );

            if (mikrotik != null)
            {
                context.Mikrotiks.Remove(mikrotik);
            }

            await context.SaveChangesAsync();
        }
    }
}
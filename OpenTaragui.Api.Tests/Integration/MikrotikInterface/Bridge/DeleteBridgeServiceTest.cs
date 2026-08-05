using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OpenTaragui.Api.Data;
using OpenTaragui.Api.DTOs.Mikrotik;
using OpenTaragui.Api.DTOs.MikrotikInterface.Bridge;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.Mikro;
using OpenTaragui.Api.Services.MikrotikInterface.Bridge;
using OpenTaragui.Api.Tests.Infrastructure;

namespace OpenTaragui.Api.Tests.Integration.MikrotikInterface.Bridge
{
    public class DeleteBridgeServiceTests
        : IClassFixture<OpenTaraguiWebApplicationFactory>
    {
        private readonly OpenTaraguiWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public DeleteBridgeServiceTests(
            OpenTaraguiWebApplicationFactory factory
        )
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task DeleteAsync_DeletesBridgeFromMikrotikAndDatabase()
        {
            int mikrotikId =
                await CreateMikrotikThroughApiAsync();

            string bridgeName =
                $"bridge-delete-test-{Guid.NewGuid():N}";

            int? bridgeId = null;
            string? bridgeRemoteId = null;

            try
            {
                using IServiceScope scope =
                    _factory.Services.CreateScope();

                OpenTaraguiContext context =
                    scope.ServiceProvider
                        .GetRequiredService<OpenTaraguiContext>();

                MikrotikVirtualBridgeCreator bridgeCreator =
                    scope.ServiceProvider
                        .GetRequiredService<
                            MikrotikVirtualBridgeCreator
                        >();

                MikrotikBridgeDelete bridgeDelete =
                    scope.ServiceProvider
                        .GetRequiredService<MikrotikBridgeDelete>();

                MikrotikApiClient apiClient =
                    scope.ServiceProvider
                        .GetRequiredService<MikrotikApiClient>();

                MikrotikDevice mikrotik =
                    await context.Mikrotiks.SingleAsync(
                        x => x.Id == mikrotikId
                    );

                Models.MikrotikInterface bridge =
                    await bridgeCreator.CreateAsync(
                        mikrotikId,
                        bridgeName,
                        "Bridge creado por test de eliminación",
                        false
                    );

                bridgeId = bridge.Id;
                bridgeRemoteId = bridge.RemoteId;

                bool existsBeforeDelete =
                    await BridgeExistsRemotelyAsync(
                        apiClient,
                        mikrotik,
                        bridgeRemoteId
                    );

                Assert.True(existsBeforeDelete);

                DeleteBridgeResult result =
                    await bridgeDelete.DeleteAsync(
                        bridge.Id
                    );

                Assert.Equal(
                    BridgeDeleteStatus.Deleted,
                    result.Status
                );

                bool existsLocally =
                    await context.Interfaces.AnyAsync(
                        x => x.Id == bridge.Id
                    );

                Assert.False(existsLocally);

                bool existsRemotely =
                    await BridgeExistsRemotelyAsync(
                        apiClient,
                        mikrotik,
                        bridge.RemoteId
                    );

                Assert.False(existsRemotely);
            }
            finally
            {
                await CleanupAsync(
                    mikrotikId,
                    bridgeId,
                    bridgeRemoteId
                );
            }
        }

        private async Task<bool> BridgeExistsRemotelyAsync(
            MikrotikApiClient apiClient,
            MikrotikDevice mikrotik,
            string remoteId
        )
        {
            List<JsonElement> remoteBridges =
                await apiClient.GetAsync<List<JsonElement>>(
                    mikrotik,
                    "/rest/interface/bridge"
                );

            return remoteBridges.Any(
                bridge =>
                    bridge.TryGetProperty(
                        ".id",
                        out JsonElement idProperty
                    )
                    && string.Equals(
                        idProperty.GetString(),
                        remoteId,
                        StringComparison.OrdinalIgnoreCase
                    )
            );
        }

        private async Task<int>
            CreateMikrotikThroughApiAsync()
        {
            MikrotikCreateRequest request =
                new MikrotikCreateRequest
                {
                    Name =
                        $"MikroTik bridge delete test "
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
                    .ReadFromJsonAsync<
                        MikrotikCreateResponse
                    >();

            Assert.NotNull(result);

            return result.Id;
        }

        private async Task CleanupAsync(
            int mikrotikId,
            int? bridgeId,
            string? bridgeRemoteId
        )
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            OpenTaraguiContext context =
                scope.ServiceProvider
                    .GetRequiredService<OpenTaraguiContext>();

            MikrotikApiClient apiClient =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikApiClient>();

            MikrotikDevice? mikrotik =
                await context.Mikrotiks
                    .FirstOrDefaultAsync(
                        x => x.Id == mikrotikId
                    );

            if (
                mikrotik != null
                && !string.IsNullOrWhiteSpace(
                    bridgeRemoteId
                )
            )
            {
                bool remoteBridgeExists =
                    await BridgeExistsRemotelyAsync(
                        apiClient,
                        mikrotik,
                        bridgeRemoteId
                    );

                if (remoteBridgeExists)
                {
                    await apiClient.DeleteAsync(
                        mikrotik,
                        $"/rest/interface/bridge/"
                        + bridgeRemoteId
                    );
                }
            }

            if (bridgeId.HasValue)
            {
                List<MikrotikBridgePort> bridgePorts =
                    await context.MikrotikBridgePorts
                        .Where(
                            x => x.BridgeId
                                == bridgeId.Value
                        )
                        .ToListAsync();

                context.MikrotikBridgePorts.RemoveRange(
                    bridgePorts
                );

                Models.MikrotikInterface? bridge =
                    await context.Interfaces
                        .FirstOrDefaultAsync(
                            x => x.Id == bridgeId.Value
                        );

                if (bridge != null)
                {
                    context.Interfaces.Remove(bridge);
                }
            }

            if (mikrotik != null)
            {
                context.Mikrotiks.Remove(mikrotik);
            }

            await context.SaveChangesAsync();
        }
    }
}
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OpenTaragui.Api.Data;
using OpenTaragui.Api.DTOs.Mikrotik;
using OpenTaragui.Api.DTOs.MikrotikInterface.Bridge;
using OpenTaragui.Api.Enums;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.Mikro;
using OpenTaragui.Api.Services.MikrotikInterface.Bridge;
using OpenTaragui.Api.Tests.Infrastructure;

namespace OpenTaragui.Api.Tests.Integration.MikrotikInterface.Bridge
{
    public class DeleteBridgeWithPortServiceTests
        : IClassFixture<OpenTaraguiWebApplicationFactory>
    {
        private readonly OpenTaraguiWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public DeleteBridgeWithPortServiceTests(
            OpenTaraguiWebApplicationFactory factory
        )
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task DeleteAsync_DeletesBridgeAndPort_ButKeepsInterface()
        {
            int mikrotikId =
                await CreateMikrotikThroughApiAsync();

            int? bridgeId = null;
            int? vlanInterfaceId = null;

            string? bridgeRemoteId = null;
            string? vlanRemoteId = null;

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

                MikrotikBridgeManager bridgeManager =
                    scope.ServiceProvider
                        .GetRequiredService<MikrotikBridgeManager>();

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
                        $"bridge-delete-port-{Guid.NewGuid():N}",
                        "Bridge con puerto para test",
                        false
                    );

                bridgeId = bridge.Id;
                bridgeRemoteId = bridge.RemoteId;

                Models.MikrotikInterface vlan =
                    await CreateTemporaryVlanAsync(
                        context,
                        apiClient,
                        mikrotik
                    );

                vlanInterfaceId = vlan.Id;
                vlanRemoteId = vlan.RemoteId;

                MikrotikBridgePort bridgePort =
                    await bridgeManager.AssignPortAsync(
                        bridge.Id,
                        vlan.Id,
                        false
                    );

                DeleteBridgeResult result =
                    await bridgeDelete.DeleteAsync(
                        bridge.Id
                    );

                Assert.Equal(
                    BridgeDeleteStatus.Deleted,
                    result.Status
                );

                Assert.False(
                    await context.Interfaces.AnyAsync(
                        x => x.Id == bridge.Id
                    )
                );

                Assert.False(
                    await context.MikrotikBridgePorts.AnyAsync(
                        x => x.Id == bridgePort.Id
                    )
                );

                Assert.True(
                    await context.Interfaces.AnyAsync(
                        x => x.Id == vlan.Id
                    )
                );

                Assert.False(
                    await BridgeExistsRemotelyAsync(
                        apiClient,
                        mikrotik,
                        bridge.RemoteId
                    )
                );

                Assert.True(
                    await InterfaceExistsRemotelyAsync(
                        apiClient,
                        mikrotik,
                        vlan.RemoteId
                    )
                );
            }
            finally
            {
                await CleanupAsync(
                    mikrotikId,
                    bridgeId,
                    bridgeRemoteId,
                    vlanInterfaceId,
                    vlanRemoteId
                );
            }
        }

        private async Task<Models.MikrotikInterface>
            CreateTemporaryVlanAsync(
                OpenTaraguiContext context,
                MikrotikApiClient apiClient,
                MikrotikDevice mikrotik
            )
        {
            string name =
                $"vlan-delete-test-{Guid.NewGuid():N}";

            Dictionary<string, string> request =
                new Dictionary<string, string>
                {
                    ["name"] = name,
                    ["interface"] = "ether1",
                    ["vlan-id"] = "3999",
                    ["disabled"] = "no"
                };

            CreateBridgeResponse response =
                await apiClient.PutAsync<
                    Dictionary<string, string>,
                    CreateBridgeResponse
                >(
                    mikrotik,
                    "/rest/interface/vlan",
                    request
                );

            Models.MikrotikInterface vlan =
                new Models.MikrotikInterface
                {
                    RemoteId = response.RemoteId,
                    MikrotikId = mikrotik.Id,
                    Name = name,
                    IsPhysical = false,
                    Type = MikrotikInterfaceType.Vlan,
                    MacAddress = null,
                    IsDisabled = false,
                    Comment = "Interfaz temporal para test",
                    CreatedAt = DateTime.UtcNow
                };

            context.Interfaces.Add(vlan);
            await context.SaveChangesAsync();

            return vlan;
        }

        private async Task<bool> BridgeExistsRemotelyAsync(
            MikrotikApiClient apiClient,
            MikrotikDevice mikrotik,
            string remoteId
        )
        {
            List<JsonElement> bridges =
                await apiClient.GetAsync<List<JsonElement>>(
                    mikrotik,
                    "/rest/interface/bridge"
                );

            return bridges.Any(
                item =>
                    item.TryGetProperty(
                        ".id",
                        out JsonElement id
                    )
                    && string.Equals(
                        id.GetString(),
                        remoteId,
                        StringComparison.OrdinalIgnoreCase
                    )
            );
        }

        private async Task<bool> InterfaceExistsRemotelyAsync(
            MikrotikApiClient apiClient,
            MikrotikDevice mikrotik,
            string remoteId
        )
        {
            List<JsonElement> interfaces =
                await apiClient.GetAsync<List<JsonElement>>(
                    mikrotik,
                    "/rest/interface"
                );

            return interfaces.Any(
                item =>
                    item.TryGetProperty(
                        ".id",
                        out JsonElement id
                    )
                    && string.Equals(
                        id.GetString(),
                        remoteId,
                        StringComparison.OrdinalIgnoreCase
                    )
            );
        }

        private async Task<int> CreateMikrotikThroughApiAsync()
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
                    .ReadFromJsonAsync<MikrotikCreateResponse>();

            Assert.NotNull(result);

            return result.Id;
        }

        private async Task CleanupAsync(
            int mikrotikId,
            int? bridgeId,
            string? bridgeRemoteId,
            int? vlanInterfaceId,
            string? vlanRemoteId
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

            if (mikrotik != null)
            {
                if (
                    !string.IsNullOrWhiteSpace(
                        bridgeRemoteId
                    )
                )
                {
                    try
                    {
                        await apiClient.DeleteAsync(
                            mikrotik,
                            $"/rest/interface/bridge/"
                            + bridgeRemoteId
                        );
                    }
                    catch (HttpRequestException)
                    {
                    }
                }

                if (
                    !string.IsNullOrWhiteSpace(
                        vlanRemoteId
                    )
                )
                {
                    try
                    {
                        await apiClient.DeleteAsync(
                            mikrotik,
                            $"/rest/interface/vlan/"
                            + vlanRemoteId
                        );
                    }
                    catch (HttpRequestException)
                    {
                    }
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
                        .FindAsync(bridgeId.Value);

                if (bridge != null)
                {
                    context.Interfaces.Remove(bridge);
                }
            }

            if (vlanInterfaceId.HasValue)
            {
                Models.MikrotikInterface? vlan =
                    await context.Interfaces
                        .FindAsync(vlanInterfaceId.Value);

                if (vlan != null)
                {
                    context.Interfaces.Remove(vlan);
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
using System.Net.Http.Json;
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
    public class DeleteBridgeWithStaleLocalPortTests
        : IClassFixture<OpenTaraguiWebApplicationFactory>
    {
        private readonly OpenTaraguiWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public DeleteBridgeWithStaleLocalPortTests(
            OpenTaraguiWebApplicationFactory factory
        )
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task DeleteAsync_DeletesBridge_WhenLocalPortDoesNotExistRemotely()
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
                        $"bridge-stale-port-{Guid.NewGuid():N}",
                        "Bridge con puerto local obsoleto",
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

                MikrotikBridgePort stalePort =
                    new MikrotikBridgePort
                    {
                        RemoteId = "*stale-test",
                        BridgeId = bridge.Id,
                        InterfaceId = vlan.Id,
                        IsDisabled = false,
                        CreatedAt = DateTime.UtcNow
                    };

                context.MikrotikBridgePorts.Add(stalePort);
                await context.SaveChangesAsync();

                DeleteBridgeResult result =
                    await bridgeDelete.DeleteAsync(
                        bridge.Id
                    );

                Assert.Equal(
                    BridgeDeleteStatus.Deleted,
                    result.Status
                );

                Assert.Equal(
                    1,
                    result.RemovedStalePorts
                );

                Assert.False(
                    await context.Interfaces.AnyAsync(
                        x => x.Id == bridge.Id
                    )
                );

                Assert.False(
                    await context.MikrotikBridgePorts.AnyAsync(
                        x => x.Id == stalePort.Id
                    )
                );

                Assert.True(
                    await context.Interfaces.AnyAsync(
                        x => x.Id == vlan.Id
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
                $"vlan-stale-test-{Guid.NewGuid():N}";

            Dictionary<string, string> request =
                new Dictionary<string, string>
                {
                    ["name"] = name,
                    ["interface"] = "ether1",
                    ["vlan-id"] = "3997",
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
                    Comment = "VLAN temporal para test",
                    CreatedAt = DateTime.UtcNow
                };

            context.Interfaces.Add(vlan);
            await context.SaveChangesAsync();

            return vlan;
        }

        private async Task<int> CreateMikrotikThroughApiAsync()
        {
            MikrotikCreateRequest request =
                new MikrotikCreateRequest
                {
                    Name =
                        $"MikroTik stale bridge port test "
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
                            "/rest/interface/bridge/"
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
                            "/rest/interface/vlan/"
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
                List<MikrotikBridgePort> ports =
                    await context.MikrotikBridgePorts
                        .Where(
                            x => x.BridgeId
                                == bridgeId.Value
                        )
                        .ToListAsync();

                context.MikrotikBridgePorts.RemoveRange(
                    ports
                );

                Models.MikrotikInterface? bridge =
                    await context.Interfaces.FindAsync(
                        bridgeId.Value
                    );

                if (bridge != null)
                {
                    context.Interfaces.Remove(bridge);
                }
            }

            if (vlanInterfaceId.HasValue)
            {
                Models.MikrotikInterface? vlan =
                    await context.Interfaces.FindAsync(
                        vlanInterfaceId.Value
                    );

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
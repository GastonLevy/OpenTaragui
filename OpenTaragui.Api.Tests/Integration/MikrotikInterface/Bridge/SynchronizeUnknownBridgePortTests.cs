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
    public class SynchronizeUnknownBridgePortTests
        : IClassFixture<OpenTaraguiWebApplicationFactory>
    {
        private readonly OpenTaraguiWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public SynchronizeUnknownBridgePortTests(
            OpenTaraguiWebApplicationFactory factory
        )
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task DeleteAsync_SynchronizesRemotePort_AndDoesNotDeleteBridge()
        {
            int mikrotikId =
                await CreateMikrotikThroughApiAsync();

            int? bridgeId = null;
            int? vlanInterfaceId = null;

            string? bridgeRemoteId = null;
            string? vlanRemoteId = null;
            string? bridgePortRemoteId = null;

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
                        $"bridge-sync-test-{Guid.NewGuid():N}",
                        "Bridge para probar sincronización",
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

                /*
                 * Creamos la asignación directamente en MikroTik.
                 * No la registramos en la base de datos.
                 */
                CreateBridgePortResponse portResponse =
                    await apiClient.PutAsync<
                        CreateBridgePortRequest,
                        CreateBridgePortResponse
                    >(
                        mikrotik,
                        "/rest/interface/bridge/port",
                        new CreateBridgePortRequest
                        {
                            Bridge = bridge.Name,
                            Interface = vlan.Name,
                            Disabled = "no"
                        }
                    );

                bridgePortRemoteId =
                    portResponse.RemoteId;

                bool existsLocallyBeforeDelete =
                    await context.MikrotikBridgePorts
                        .AnyAsync(
                            x =>
                                x.BridgeId == bridge.Id
                                && x.InterfaceId == vlan.Id
                        );

                Assert.False(existsLocallyBeforeDelete);

                DeleteBridgeResult result =
                    await bridgeDelete.DeleteAsync(
                        bridge.Id
                    );

                Assert.Equal(
                    BridgeDeleteStatus.SynchronizationRequired,
                    result.Status
                );

                Assert.Equal(
                    1,
                    result.SynchronizedPorts
                );

                Assert.Equal(
                    0,
                    result.RemovedStalePorts
                );

                /*
                 * El bridge no debe borrarse porque se encontró
                 * una asignación remota desconocida.
                 */
                Assert.True(
                    await context.Interfaces.AnyAsync(
                        x => x.Id == bridge.Id
                    )
                );

                /*
                 * La asignación encontrada remotamente debe
                 * quedar registrada localmente.
                 */
                Assert.True(
                    await context.MikrotikBridgePorts
                        .AnyAsync(
                            x =>
                                x.BridgeId == bridge.Id
                                && x.InterfaceId == vlan.Id
                                && x.RemoteId
                                    == bridgePortRemoteId
                        )
                );

                List<BridgeGetPortResponse> remotePorts =
                    await apiClient.GetAsync<
                        List<BridgeGetPortResponse>
                    >(
                        mikrotik,
                        "/rest/interface/bridge/port"
                    );

                Assert.Contains(
                    remotePorts,
                    x =>
                        x.RemoteId == bridgePortRemoteId
                        && x.Bridge == bridge.Name
                        && x.Interface == vlan.Name
                );
            }
            finally
            {
                await CleanupAsync(
                    mikrotikId,
                    bridgeId,
                    bridgeRemoteId,
                    vlanInterfaceId,
                    vlanRemoteId,
                    bridgePortRemoteId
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
                $"vlan-sync-test-{Guid.NewGuid():N}";

            Dictionary<string, string> request =
                new Dictionary<string, string>
                {
                    ["name"] = name,
                    ["interface"] = "ether1",
                    ["vlan-id"] = "3998",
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
                        $"MikroTik bridge sync test "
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
            string? vlanRemoteId,
            string? bridgePortRemoteId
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
                        bridgePortRemoteId
                    )
                )
                {
                    try
                    {
                        await apiClient.DeleteAsync(
                            mikrotik,
                            "/rest/interface/bridge/port/"
                            + bridgePortRemoteId
                        );
                    }
                    catch (HttpRequestException)
                    {
                    }
                }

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
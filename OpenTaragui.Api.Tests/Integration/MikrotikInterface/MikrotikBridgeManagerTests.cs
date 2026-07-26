using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OpenTaragui.Api.Data;
using OpenTaragui.Api.Enums;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.Mikro;
using OpenTaragui.Api.Services.MikrotikInterface;
using OpenTaragui.Api.Tests.Infrastructure;

namespace OpenTaragui.Api.Tests.Integration.MikrotikInterface
{
    public class MikrotikBridgeManagerTests
        : IClassFixture<OpenTaraguiWebApplicationFactory>
    {
        private readonly OpenTaraguiWebApplicationFactory _factory;

        public MikrotikBridgeManagerTests(
            OpenTaraguiWebApplicationFactory factory
        )
        {
            _factory = factory;
        }

        [Fact]
        public async Task AssignPortAsync_AssignsPort_WhenDataIsValid()
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            OpenTaraguiContext context =
                scope.ServiceProvider
                    .GetRequiredService<OpenTaraguiContext>();

            MikrotikVirtualBridgeCreator bridgeCreator =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikVirtualBridgeCreator>();

            MikrotikBridgeManager bridgeManager =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikBridgeManager>();

            MikrotikApiClient mikrotikApiClient =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikApiClient>();

            MikrotikDevice mikrotik =
                await MikrotikIntegrationTestHelper
                    .CreateMikrotikAsync(
                        scope.ServiceProvider
                    );

            OpenTaragui.Api.Models.MikrotikInterface
                physicalInterface =
                    await CreatePhysicalInterfaceAsync(
                        context,
                        mikrotik.Id,
                        "ether1"
                    );

            string bridgeName =
                $"bridge-port-{Guid.NewGuid():N}"[..30];

            OpenTaragui.Api.Models.MikrotikInterface? bridge =
                null;

            MikrotikBridgePort? bridgePort =
                null;

            try
            {
                bridge =
                    await bridgeCreator.CreateAsync(
                        mikrotik.Id,
                        bridgeName,
                        null,
                        false
                    );

                bridgePort =
                    await bridgeManager.AssignPortAsync(
                        bridge.Id,
                        physicalInterface.Id,
                        false
                    );

                Assert.NotEqual(
                    0,
                    bridgePort.Id
                );

                Assert.False(
                    string.IsNullOrWhiteSpace(
                        bridgePort.RemoteId
                    )
                );

                Assert.Equal(
                    bridge.Id,
                    bridgePort.BridgeId
                );

                Assert.Equal(
                    physicalInterface.Id,
                    bridgePort.InterfaceId
                );

                Assert.False(
                    bridgePort.IsDisabled
                );

                MikrotikBridgePort? savedBridgePort =
                    await context.MikrotikBridgePorts
                        .AsNoTracking()
                        .FirstOrDefaultAsync(
                            x => x.Id == bridgePort.Id
                        );

                Assert.NotNull(
                    savedBridgePort
                );

                Assert.Equal(
                    bridgePort.RemoteId,
                    savedBridgePort.RemoteId
                );

                Assert.Equal(
                    bridge.Id,
                    savedBridgePort.BridgeId
                );

                Assert.Equal(
                    physicalInterface.Id,
                    savedBridgePort.InterfaceId
                );
            }
            finally
            {
                if (bridgePort != null)
                {
                    try
                    {
                        await bridgeManager.UnassignPortAsync(
                            bridgePort.Id
                        );
                    }
                    catch (HttpRequestException)
                    {
                    }
                    catch (InvalidOperationException)
                    {
                    }
                }

                if (bridge != null)
                {
                    await DeleteBridgeFromMikrotikAsync(
                        mikrotikApiClient,
                        mikrotik,
                        bridge.RemoteId
                    );
                }

                await MikrotikIntegrationTestHelper
                    .DeleteMikrotikAsync(
                        scope.ServiceProvider,
                        mikrotik.Id
                    );
            }
        }

        [Fact]
        public async Task AssignPortAsync_ThrowsInvalidOperationException_WhenBridgeDoesNotExist()
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            OpenTaraguiContext context =
                scope.ServiceProvider
                    .GetRequiredService<OpenTaraguiContext>();

            MikrotikBridgeManager service =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikBridgeManager>();

            MikrotikDevice mikrotik =
                await MikrotikIntegrationTestHelper
                    .CreateMikrotikAsync(
                        scope.ServiceProvider
                    );

            OpenTaragui.Api.Models.MikrotikInterface
                interfaceEntity =
                    await CreatePhysicalInterfaceAsync(
                        context,
                        mikrotik.Id,
                        "ether1"
                    );

            try
            {
                InvalidOperationException exception =
                    await Assert.ThrowsAsync<InvalidOperationException>(
                        () => service.AssignPortAsync(
                            int.MaxValue,
                            interfaceEntity.Id,
                            false
                        )
                    );

                Assert.Contains(
                    "bridge",
                    exception.Message,
                    StringComparison.OrdinalIgnoreCase
                );
            }
            finally
            {
                await MikrotikIntegrationTestHelper
                    .DeleteMikrotikAsync(
                        scope.ServiceProvider,
                        mikrotik.Id
                    );
            }
        }

        [Fact]
        public async Task AssignPortAsync_ThrowsInvalidOperationException_WhenInterfaceDoesNotExist()
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            OpenTaraguiContext context =
                scope.ServiceProvider
                    .GetRequiredService<OpenTaraguiContext>();

            MikrotikBridgeManager service =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikBridgeManager>();

            MikrotikDevice mikrotik =
                await MikrotikIntegrationTestHelper
                    .CreateMikrotikAsync(
                        scope.ServiceProvider
                    );

            OpenTaragui.Api.Models.MikrotikInterface bridge =
                await CreateDatabaseBridgeAsync(
                    context,
                    mikrotik.Id
                );

            try
            {
                InvalidOperationException exception =
                    await Assert.ThrowsAsync<InvalidOperationException>(
                        () => service.AssignPortAsync(
                            bridge.Id,
                            int.MaxValue,
                            false
                        )
                    );

                Assert.Contains(
                    "interfaz",
                    exception.Message,
                    StringComparison.OrdinalIgnoreCase
                );
            }
            finally
            {
                await MikrotikIntegrationTestHelper
                    .DeleteMikrotikAsync(
                        scope.ServiceProvider,
                        mikrotik.Id
                    );
            }
        }

        [Fact]
        public async Task AssignPortAsync_ThrowsInvalidOperationException_WhenDestinationIsNotBridge()
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            OpenTaraguiContext context =
                scope.ServiceProvider
                    .GetRequiredService<OpenTaraguiContext>();

            MikrotikBridgeManager service =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikBridgeManager>();

            MikrotikDevice mikrotik =
                await MikrotikIntegrationTestHelper
                    .CreateMikrotikAsync(
                        scope.ServiceProvider
                    );

            OpenTaragui.Api.Models.MikrotikInterface
                destinationInterface =
                    await CreatePhysicalInterfaceAsync(
                        context,
                        mikrotik.Id,
                        "ether1"
                    );

            OpenTaragui.Api.Models.MikrotikInterface
                sourceInterface =
                    await CreatePhysicalInterfaceAsync(
                        context,
                        mikrotik.Id,
                        "ether2"
                    );

            try
            {
                InvalidOperationException exception =
                    await Assert.ThrowsAsync<InvalidOperationException>(
                        () => service.AssignPortAsync(
                            destinationInterface.Id,
                            sourceInterface.Id,
                            false
                        )
                    );

                Assert.Contains(
                    "bridge",
                    exception.Message,
                    StringComparison.OrdinalIgnoreCase
                );
            }
            finally
            {
                await MikrotikIntegrationTestHelper
                    .DeleteMikrotikAsync(
                        scope.ServiceProvider,
                        mikrotik.Id
                    );
            }
        }

        [Fact]
        public async Task AssignPortAsync_ThrowsInvalidOperationException_WhenInterfaceAlreadyBelongsToBridge()
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            OpenTaraguiContext context =
                scope.ServiceProvider
                    .GetRequiredService<OpenTaraguiContext>();

            MikrotikBridgeManager service =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikBridgeManager>();

            MikrotikDevice mikrotik =
                await MikrotikIntegrationTestHelper
                    .CreateMikrotikAsync(
                        scope.ServiceProvider
                    );

            OpenTaragui.Api.Models.MikrotikInterface
                interfaceEntity =
                    await CreatePhysicalInterfaceAsync(
                        context,
                        mikrotik.Id,
                        "ether1"
                    );

            OpenTaragui.Api.Models.MikrotikInterface
                firstBridge =
                    await CreateDatabaseBridgeAsync(
                        context,
                        mikrotik.Id
                    );

            OpenTaragui.Api.Models.MikrotikInterface
                secondBridge =
                    await CreateDatabaseBridgeAsync(
                        context,
                        mikrotik.Id
                    );

            MikrotikBridgePort existingBridgePort =
                new MikrotikBridgePort
                {
                    RemoteId =
                        $"test-{Guid.NewGuid():N}",

                    BridgeId =
                        firstBridge.Id,

                    InterfaceId =
                        interfaceEntity.Id,

                    IsDisabled =
                        false,

                    CreatedAt =
                        DateTime.UtcNow
                };

            context.MikrotikBridgePorts.Add(
                existingBridgePort
            );

            await context.SaveChangesAsync();

            try
            {
                InvalidOperationException exception =
                    await Assert.ThrowsAsync<InvalidOperationException>(
                        () => service.AssignPortAsync(
                            secondBridge.Id,
                            interfaceEntity.Id,
                            false
                        )
                    );

                Assert.Contains(
                    "pertenece",
                    exception.Message,
                    StringComparison.OrdinalIgnoreCase
                );
            }
            finally
            {
                await MikrotikIntegrationTestHelper
                    .DeleteMikrotikAsync(
                        scope.ServiceProvider,
                        mikrotik.Id
                    );
            }
        }

        [Fact]
        public async Task UnassignPortAsync_ThrowsInvalidOperationException_WhenBridgePortDoesNotExist()
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            MikrotikBridgeManager service =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikBridgeManager>();

            InvalidOperationException exception =
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => service.UnassignPortAsync(
                        int.MaxValue
                    )
                );

            Assert.Contains(
                "bridge",
                exception.Message,
                StringComparison.OrdinalIgnoreCase
            );
        }

        private static async Task<
            OpenTaragui.Api.Models.MikrotikInterface
        > CreatePhysicalInterfaceAsync(
            OpenTaraguiContext context,
            int mikrotikId,
            string name
        )
        {
            OpenTaragui.Api.Models.MikrotikInterface
                physicalInterface =
                    new OpenTaragui.Api.Models.MikrotikInterface
                    {
                        RemoteId =
                            $"test-{Guid.NewGuid():N}",

                        MikrotikId =
                            mikrotikId,

                        Name =
                            name,

                        IsPhysical =
                            true,

                        Type =
                            MikrotikInterfaceType.Ethernet,

                        MacAddress =
                            null,

                        IsDisabled =
                            false,

                        Comment =
                            "Interfaz creada por test",

                        CreatedAt =
                            DateTime.UtcNow
                    };

            context.Interfaces.Add(
                physicalInterface
            );

            await context.SaveChangesAsync();

            return physicalInterface;
        }

        private static async Task<
            OpenTaragui.Api.Models.MikrotikInterface
        > CreateDatabaseBridgeAsync(
            OpenTaraguiContext context,
            int mikrotikId
        )
        {
            OpenTaragui.Api.Models.MikrotikInterface bridge =
                new OpenTaragui.Api.Models.MikrotikInterface
                {
                    RemoteId =
                        $"test-{Guid.NewGuid():N}",

                    MikrotikId =
                        mikrotikId,

                    Name =
                        $"bridge-db-{Guid.NewGuid():N}"[..30],

                    IsPhysical =
                        false,

                    Type =
                        MikrotikInterfaceType.Bridge,

                    MacAddress =
                        null,

                    IsDisabled =
                        false,

                    Comment =
                        "Bridge local creado por test",

                    CreatedAt =
                        DateTime.UtcNow
                };

            context.Interfaces.Add(
                bridge
            );

            await context.SaveChangesAsync();

            return bridge;
        }

        private static async Task DeleteBridgeFromMikrotikAsync(
            MikrotikApiClient mikrotikApiClient,
            MikrotikDevice mikrotik,
            string remoteId
        )
        {
            try
            {
                await mikrotikApiClient.DeleteAsync(
                    mikrotik,
                    $"/rest/interface/bridge/{remoteId}"
                );
            }
            catch (HttpRequestException)
            {
                // La limpieza local continúa mediante el helper.
            }
        }
    }
}
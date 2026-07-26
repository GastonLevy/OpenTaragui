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
    public class MikrotikVirtualBridgeCreatorTests
        : IClassFixture<OpenTaraguiWebApplicationFactory>
    {
        private readonly OpenTaraguiWebApplicationFactory _factory;

        public MikrotikVirtualBridgeCreatorTests(
            OpenTaraguiWebApplicationFactory factory
        )
        {
            _factory = factory;
        }

        [Fact]
        public async Task CreateAsync_CreatesBridge_WhenDataIsValid()
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            OpenTaraguiContext context =
                scope.ServiceProvider
                    .GetRequiredService<OpenTaraguiContext>();

            MikrotikVirtualBridgeCreator service =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikVirtualBridgeCreator>();

            MikrotikApiClient mikrotikApiClient =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikApiClient>();

            MikrotikDevice mikrotik =
                await MikrotikIntegrationTestHelper
                    .CreateMikrotikAsync(
                        scope.ServiceProvider
                    );

            string bridgeName =
                $"bridge-test-{Guid.NewGuid():N}"[..30];

            OpenTaragui.Api.Models.MikrotikInterface?
                createdBridge = null;

            try
            {
                createdBridge =
                    await service.CreateAsync(
                        mikrotik.Id,
                        bridgeName,
                        "Bridge creado desde test",
                        false
                    );

                Assert.NotEqual(
                    0,
                    createdBridge.Id
                );

                Assert.False(
                    string.IsNullOrWhiteSpace(
                        createdBridge.RemoteId
                    )
                );

                Assert.Equal(
                    mikrotik.Id,
                    createdBridge.MikrotikId
                );

                Assert.Equal(
                    bridgeName,
                    createdBridge.Name
                );

                Assert.False(
                    createdBridge.IsPhysical
                );

                Assert.Equal(
                    MikrotikInterfaceType.Bridge,
                    createdBridge.Type
                );

                Assert.False(
                    createdBridge.IsDisabled
                );

                Assert.Equal(
                    "Bridge creado desde test",
                    createdBridge.Comment
                );

                OpenTaragui.Api.Models.MikrotikInterface?
                    savedBridge =
                        await context.Interfaces
                            .AsNoTracking()
                            .FirstOrDefaultAsync(
                                x => x.Id == createdBridge.Id
                            );

                Assert.NotNull(
                    savedBridge
                );

                Assert.Equal(
                    createdBridge.RemoteId,
                    savedBridge.RemoteId
                );

                Assert.Equal(
                    MikrotikInterfaceType.Bridge,
                    savedBridge.Type
                );
            }
            finally
            {
                if (createdBridge != null)
                {
                    await DeleteBridgeFromMikrotikAsync(
                        mikrotikApiClient,
                        mikrotik,
                        createdBridge.RemoteId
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
        public async Task CreateAsync_ThrowsInvalidOperationException_WhenMikrotikDoesNotExist()
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            MikrotikVirtualBridgeCreator service =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikVirtualBridgeCreator>();

            int nonexistentMikrotikId =
                int.MaxValue;

            InvalidOperationException exception =
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => service.CreateAsync(
                        nonexistentMikrotikId,
                        "bridge-test",
                        null,
                        false
                    )
                );

            Assert.Equal(
                $"No existe un MikroTik con ID " +
                $"{nonexistentMikrotikId}.",
                exception.Message
            );
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData("   ")]
        public async Task CreateAsync_ThrowsArgumentException_WhenNameIsEmpty(
            string name
        )
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            MikrotikVirtualBridgeCreator service =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikVirtualBridgeCreator>();

            MikrotikDevice mikrotik =
                await MikrotikIntegrationTestHelper
                    .CreateMikrotikAsync(
                        scope.ServiceProvider
                    );

            try
            {
                ArgumentException exception =
                    await Assert.ThrowsAsync<ArgumentException>(
                        () => service.CreateAsync(
                            mikrotik.Id,
                            name,
                            null,
                            false
                        )
                    );

                Assert.Contains(
                    "El nombre del bridge es obligatorio.",
                    exception.Message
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
        public async Task CreateAsync_ThrowsInvalidOperationException_WhenInterfaceNameAlreadyExists()
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            OpenTaraguiContext context =
                scope.ServiceProvider
                    .GetRequiredService<OpenTaraguiContext>();

            MikrotikVirtualBridgeCreator service =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikVirtualBridgeCreator>();

            MikrotikDevice mikrotik =
                await MikrotikIntegrationTestHelper
                    .CreateMikrotikAsync(
                        scope.ServiceProvider
                    );

            string interfaceName =
                $"existing-interface-{Guid.NewGuid():N}"[..30];

            OpenTaragui.Api.Models.MikrotikInterface
                existingInterface =
                    new OpenTaragui.Api.Models.MikrotikInterface
                    {
                        RemoteId =
                            $"test-{Guid.NewGuid():N}",

                        MikrotikId =
                            mikrotik.Id,

                        Name =
                            interfaceName,

                        IsPhysical =
                            true,

                        Type =
                            MikrotikInterfaceType.Ethernet,

                        MacAddress =
                            null,

                        IsDisabled =
                            false,

                        Comment =
                            null,

                        CreatedAt =
                            DateTime.UtcNow
                    };

            context.Interfaces.Add(
                existingInterface
            );

            await context.SaveChangesAsync();

            try
            {
                InvalidOperationException exception =
                    await Assert.ThrowsAsync<InvalidOperationException>(
                        () => service.CreateAsync(
                            mikrotik.Id,
                            interfaceName,
                            null,
                            false
                        )
                    );

                Assert.Contains(
                    $"Ya existe una interfaz llamada " +
                    $"'{interfaceName}'",
                    exception.Message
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
        public async Task CreateAsync_CreatesDisabledBridge_WhenIsDisabledIsTrue()
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            OpenTaraguiContext context =
                scope.ServiceProvider
                    .GetRequiredService<OpenTaraguiContext>();

            MikrotikVirtualBridgeCreator service =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikVirtualBridgeCreator>();

            MikrotikApiClient mikrotikApiClient =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikApiClient>();

            MikrotikDevice mikrotik =
                await MikrotikIntegrationTestHelper
                    .CreateMikrotikAsync(
                        scope.ServiceProvider
                    );

            string bridgeName =
                $"bridge-disabled-{Guid.NewGuid():N}"[..30];

            OpenTaragui.Api.Models.MikrotikInterface?
                createdBridge = null;

            try
            {
                createdBridge =
                    await service.CreateAsync(
                        mikrotik.Id,
                        bridgeName,
                        null,
                        true
                    );

                Assert.True(
                    createdBridge.IsDisabled
                );

                OpenTaragui.Api.Models.MikrotikInterface?
                    savedBridge =
                        await context.Interfaces
                            .AsNoTracking()
                            .FirstOrDefaultAsync(
                                x => x.Id == createdBridge.Id
                            );

                Assert.NotNull(
                    savedBridge
                );

                Assert.True(
                    savedBridge.IsDisabled
                );
            }
            finally
            {
                if (createdBridge != null)
                {
                    await DeleteBridgeFromMikrotikAsync(
                        mikrotikApiClient,
                        mikrotik,
                        createdBridge.RemoteId
                    );
                }

                await MikrotikIntegrationTestHelper
                    .DeleteMikrotikAsync(
                        scope.ServiceProvider,
                        mikrotik.Id
                    );
            }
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
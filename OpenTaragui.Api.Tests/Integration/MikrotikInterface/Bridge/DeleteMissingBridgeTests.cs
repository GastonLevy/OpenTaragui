using Microsoft.Extensions.DependencyInjection;
using OpenTaragui.Api.Services.MikrotikInterface.Bridge;
using OpenTaragui.Api.Tests.Infrastructure;

namespace OpenTaragui.Api.Tests.Integration.MikrotikInterface.Bridge
{
    public class DeleteMissingBridgeTests
        : IClassFixture<OpenTaraguiWebApplicationFactory>
    {
        private readonly OpenTaraguiWebApplicationFactory _factory;

        public DeleteMissingBridgeTests(
            OpenTaraguiWebApplicationFactory factory
        )
        {
            _factory = factory;
        }

        [Fact]
        public async Task DeleteAsync_Throws_WhenBridgeDoesNotExist()
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            MikrotikBridgeDelete bridgeDelete =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikBridgeDelete>();

            int nonexistentBridgeId = int.MaxValue;

            InvalidOperationException exception =
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => bridgeDelete.DeleteAsync(
                        nonexistentBridgeId
                    )
                );

            Assert.Contains(
                $"No existe una interfaz con ID {nonexistentBridgeId}",
                exception.Message
            );
        }
    }
}
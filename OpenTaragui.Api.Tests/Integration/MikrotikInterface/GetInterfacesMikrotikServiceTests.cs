using Microsoft.Extensions.DependencyInjection;
using OpenTaragui.Api.DTOs.MikrotikInterface;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.Mikro;
using OpenTaragui.Api.Services.Security;
using OpenTaragui.Api.Tests.Infrastructure;

namespace OpenTaragui.Api.Tests.Integration.Mikrotik
{
    public class GetInterfacesMikrotikServiceTests
        : IClassFixture<OpenTaraguiWebApplicationFactory>
    {
        private readonly OpenTaraguiWebApplicationFactory _factory;

        public GetInterfacesMikrotikServiceTests(
            OpenTaraguiWebApplicationFactory factory
        )
        {
            _factory = factory;
        }

        [Fact]
        public async Task GetInterfacesAsync_ReturnsInterfaces_WhenConnectionIsValid()
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            MikrotikApiClient mikrotikApiClient =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikApiClient>();

            MikrotikPasswordEncryptionService encryptionService =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikPasswordEncryptionService>();

            MikrotikDevice mikrotik = new MikrotikDevice()
            {
                ManagementIp = "192.168.0.206",
                ApiPort = 8443,
                Username = "admin",
                Password = encryptionService.Encrypt("contrasena-correcta")
            };

            List<MikrotikInterfaceApiResponse> interfaces =
                await mikrotikApiClient.GetInterfacesAsync(mikrotik);

            Assert.NotNull(interfaces);
            Assert.NotEmpty(interfaces);

            Assert.Contains(
                interfaces,
                mikrotikInterface =>
                    mikrotikInterface.Name == "ether1"
            );
        }
    }
}
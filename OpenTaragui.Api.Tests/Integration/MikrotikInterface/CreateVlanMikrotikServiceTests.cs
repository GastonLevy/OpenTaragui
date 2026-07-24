using Microsoft.Extensions.DependencyInjection;
using OpenTaragui.Api.DTOs.MikrotikInterface;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.Mikro;
using OpenTaragui.Api.Services.MikrotikInterface;
using OpenTaragui.Api.Services.Security;
using OpenTaragui.Api.Tests.Infrastructure;

namespace OpenTaragui.Api.Tests.Integration.MikrotikInterface
{
    public class CreateVlanMikrotikServiceTests
        : IClassFixture<OpenTaraguiWebApplicationFactory>
    {
        private readonly OpenTaraguiWebApplicationFactory _factory;

        public CreateVlanMikrotikServiceTests(
            OpenTaraguiWebApplicationFactory factory
        )
        {
            _factory = factory;
        }

        [Fact]
        public async Task CreateVlanAsync_CreatesVlanInMikrotik()
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            MikrotikInterfaceService interfaceService =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikInterfaceService>();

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
                Password = encryptionService.Encrypt(
                    "contrasena-correcta"
                )
            };

            string vlanName =
                $"vlan-test-{Guid.NewGuid():N}";

            int vlanId =
                Random.Shared.Next(2000, 4000);

            MikrotikCreateVlanRequest request =
                new MikrotikCreateVlanRequest()
                {
                    Name = vlanName,
                    VlanId = vlanId,
                    ParentInterfaceName = "ether1",
                    Comment = "VLAN creada por test de integración"
                };

            MikrotikInterfaceApiResponse createdInterface =
                await interfaceService.CreateVlanAsync(
                    mikrotik,
                    request
                );

            Assert.Equal(vlanName, createdInterface.Name);

            List<MikrotikInterfaceApiResponse> interfaces =
                await mikrotikApiClient
                    .GetInterfacesAsync(mikrotik);

            Assert.Contains(
                interfaces,
                mikrotikInterface =>
                    mikrotikInterface.Name == vlanName
            );
        }
    }
}
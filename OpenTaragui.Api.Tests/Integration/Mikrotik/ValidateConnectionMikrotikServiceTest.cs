using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OpenTaragui.Api.Data;
using OpenTaragui.Api.DTOs.Mikrotik;
using OpenTaragui.Api.Services.Mikro;
using OpenTaragui.Api.Tests.Infrastructure;
using MikrotikModel = OpenTaragui.Api.Models.MikrotikDevice;

namespace OpenTaragui.Api.Tests.Integration.Mikrotik
{
    public class ValidateConnectionMikrotikServiceTests
        : IClassFixture<OpenTaraguiWebApplicationFactory>
    {
        private readonly OpenTaraguiWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public ValidateConnectionMikrotikServiceTests(
            OpenTaraguiWebApplicationFactory factory
        )
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task ValidateConnectionAsync_ReturnsTrue_WhenConnectionIsValid()
        {
            int mikrotikId = await CreateMikrotikThroughApiAsync(
                managementIp: "192.168.0.206",
                apiPort: 8443,
                username: "admin",
                password: "contrasena-correcta"
            );

            try
            {
                using IServiceScope scope = _factory.Services.CreateScope();

                OpenTaraguiContext context =
                    scope.ServiceProvider
                        .GetRequiredService<OpenTaraguiContext>();

                MikrotikApiClient service =
                    scope.ServiceProvider
                        .GetRequiredService<MikrotikApiClient>();

                MikrotikModel mikrotik =
                    await context.Mikrotiks.SingleAsync(
                        x => x.Id == mikrotikId
                    );

                bool result =
                    await service.ValidateConnectionAsync(mikrotik);

                Assert.True(result);
            }
            finally
            {
                await DeleteMikrotikAsync(mikrotikId);
            }
        }

        [Theory]
        [InlineData(
            "192.168.0.206",
            8443,
            "usuario-incorrecto",
            "contrasena-correcta"
        )]
        [InlineData(
            "192.168.0.206",
            8443,
            "admin",
            "contrasena-incorrecta"
        )]
        [InlineData(
            "192.168.0.206",
            8444,
            "admin",
            "contrasena-correcta"
        )]
        [InlineData(
            "192.168.0.250",
            8443,
            "admin",
            "contrasena-correcta"
        )]
        [InlineData(
            "192.168.0.250",
            8444,
            "usuario-incorrecto",
            "contrasena-incorrecta"
        )]
        public async Task ValidateConnectionAsync_ReturnsFalse_WhenConnectionDataIsInvalid(
            string managementIp,
            int apiPort,
            string username,
            string password
        )
        {
            int mikrotikId = await CreateMikrotikThroughApiAsync(
                managementIp,
                apiPort,
                username,
                password
            );

            try
            {
                using IServiceScope scope = _factory.Services.CreateScope();

                OpenTaraguiContext context =
                    scope.ServiceProvider
                        .GetRequiredService<OpenTaraguiContext>();

                MikrotikApiClient service =
                    scope.ServiceProvider
                        .GetRequiredService<MikrotikApiClient>();

                MikrotikModel mikrotik =
                    await context.Mikrotiks.SingleAsync(
                        x => x.Id == mikrotikId
                    );

                bool result =
                    await service.ValidateConnectionAsync(mikrotik);

                Assert.False(result);
            }
            finally
            {
                await DeleteMikrotikAsync(mikrotikId);
            }
        }

        private async Task<int> CreateMikrotikThroughApiAsync(
            string managementIp,
            int apiPort,
            string username,
            string password
        )
        {
            MikrotikCreateRequest request = new MikrotikCreateRequest
            {
                Name = $"Mikrotik connection test {Guid.NewGuid()}",
                ManagementIp = managementIp,
                Username = username,
                Password = password,
                ApiPort = apiPort,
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

        private async Task DeleteMikrotikAsync(int mikrotikId)
        {
            using IServiceScope scope = _factory.Services.CreateScope();

            OpenTaraguiContext context =
                scope.ServiceProvider
                    .GetRequiredService<OpenTaraguiContext>();

            MikrotikModel? mikrotik =
                await context.Mikrotiks.FindAsync(mikrotikId);

            if (mikrotik == null)
            {
                return;
            }

            context.Mikrotiks.Remove(mikrotik);
            await context.SaveChangesAsync();
        }
    }
}
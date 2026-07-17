using System.Net;
using System.Net.Http.Json;
using OpenTaragui.Api.DTOs.Mikrotik;
using OpenTaragui.Api.Tests.Infrastructure;

namespace OpenTaragui.Api.Tests.Integration.Mikrotik
{
    public class GetOneMikrotikTests
        : IClassFixture<OpenTaraguiWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public GetOneMikrotikTests(
            OpenTaraguiWebApplicationFactory factory
        )
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task GetOneMikrotik_ReturnsNotFound_WhenMikrotikDoesNotExist()
        {
            int nonexistentId = int.MaxValue;

            HttpResponseMessage response = await _client.GetAsync(
                $"/api/mikrotik/{nonexistentId}"
            );

            Assert.Equal(
                HttpStatusCode.NotFound,
                response.StatusCode
            );
        }

        [Fact]
        public async Task GetOneMikrotik_ReturnsOkAndMikrotik_WhenMikrotikExists()
        {
            string name = "Mikrotik GetOne Test";
            string managementIp = "192.168.88.20";
            string username = "admin";
            int apiPort = 8728;
            bool isActive = true;

            int mikrotikId =
                await MikrotikTestHelper.CreateMikrotikAsync(
                    _client,
                    name,
                    managementIp,
                    username,
                    apiPort,
                    isActive
                );

            HttpResponseMessage response = await _client.GetAsync(
                $"/api/mikrotik/{mikrotikId}"
            );

            string responseContent =
                await response.Content.ReadAsStringAsync();

            Assert.True(
                response.StatusCode == HttpStatusCode.OK,
                $"Status: {response.StatusCode}. Body: {responseContent}"
            );

            MikrotikGetOneResponse? result =
                await response.Content
                    .ReadFromJsonAsync<MikrotikGetOneResponse>();

            Assert.NotNull(result);

            Assert.Equal(mikrotikId, result.Id);
            Assert.Equal(name, result.Name);
            Assert.Equal(managementIp, result.ManagementIp);
            Assert.Equal(username, result.Username);
            Assert.Equal(apiPort, result.ApiPort);
            Assert.Equal(isActive, result.IsActive);

            Assert.Null(result.LastCheckedAt);
            Assert.False(result.IsOnline);
            Assert.NotEqual(default, result.CreatedAt);
            Assert.Null(result.UpdatedAt);
        }
    }
}
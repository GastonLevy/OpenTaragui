using System.Net;
using System.Net.Http.Json;
using OpenTaragui.Api.DTOs.Mikrotik;
using OpenTaragui.Api.Tests.Infrastructure;

namespace OpenTaragui.Api.Tests.Integration.Mikrotik
{
    public class PutMikrotikTests
        : IClassFixture<OpenTaraguiWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public PutMikrotikTests(
            OpenTaraguiWebApplicationFactory factory
        )
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task PutMikrotik_ReturnsOkAndUpdatedMikrotik_WhenRequestIsValid()
        {
            int mikrotikId =
                await MikrotikTestHelper.CreateMikrotikAsync(
                    _client,
                    "Mikrotik Before Update",
                    "192.168.210.1"
                );

            MikrotikPutRequest request = new MikrotikPutRequest()
            {
                Name = "Mikrotik After Update",
                ManagementIp = "192.168.210.2",
                Username = "updated-admin",
                Password = "updated-password",
                ApiPort = 8730,
                IsActive = false
            };

            HttpResponseMessage response = await _client.PutAsJsonAsync(
                $"/api/mikrotik/{mikrotikId}",
                request
            );

            string responseContent =
                await response.Content.ReadAsStringAsync();

            Assert.True(
                response.StatusCode == HttpStatusCode.OK,
                $"Status: {response.StatusCode}. Body: {responseContent}"
            );

            MikrotikPutResponse? result =
                await response.Content
                    .ReadFromJsonAsync<MikrotikPutResponse>();

            Assert.NotNull(result);
            Assert.Equal(mikrotikId, result.Id);
            Assert.Equal(request.Name, result.Name);
            Assert.Equal(request.ManagementIp, result.ManagementIp);
            Assert.Equal(request.Username, result.Username);
            Assert.Equal(request.ApiPort, result.ApiPort);
            Assert.Equal(request.IsActive, result.IsActive);
            Assert.NotNull(result.UpdatedAt);
        }

        [Fact]
        public async Task PutMikrotik_UpdatesStoredMikrotik_WhenRequestIsValid()
        {
            int mikrotikId =
                await MikrotikTestHelper.CreateMikrotikAsync(
                    _client,
                    "Stored Mikrotik Before Update",
                    "192.168.211.1"
                );

            MikrotikPutRequest request = new MikrotikPutRequest()
            {
                Name = "Stored Mikrotik After Update",
                ManagementIp = "192.168.211.2",
                Username = "new-user",
                Password = "new-password",
                ApiPort = 9000,
                IsActive = false
            };

            HttpResponseMessage putResponse = await _client.PutAsJsonAsync(
                $"/api/mikrotik/{mikrotikId}",
                request
            );

            Assert.Equal(
                HttpStatusCode.OK,
                putResponse.StatusCode
            );

            HttpResponseMessage getResponse = await _client.GetAsync(
                $"/api/mikrotik/{mikrotikId}"
            );

            MikrotikGetOneResponse? result =
                await getResponse.Content
                    .ReadFromJsonAsync<MikrotikGetOneResponse>();

            Assert.Equal(
                HttpStatusCode.OK,
                getResponse.StatusCode
            );

            Assert.NotNull(result);
            Assert.Equal(request.Name, result.Name);
            Assert.Equal(request.ManagementIp, result.ManagementIp);
            Assert.Equal(request.Username, result.Username);
            Assert.Equal(request.ApiPort, result.ApiPort);
            Assert.Equal(request.IsActive, result.IsActive);
            Assert.NotNull(result.UpdatedAt);
        }

        [Fact]
        public async Task PutMikrotik_ReturnsNotFound_WhenMikrotikDoesNotExist()
        {
            int nonexistentId = int.MaxValue;

            MikrotikPutRequest request = new MikrotikPutRequest()
            {
                Name = "Nonexistent Mikrotik",
                ManagementIp = "192.168.212.1",
                Username = "admin",
                Password = "password",
                ApiPort = 8729,
                IsActive = true
            };

            HttpResponseMessage response = await _client.PutAsJsonAsync(
                $"/api/mikrotik/{nonexistentId}",
                request
            );

            string responseContent =
                await response.Content.ReadAsStringAsync();

            Assert.True(
                response.StatusCode == HttpStatusCode.NotFound,
                $"Status: {response.StatusCode}. Body: {responseContent}"
            );
        }

        [Fact]
        public async Task PutMikrotik_ReturnsConflict_WhenNameAlreadyExists()
        {
            await MikrotikTestHelper.CreateMikrotikAsync(
                _client,
                "Existing Mikrotik Name",
                "192.168.213.1"
            );

            int mikrotikId =
                await MikrotikTestHelper.CreateMikrotikAsync(
                    _client,
                    "Mikrotik To Update Name",
                    "192.168.213.2"
                );

            MikrotikPutRequest request = new MikrotikPutRequest()
            {
                Name = "Existing Mikrotik Name",
                ManagementIp = "192.168.213.2",
                Username = "admin",
                Password = null,
                ApiPort = null,
                IsActive = true
            };

            HttpResponseMessage response = await _client.PutAsJsonAsync(
                $"/api/mikrotik/{mikrotikId}",
                request
            );

            Assert.Equal(
                HttpStatusCode.Conflict,
                response.StatusCode
            );
        }

        [Fact]
        public async Task PutMikrotik_ReturnsConflict_WhenManagementIpAlreadyExists()
        {
            await MikrotikTestHelper.CreateMikrotikAsync(
                _client,
                "Existing Mikrotik IP",
                "192.168.214.1"
            );

            int mikrotikId =
                await MikrotikTestHelper.CreateMikrotikAsync(
                    _client,
                    "Mikrotik To Update IP",
                    "192.168.214.2"
                );

            MikrotikPutRequest request = new MikrotikPutRequest()
            {
                Name = "Mikrotik To Update IP",
                ManagementIp = "192.168.214.1",
                Username = "admin",
                Password = null,
                ApiPort = null,
                IsActive = true
            };

            HttpResponseMessage response = await _client.PutAsJsonAsync(
                $"/api/mikrotik/{mikrotikId}",
                request
            );

            Assert.Equal(
                HttpStatusCode.Conflict,
                response.StatusCode
            );
        }
    }
}
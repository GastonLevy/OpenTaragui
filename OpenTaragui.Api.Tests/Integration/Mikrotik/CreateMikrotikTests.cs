using System.Net;
using System.Net.Http.Json;
using OpenTaragui.Api.DTOs.Mikrotik;
using OpenTaragui.Api.Tests.Infrastructure;

namespace OpenTaragui.Api.Tests.Integration.Mikrotik
{
    public class CreateMikrotikTests
        : IClassFixture<OpenTaraguiWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public CreateMikrotikTests(
            OpenTaraguiWebApplicationFactory factory
        )
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task CreateMikrotik_ReturnsOk_WhenRequestIsValid()
        {
            MikrotikCreateRequest request = new MikrotikCreateRequest()
            {
                Name = "Mikrotik Test",
                ManagementIp = "192.168.88.1",
                Username = "admin",
                Password = "test-password",
                ApiPort = null,
                IsActive = true
            };

            HttpResponseMessage response = await _client.PostAsJsonAsync(
                "/api/mikrotik",
                request
            );

            string responseContent =
                await response.Content.ReadAsStringAsync();

            Assert.True(
                response.StatusCode == HttpStatusCode.OK,
                $"Status: {response.StatusCode}. Body: {responseContent}"
            );

            MikrotikCreateResponse? responseBody =
                await response.Content
                    .ReadFromJsonAsync<MikrotikCreateResponse>();

            Assert.NotNull(responseBody);
            Assert.True(responseBody.Id > 0);
        }

        [Fact]
        public async Task CreateMikrotik_ReturnsConflict_WhenNameAndIpAlreadyExist()
        {
            string name = "Duplicated Mikrotik Test";
            string managementIp = "192.168.88.2";

            await MikrotikTestHelper.CreateMikrotikAsync(
                _client,
                name,
                managementIp
            );

            MikrotikCreateRequest duplicatedRequest =
                new MikrotikCreateRequest()
                {
                    Name = name,
                    ManagementIp = managementIp,
                    Username = "admin",
                    Password = "test-password",
                    ApiPort = null,
                    IsActive = true
                };

            HttpResponseMessage duplicatedResponse =
                await _client.PostAsJsonAsync(
                    "/api/mikrotik",
                    duplicatedRequest
                );

            string responseContent =
                await duplicatedResponse.Content.ReadAsStringAsync();

            Assert.True(
                duplicatedResponse.StatusCode == HttpStatusCode.Conflict,
                $"Status: {duplicatedResponse.StatusCode}. Body: {responseContent}"
            );

            List<string>? messages =
                await duplicatedResponse.Content
                    .ReadFromJsonAsync<List<string>>();

            Assert.NotNull(messages);
            Assert.Contains("Name already in use", messages);
            Assert.Contains("Management IP already in use", messages);
        }
    }
}
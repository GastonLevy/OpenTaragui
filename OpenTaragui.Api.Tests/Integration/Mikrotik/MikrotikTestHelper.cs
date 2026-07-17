using System.Net;
using System.Net.Http.Json;
using OpenTaragui.Api.DTOs.Mikrotik;

namespace OpenTaragui.Api.Tests.Integration.Mikrotik
{
    public static class MikrotikTestHelper
    {
        public static async Task<int> CreateMikrotikAsync(
            HttpClient client,
            string name,
            string managementIp,
            string username = "admin",
            int? apiPort = null,
            bool isActive = true
        )
        {
            MikrotikCreateRequest request = new MikrotikCreateRequest()
            {
                Name = name,
                ManagementIp = managementIp,
                Username = username,
                Password = "test-password",
                ApiPort = apiPort,
                IsActive = isActive
            };

            HttpResponseMessage response = await client.PostAsJsonAsync(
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

            return responseBody.Id;
        }

        public static async Task<List<int>> CreateMikrotiksAsync(
            HttpClient client,
            string mikrotikSufix,
            int amount = 10
        )
        {
            List<int> mikrotikIds = new List<int>();

            for (int i = 1; i <= amount; i++)
            {
                int id = await CreateMikrotikAsync(
                    client,
                    $"{mikrotikSufix}Mikrotik Test {i}",
                    $"192.168.100.{i}"
                );

                mikrotikIds.Add(id);
            }

            return mikrotikIds;
        }
    }
}
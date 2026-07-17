using System.Net;
using OpenTaragui.Api.Tests.Infrastructure;

namespace OpenTaragui.Api.Tests.Integration.Mikrotik
{
    public class DeleteMikrotikTests
        : IClassFixture<OpenTaraguiWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public DeleteMikrotikTests(
            OpenTaraguiWebApplicationFactory factory
        )
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task DeleteMikrotik_ReturnsOk_WhenMikrotikExists()
        {
            int mikrotikId =
                await MikrotikTestHelper.CreateMikrotikAsync(
                    _client,
                    "Delete Mikrotik Test",
                    "192.168.200.1"
                );

            HttpResponseMessage response = await _client.DeleteAsync(
                $"/api/mikrotik/{mikrotikId}"
            );

            string responseContent =
                await response.Content.ReadAsStringAsync();

            Assert.True(
                response.StatusCode == HttpStatusCode.OK,
                $"Status: {response.StatusCode}. Body: {responseContent}"
            );
        }

        [Fact]
        public async Task DeleteMikrotik_RemovesMikrotik_WhenMikrotikExists()
        {
            int mikrotikId =
                await MikrotikTestHelper.CreateMikrotikAsync(
                    _client,
                    "Deleted Mikrotik Test",
                    "192.168.200.2"
                );

            HttpResponseMessage deleteResponse = await _client.DeleteAsync(
                $"/api/mikrotik/{mikrotikId}"
            );

            Assert.Equal(
                HttpStatusCode.OK,
                deleteResponse.StatusCode
            );

            HttpResponseMessage getResponse = await _client.GetAsync(
                $"/api/mikrotik/{mikrotikId}"
            );

            Assert.Equal(
                HttpStatusCode.NotFound,
                getResponse.StatusCode
            );
        }

        [Fact]
        public async Task DeleteMikrotik_ReturnsNotFound_WhenMikrotikDoesNotExist()
        {
            int nonexistentId = int.MaxValue;

            HttpResponseMessage response = await _client.DeleteAsync(
                $"/api/mikrotik/{nonexistentId}"
            );

            string responseContent =
                await response.Content.ReadAsStringAsync();

            Assert.True(
                response.StatusCode == HttpStatusCode.NotFound,
                $"Status: {response.StatusCode}. Body: {responseContent}"
            );
        }
    }
}
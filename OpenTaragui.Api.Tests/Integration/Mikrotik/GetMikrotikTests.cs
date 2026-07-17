using System.Net;
using System.Net.Http.Json;
using OpenTaragui.Api.DTOs.Mikrotik;
using OpenTaragui.Api.Tests.Infrastructure;

namespace OpenTaragui.Api.Tests.Integration.Mikrotik
{
    public class GetMikrotikTests
        : IClassFixture<OpenTaraguiWebApplicationFactory>
    {
        private readonly HttpClient _client;

        private static readonly SemaphoreSlim SeedLock = new(1, 1);
        private static bool _mikrotiksCreated;

        public GetMikrotikTests(
            OpenTaraguiWebApplicationFactory factory
        )
        {
            _client = factory.CreateClient();
        }

        private async Task CreateMikrotiksOnceAsync()
        {
            if (_mikrotiksCreated)
            {
                return;
            }

            await SeedLock.WaitAsync();

            try
            {
                if (_mikrotiksCreated)
                {
                    return;
                }

                await MikrotikTestHelper.CreateMikrotiksAsync(
                    _client,
                    "pagination test"
                );

                _mikrotiksCreated = true;
            }
            finally
            {
                SeedLock.Release();
            }
        }

        [Theory]
        [InlineData(16, 10, 0)]
        [InlineData(18, 10, 0)]
        [InlineData(21, 20, 0)]
        public async Task GetMikrotiks_ReturnsOkAndEmptyList_WhenPageHasNoResults(
            int page,
            int pageSize,
            int expectedItems
        )
        {
            await CreateMikrotiksOnceAsync();

            HttpResponseMessage response = await _client.GetAsync(
                $"/api/mikrotik/{page}/{pageSize}"
            );

            List<MikrotikGetOneResponse>? responseContent =
                await response.Content
                    .ReadFromJsonAsync<List<MikrotikGetOneResponse>>();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.NotNull(responseContent);
            Assert.Equal(expectedItems, responseContent.Count);
        }

        [Theory]
        [InlineData(1, 3, 3)]
        [InlineData(2, 5, 5)]
        [InlineData(1, 10, 10)]
        public async Task GetMikrotiks_ReturnsOk_WhenPageHasResults(
            int page,
            int pageSize,
            int expectedItems
        )
        {
            await CreateMikrotiksOnceAsync();

            HttpResponseMessage response = await _client.GetAsync(
                $"/api/mikrotik/{page}/{pageSize}"
            );

            List<MikrotikGetOneResponse>? responseContent =
                await response.Content
                    .ReadFromJsonAsync<List<MikrotikGetOneResponse>>();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.NotNull(responseContent);
            Assert.Equal(expectedItems, responseContent.Count);
        }

    }
}
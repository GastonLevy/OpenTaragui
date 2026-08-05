using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OpenTaragui.Api.Data;
using OpenTaragui.Api.DTOs.MikrotikInterface.Bridge;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.Mikro;
using OpenTaragui.Api.Tests.Infrastructure;

namespace OpenTaragui.Api.Tests.Integration.MikrotikInterface.Bridge
{
    public class BridgeControllerTests
        : IClassFixture<OpenTaraguiWebApplicationFactory>
    {
        private readonly OpenTaraguiWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public BridgeControllerTests(
            OpenTaraguiWebApplicationFactory factory
        )
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task CreateBridge_ReturnsOk_WhenRequestIsValid()
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            OpenTaraguiContext context =
                scope.ServiceProvider
                    .GetRequiredService<OpenTaraguiContext>();

            MikrotikApiClient mikrotikApiClient =
                scope.ServiceProvider
                    .GetRequiredService<MikrotikApiClient>();

            MikrotikDevice mikrotik =
                await MikrotikIntegrationTestHelper
                    .CreateMikrotikAsync(
                        scope.ServiceProvider
                    );

            BridgeCreateRequest request =
                new BridgeCreateRequest
                {
                    MikrotikId = mikrotik.Id,
                    Name =
                        $"bridge-controller-{Guid.NewGuid():N}"[..30],
                    Comment = "Creado desde controller test",
                    IsDisabled = false
                };

            BridgeCreateResponse? responseBody = null;

            try
            {
                HttpResponseMessage response =
                    await _client.PostAsJsonAsync(
                        "/api/bridge",
                        request
                    );

                Assert.Equal(
                    HttpStatusCode.OK,
                    response.StatusCode
                );

                responseBody =
                    await response.Content
                        .ReadFromJsonAsync<BridgeCreateResponse>();

                Assert.NotNull(responseBody);

                Assert.NotEqual(
                    0,
                    responseBody.Id
                );

                Assert.False(
                    string.IsNullOrWhiteSpace(
                        responseBody.RemoteId
                    )
                );

                Assert.Equal(
                    request.MikrotikId,
                    responseBody.MikrotikId
                );

                Assert.Equal(
                    request.Name,
                    responseBody.Name
                );

                Models.MikrotikInterface?
                    savedBridge =
                        await context.Interfaces
                            .AsNoTracking()
                            .FirstOrDefaultAsync(
                                x => x.Id == responseBody.Id
                            );

                Assert.NotNull(savedBridge);

                Assert.Equal(
                    responseBody.RemoteId,
                    savedBridge.RemoteId
                );
            }
            finally
            {
                if (responseBody != null)
                {
                    await DeleteBridgeFromMikrotikAsync(
                        mikrotikApiClient,
                        mikrotik,
                        responseBody.RemoteId
                    );
                }

                await MikrotikIntegrationTestHelper
                    .DeleteMikrotikAsync(
                        scope.ServiceProvider,
                        mikrotik.Id
                    );
            }
        }

        [Fact]
        public async Task CreateBridge_ReturnsBadRequest_WhenNameIsEmpty()
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            MikrotikDevice mikrotik =
                await MikrotikIntegrationTestHelper
                    .CreateMikrotikAsync(
                        scope.ServiceProvider
                    );

            BridgeCreateRequest request =
                new BridgeCreateRequest
                {
                    MikrotikId = mikrotik.Id,
                    Name = "   ",
                    Comment = null,
                    IsDisabled = false
                };

            try
            {
                HttpResponseMessage response =
                    await _client.PostAsJsonAsync(
                        "/api/bridge",
                        request
                    );

                Assert.Equal(
                    HttpStatusCode.BadRequest,
                    response.StatusCode
                );
            }
            finally
            {
                await MikrotikIntegrationTestHelper
                    .DeleteMikrotikAsync(
                        scope.ServiceProvider,
                        mikrotik.Id
                    );
            }
        }

        [Fact]
        public async Task CreateBridge_ReturnsConflict_WhenMikrotikDoesNotExist()
        {
            BridgeCreateRequest request =
                new BridgeCreateRequest
                {
                    MikrotikId = int.MaxValue,
                    Name = "bridge-invalid-mikrotik",
                    Comment = null,
                    IsDisabled = false
                };

            HttpResponseMessage response =
                await _client.PostAsJsonAsync(
                    "/api/bridge",
                    request
                );

            Assert.Equal(
                HttpStatusCode.Conflict,
                response.StatusCode
            );
        }

        [Fact]
        public async Task AssignPort_ReturnsConflict_WhenBridgeDoesNotExist()
        {
            BridgePortAssignRequest request =
                new BridgePortAssignRequest
                {
                    InterfaceId = int.MaxValue,
                    IsDisabled = false
                };

            HttpResponseMessage response =
                await _client.PostAsJsonAsync(
                    $"/api/bridge/{int.MaxValue}/ports",
                    request
                );

            Assert.Equal(
                HttpStatusCode.Conflict,
                response.StatusCode
            );
        }

        [Fact]
        public async Task UnassignPort_ReturnsNotFound_WhenBridgePortDoesNotExist()
        {
            HttpResponseMessage response =
                await _client.DeleteAsync(
                    $"/api/bridge/ports/{int.MaxValue}"
                );

            Assert.Equal(
                HttpStatusCode.NotFound,
                response.StatusCode
            );
        }

        private static async Task DeleteBridgeFromMikrotikAsync(
            MikrotikApiClient mikrotikApiClient,
            MikrotikDevice mikrotik,
            string remoteId
        )
        {
            try
            {
                await mikrotikApiClient.DeleteAsync(
                    mikrotik,
                    $"/rest/interface/bridge/{remoteId}"
                );
            }
            catch (HttpRequestException)
            {
                // La limpieza local continuará mediante el helper.
            }
        }
    }
}
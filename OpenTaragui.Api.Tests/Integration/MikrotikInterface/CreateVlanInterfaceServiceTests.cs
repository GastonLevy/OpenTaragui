using OpenTaragui.Api.DTOs.MikrotikInterface;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.Mikro.Interfaces;
using OpenTaragui.Api.Services.MikrotikInterface;

namespace OpenTaragui.Api.Tests.Unit.MikrotikInterface
{
    public class CreateVlanInterfaceServiceTests
    {
        [Fact]
        public async Task CreateVlanAsync_ReturnsCreatorResponse()
        {
            MikrotikInterfaceApiResponse expectedResponse =
                new MikrotikInterfaceApiResponse();

            FakeVlanInterfaceCreator fakeCreator =
                new FakeVlanInterfaceCreator(expectedResponse);

            MikrotikInterfaceService service =
                new MikrotikInterfaceService(fakeCreator);

            MikrotikDevice mikrotik = new MikrotikDevice();

            MikrotikCreateVlanRequest request =
                new MikrotikCreateVlanRequest()
                {
                    Name = "vlan-test",
                    VlanId = 100,
                    ParentInterfaceName = "ether1",
                    Comment = "VLAN de prueba"
                };

            MikrotikInterfaceApiResponse response =
                await service.CreateVlanAsync(
                    mikrotik,
                    request
                );

            Assert.Same(expectedResponse, response);
        }

        private class FakeVlanInterfaceCreator
            : MikrotikVirtualInterfaceCreator<MikrotikCreateVlanRequest>
        {
            private readonly MikrotikInterfaceApiResponse _response;

            public FakeVlanInterfaceCreator(
                MikrotikInterfaceApiResponse response
            )
            {
                _response = response;
            }

            public override Task<MikrotikInterfaceApiResponse> CreateAsync(
                MikrotikDevice mikrotik,
                MikrotikCreateVlanRequest request
            )
            {
                return Task.FromResult(_response);
            }
        }
    }
}
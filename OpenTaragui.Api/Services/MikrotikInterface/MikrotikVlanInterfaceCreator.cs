using OpenTaragui.Api.Services.Mikro.Interfaces;
using OpenTaragui.Api.DTOs.MikrotikInterface;
using OpenTaragui.Api.Services.Mikro;
using OpenTaragui.Api.Models;

namespace OpenTaragui.Api.Services.MikrotikInterface
{
    public class MikrotikVlanInterfaceCreator
        : MikrotikVirtualInterfaceCreator<MikrotikCreateVlanRequest>
    {
        private readonly MikrotikApiClient _mikrotikApiClient;

        public MikrotikVlanInterfaceCreator(
            MikrotikApiClient mikrotikApiClient
        )
        {
            _mikrotikApiClient = mikrotikApiClient;
        }

        public override async Task<MikrotikInterfaceApiResponse> CreateAsync(
            MikrotikDevice mikrotik,
            MikrotikCreateVlanRequest request
        )
        {
            MikrotikCreateVlanRequest apiRequest = new MikrotikCreateVlanRequest()
            {
                Name = request.Name,
                VlanId = request.VlanId,
                ParentInterfaceName = request.ParentInterfaceName,
                Comment = request.Comment
            };

            return await _mikrotikApiClient.PutAsync<
                MikrotikCreateVlanRequest,
                MikrotikInterfaceApiResponse
            >(
                mikrotik,
                "/rest/interface/vlan",
                apiRequest
            );
        }
    }
}
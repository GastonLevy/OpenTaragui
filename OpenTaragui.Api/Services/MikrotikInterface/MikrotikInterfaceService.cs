using OpenTaragui.Api.DTOs.Mikrotik.Interfaces;
using OpenTaragui.Api.DTOs.MikrotikInterface;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.Mikro;
using OpenTaragui.Api.Services.Mikro.Interfaces;

namespace OpenTaragui.Api.Services.MikrotikInterface
{
    public class MikrotikInterfaceService
    {
        private readonly MikrotikApiClient _mikrotikApiClient;
        private readonly MikrotikVirtualInterfaceCreator<MikrotikCreateVlanRequest>
            _mikrotikVlanInterfaceCreator;

        public MikrotikInterfaceService(
            MikrotikVirtualInterfaceCreator<MikrotikCreateVlanRequest>
                mikrotikVlanInterfaceCreator
        )
        {
            _mikrotikVlanInterfaceCreator = mikrotikVlanInterfaceCreator;
        }

        public async Task<MikrotikInterfaceApiResponse> CreateVlanAsync(
            MikrotikDevice mikrotik,
            MikrotikCreateVlanRequest request
        )
        {
            return await _mikrotikVlanInterfaceCreator.CreateAsync(
                mikrotik,
                request
            );
        }
    }
}
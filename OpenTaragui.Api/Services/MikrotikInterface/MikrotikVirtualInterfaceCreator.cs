using OpenTaragui.Api.DTOs.MikrotikInterface;
using OpenTaragui.Api.Models;

namespace OpenTaragui.Api.Services.Mikro.Interfaces
{
    public abstract class MikrotikVirtualInterfaceCreator<TRequest>
    {
        public abstract Task<MikrotikInterfaceApiResponse> CreateAsync(
            MikrotikDevice mikrotik,
            TRequest request
        );
    }
}
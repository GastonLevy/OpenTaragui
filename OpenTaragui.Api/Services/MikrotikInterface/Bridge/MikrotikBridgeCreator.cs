using Microsoft.EntityFrameworkCore;
using OpenTaragui.Api.Data;
using OpenTaragui.Api.DTOs.MikrotikInterface.Bridge;
using OpenTaragui.Api.DTOs.MikrotikInterface;
using OpenTaragui.Api.Enums;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.Mikro;

namespace OpenTaragui.Api.Services.MikrotikInterface.Bridge
{
    public class MikrotikVirtualBridgeCreator
    {
        private readonly OpenTaraguiContext _context;
        private readonly MikrotikApiClient _mikrotikApiClient;

        public MikrotikVirtualBridgeCreator(
            OpenTaraguiContext context,
            MikrotikApiClient mikrotikApiClient
        )
        {
            _context = context;
            _mikrotikApiClient = mikrotikApiClient;
        }

        public async Task<Models.MikrotikInterface> CreateAsync(
            int mikrotikId,
            string name,
            string? comment,
            bool isDisabled
        )
        {
            MikrotikDevice? mikrotik = await _context.Mikrotiks
                .FirstOrDefaultAsync(x => x.Id == mikrotikId);

            if (mikrotik == null)
            {
                throw new InvalidOperationException(
                    $"No existe un MikroTik con ID {mikrotikId}."
                );
            }

            string normalizedName = name.Trim();

            if (string.IsNullOrWhiteSpace(normalizedName))
            {
                throw new ArgumentException(
                    "El nombre del bridge es obligatorio.",
                    nameof(name)
                );
            }

            bool interfaceAlreadyExists = await _context.Interfaces
                .AnyAsync(x =>
                    x.MikrotikId == mikrotikId &&
                    x.Name == normalizedName
                );

            if (interfaceAlreadyExists)
            {
                throw new InvalidOperationException(
                    $"Ya existe una interfaz llamada '{normalizedName}' " +
                    $"en el MikroTik con ID {mikrotikId}."
                );
            }

            string? normalizedComment = string.IsNullOrWhiteSpace(comment)
                ? null
                : comment.Trim();

            MikrotikCreateBridgeRequest apiRequest = new MikrotikCreateBridgeRequest
            {
                Name = normalizedName,
                Disabled = isDisabled ? "yes" : "no",
                Comment = normalizedComment
            };

            CreateBridgeResponse bridgeResponse =
                await _mikrotikApiClient.PutAsync<
                    MikrotikCreateBridgeRequest,
                    CreateBridgeResponse
                >(
                    mikrotik,
                    "/rest/interface/bridge",
                    apiRequest
                );

            if (string.IsNullOrWhiteSpace(bridgeResponse.RemoteId))
            {
                throw new InvalidOperationException(
                    "El MikroTik no devolvió el identificador remoto del bridge."
                );
            }

            Models.MikrotikInterface bridge =
                new Models.MikrotikInterface
                {
                    RemoteId = bridgeResponse.RemoteId,
                    MikrotikId = mikrotikId,
                    Name = normalizedName,
                    IsPhysical = false,
                    Type = MikrotikInterfaceType.Bridge,
                    MacAddress = null,
                    IsDisabled = isDisabled,
                    Comment = normalizedComment,
                    CreatedAt = DateTime.UtcNow
                };

            _context.Interfaces.Add(bridge);
            await _context.SaveChangesAsync();

            return bridge;
        }
    }
}
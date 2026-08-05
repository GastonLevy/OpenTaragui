using Microsoft.EntityFrameworkCore;
using OpenTaragui.Api.Data;
using OpenTaragui.Api.Enums;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.Mikro;
using OpenTaragui.Api.DTOs.MikrotikInterface.Bridge;

namespace OpenTaragui.Api.Services.MikrotikInterface.Bridge
{
    public class MikrotikBridgeManager
    {
        private readonly OpenTaraguiContext _context;
        private readonly MikrotikApiClient _mikrotikApiClient;

        public MikrotikBridgeManager(
            OpenTaraguiContext context,
            MikrotikApiClient mikrotikApiClient
        )
        {
            _context = context;
            _mikrotikApiClient = mikrotikApiClient;
        }

        public async Task<MikrotikBridgePort> AssignPortAsync(
            int bridgeId,
            int interfaceId,
            bool isDisabled
        )
        {
            Models.MikrotikInterface? bridge = await _context.Interfaces
                .FirstOrDefaultAsync(x => x.Id == bridgeId);

            if (bridge == null)
            {
                throw new InvalidOperationException(
                    $"No existe una interfaz bridge con ID {bridgeId}."
                );
            }

            if (bridge.Type != MikrotikInterfaceType.Bridge)
            {
                throw new InvalidOperationException(
                    $"La interfaz con ID {bridgeId} no es un bridge."
                );
            }

            Models.MikrotikInterface? mikrotikInterface =
                await _context.Interfaces
                    .FirstOrDefaultAsync(x => x.Id == interfaceId);

            if (mikrotikInterface == null)
            {
                throw new InvalidOperationException(
                    $"No existe una interfaz con ID {interfaceId}."
                );
            }

            if (bridge.Id == mikrotikInterface.Id)
            {
                throw new InvalidOperationException(
                    "Un bridge no puede agregarse a sí mismo como puerto."
                );
            }

            if (bridge.MikrotikId != mikrotikInterface.MikrotikId)
            {
                throw new InvalidOperationException(
                    "El bridge y la interfaz deben pertenecer al mismo MikroTik."
                );
            }

            bool interfaceAlreadyAssigned =
                await _context.MikrotikBridgePorts
                    .AnyAsync(x => x.InterfaceId == interfaceId);

            if (interfaceAlreadyAssigned)
            {
                throw new InvalidOperationException(
                    $"La interfaz '{mikrotikInterface.Name}' ya pertenece a un bridge."
                );
            }

            MikrotikDevice? mikrotik = await _context.Mikrotiks
                .FirstOrDefaultAsync(x => x.Id == bridge.MikrotikId);

            if (mikrotik == null)
            {
                throw new InvalidOperationException(
                    $"No existe el MikroTik con ID {bridge.MikrotikId}."
                );
            }

            CreateBridgePortRequest apiRequest =
                new CreateBridgePortRequest
                {
                    Bridge = bridge.Name,
                    Interface = mikrotikInterface.Name,
                    Disabled = isDisabled ? "yes" : "no"
                };

            CreateBridgePortResponse apiResponse =
                await _mikrotikApiClient.PutAsync<
                    CreateBridgePortRequest,
                    CreateBridgePortResponse
                >(
                    mikrotik,
                    "/rest/interface/bridge/port",
                    apiRequest
                );

            if (string.IsNullOrWhiteSpace(apiResponse.RemoteId))
            {
                throw new InvalidOperationException(
                    "El MikroTik no devolvió el identificador remoto del bridge port."
                );
            }

            MikrotikBridgePort bridgePort = new MikrotikBridgePort
            {
                RemoteId = apiResponse.RemoteId,
                BridgeId = bridge.Id,
                InterfaceId = mikrotikInterface.Id,
                IsDisabled = isDisabled,
                CreatedAt = DateTime.UtcNow
            };

            _context.MikrotikBridgePorts.Add(bridgePort);
            await _context.SaveChangesAsync();

            return bridgePort;
        }

        public async Task UnassignPortAsync(int bridgePortId)
        {
            MikrotikBridgePort? bridgePort =
                await _context.MikrotikBridgePorts
                    .Include(x => x.Bridge)
                    .FirstOrDefaultAsync(x => x.Id == bridgePortId);

            if (bridgePort == null)
            {
                throw new InvalidOperationException(
                    $"No existe un bridge port con ID {bridgePortId}."
                );
            }

            MikrotikDevice? mikrotik = await _context.Mikrotiks
                .FirstOrDefaultAsync(
                    x => x.Id == bridgePort.Bridge.MikrotikId
                );

            if (mikrotik == null)
            {
                throw new InvalidOperationException(
                    $"No existe el MikroTik con ID {bridgePort.Bridge.MikrotikId}."
                );
            }

            if (string.IsNullOrWhiteSpace(bridgePort.RemoteId))
            {
                throw new InvalidOperationException(
                    "El bridge port no tiene un identificador remoto."
                );
            }

            await _mikrotikApiClient.DeleteAsync(
                mikrotik,
                $"/rest/interface/bridge/port/{bridgePort.RemoteId}"
            );

            _context.MikrotikBridgePorts.Remove(bridgePort);
            await _context.SaveChangesAsync();
        }
    }
}
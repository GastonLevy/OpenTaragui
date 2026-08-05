using Microsoft.EntityFrameworkCore;
using OpenTaragui.Api.Data;
using OpenTaragui.Api.DTOs.MikrotikInterface.Bridge;
using OpenTaragui.Api.Enums;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.Mikro;

namespace OpenTaragui.Api.Services.MikrotikInterface.Bridge
{
    public class MikrotikBridgeComparison
    {
        private readonly OpenTaraguiContext _context;
        private readonly MikrotikApiClient _mikrotikApiClient;

        public MikrotikBridgeComparison(
            OpenTaraguiContext context,
            MikrotikApiClient mikrotikApiClient
        )
        {
            _context = context;
            _mikrotikApiClient = mikrotikApiClient;
        }

        public async Task<BridgeComparisonResult> CompareAsync(
            int bridgeId
        )
        {
            Models.MikrotikInterface bridge =
                await GetBridgeAsync(bridgeId);

            MikrotikDevice mikrotik =
                await GetMikrotikAsync(bridge.MikrotikId);

            List<BridgeGetPortResponse> remotePorts =
                await GetRemotePortsAsync(
                    mikrotik,
                    bridge.Name
                );

            List<MikrotikBridgePort> localPorts =
                await GetLocalPortsAsync(bridge.Id);

            List<BridgeGetPortResponse> missingLocally =
                GetMissingLocally(
                    remotePorts,
                    localPorts
                );

            List<MikrotikBridgePort> missingRemotely =
                GetMissingRemotely(
                    remotePorts,
                    localPorts
                );

            return new BridgeComparisonResult
            {
                Bridge = bridge,
                Mikrotik = mikrotik,
                RemotePorts = remotePorts,
                LocalPorts = localPorts,
                MissingLocally = missingLocally,
                MissingRemotely = missingRemotely
            };
        }

        private async Task<Models.MikrotikInterface> GetBridgeAsync(
            int bridgeId
        )
        {
            Models.MikrotikInterface? bridge =
                await _context.Interfaces
                    .FirstOrDefaultAsync(
                        x => x.Id == bridgeId
                    );

            if (bridge == null)
            {
                throw new InvalidOperationException(
                    $"No existe una interfaz con ID {bridgeId}."
                );
            }

            if (bridge.Type != MikrotikInterfaceType.Bridge)
            {
                throw new InvalidOperationException(
                    $"La interfaz con ID {bridgeId} no es un bridge."
                );
            }

            if (string.IsNullOrWhiteSpace(bridge.RemoteId))
            {
                throw new InvalidOperationException(
                    $"El bridge '{bridge.Name}' no tiene identificador remoto."
                );
            }

            return bridge;
        }

        private async Task<MikrotikDevice> GetMikrotikAsync(
            int mikrotikId
        )
        {
            MikrotikDevice? mikrotik =
                await _context.Mikrotiks
                    .FirstOrDefaultAsync(
                        x => x.Id == mikrotikId
                    );

            if (mikrotik == null)
            {
                throw new InvalidOperationException(
                    $"No existe el MikroTik con ID {mikrotikId}."
                );
            }

            return mikrotik;
        }

        private async Task<List<BridgeGetPortResponse>>
            GetRemotePortsAsync(
                MikrotikDevice mikrotik,
                string bridgeName
            )
        {
            List<BridgeGetPortResponse> allPorts =
                await _mikrotikApiClient.GetAsync<
                    List<BridgeGetPortResponse>
                >(
                    mikrotik,
                    "/rest/interface/bridge/port"
                );

            return allPorts
                .Where(
                    x => string.Equals(
                        x.Bridge,
                        bridgeName,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                .ToList();
        }

        private async Task<List<MikrotikBridgePort>>
            GetLocalPortsAsync(int bridgeId)
        {
            return await _context.MikrotikBridgePorts
                .Where(x => x.BridgeId == bridgeId)
                .ToListAsync();
        }

        private static List<BridgeGetPortResponse>
            GetMissingLocally(
                List<BridgeGetPortResponse> remotePorts,
                List<MikrotikBridgePort> localPorts
            )
        {
            HashSet<string> localRemoteIds =
                localPorts
                    .Where(
                        x => !string.IsNullOrWhiteSpace(
                            x.RemoteId
                        )
                    )
                    .Select(x => x.RemoteId!)
                    .ToHashSet(
                        StringComparer.OrdinalIgnoreCase
                    );

            return remotePorts
                .Where(
                    x =>
                        !string.IsNullOrWhiteSpace(x.RemoteId)
                        && !localRemoteIds.Contains(x.RemoteId)
                )
                .ToList();
        }

        private static List<MikrotikBridgePort>
            GetMissingRemotely(
                List<BridgeGetPortResponse> remotePorts,
                List<MikrotikBridgePort> localPorts
            )
        {
            HashSet<string> remoteIds =
                remotePorts
                    .Where(
                        x => !string.IsNullOrWhiteSpace(
                            x.RemoteId
                        )
                    )
                    .Select(x => x.RemoteId)
                    .ToHashSet(
                        StringComparer.OrdinalIgnoreCase
                    );

            return localPorts
                .Where(
                    x =>
                        string.IsNullOrWhiteSpace(x.RemoteId)
                        || !remoteIds.Contains(x.RemoteId)
                )
                .ToList();
        }
    }
}
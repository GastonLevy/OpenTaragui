using OpenTaragui.Api.Data;
using OpenTaragui.Api.DTOs.MikrotikInterface.Bridge;
using OpenTaragui.Api.Services.Mikro;

namespace OpenTaragui.Api.Services.MikrotikInterface.Bridge
{
    public class MikrotikBridgeRemoval
    {
        private readonly OpenTaraguiContext _context;
        private readonly MikrotikApiClient _mikrotikApiClient;

        public MikrotikBridgeRemoval(
            OpenTaraguiContext context,
            MikrotikApiClient mikrotikApiClient
        )
        {
            _context = context;
            _mikrotikApiClient = mikrotikApiClient;
        }

        public async Task DeleteAsync(
            BridgeComparisonResult comparison
        )
        {
            await DeleteRemotePortsAsync(comparison);
            await DeleteRemoteBridgeAsync(comparison);

            DeleteLocalRecords(comparison);

            await _context.SaveChangesAsync();
        }

        private async Task DeleteRemotePortsAsync(
            BridgeComparisonResult comparison
        )
        {
            foreach (
                BridgeGetPortResponse remotePort
                in comparison.RemotePorts
            )
            {
                if (
                    string.IsNullOrWhiteSpace(
                        remotePort.RemoteId
                    )
                )
                {
                    throw new InvalidOperationException(
                        $"Una asignación del bridge "
                        + $"'{comparison.Bridge.Name}' "
                        + "no tiene identificador remoto."
                    );
                }

                await _mikrotikApiClient.DeleteAsync(
                    comparison.Mikrotik,
                    $"/rest/interface/bridge/port/"
                    + remotePort.RemoteId
                );
            }
        }

        private async Task DeleteRemoteBridgeAsync(
            BridgeComparisonResult comparison
        )
        {
            await _mikrotikApiClient.DeleteAsync(
                comparison.Mikrotik,
                $"/rest/interface/bridge/"
                + comparison.Bridge.RemoteId
            );
        }

        private void DeleteLocalRecords(
            BridgeComparisonResult comparison
        )
        {
            _context.MikrotikBridgePorts.RemoveRange(
                comparison.LocalPorts
            );

            _context.Interfaces.Remove(
                comparison.Bridge
            );
        }
    }
}
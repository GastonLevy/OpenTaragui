using Microsoft.EntityFrameworkCore;
using OpenTaragui.Api.Data;
using OpenTaragui.Api.DTOs.MikrotikInterface.Bridge;
using OpenTaragui.Api.Models;

namespace OpenTaragui.Api.Services.MikrotikInterface.Bridge
{
    public class MikrotikBridgeSynchronization
    {
        private readonly OpenTaraguiContext _context;

        public MikrotikBridgeSynchronization(
            OpenTaraguiContext context
        )
        {
            _context = context;
        }

        public async Task SynchronizeAsync(
            BridgeComparisonResult comparison
        )
        {
            Dictionary<string, Models.MikrotikInterface>
                interfacesByName =
                    await GetInterfacesByNameAsync(
                        comparison.Bridge.MikrotikId
                    );

            ValidateInterfacesExist(
                comparison.MissingLocally,
                interfacesByName
            );

            _context.MikrotikBridgePorts.RemoveRange(
                comparison.MissingRemotely
            );

            foreach (
                BridgeGetPortResponse remotePort
                in comparison.MissingLocally
            )
            {
                Models.MikrotikInterface assignedInterface =
                    interfacesByName[remotePort.Interface];

                if (
                    assignedInterface.Id
                    == comparison.Bridge.Id
                )
                {
                    throw new InvalidOperationException(
                        $"El bridge '{comparison.Bridge.Name}' "
                        + "aparece asignado a sí mismo."
                    );
                }

                MikrotikBridgePort bridgePort =
                    new MikrotikBridgePort
                    {
                        RemoteId = remotePort.RemoteId,
                        BridgeId = comparison.Bridge.Id,
                        InterfaceId = assignedInterface.Id,
                        IsDisabled = ParseDisabled(
                            remotePort.Disabled
                        ),
                        CreatedAt = DateTime.UtcNow
                    };

                _context.MikrotikBridgePorts.Add(
                    bridgePort
                );
            }

            await _context.SaveChangesAsync();
        }

        private async Task<
            Dictionary<string, Models.MikrotikInterface>
        > GetInterfacesByNameAsync(int mikrotikId)
        {
            List<Models.MikrotikInterface> interfaces =
                await _context.Interfaces
                    .Where(
                        x => x.MikrotikId == mikrotikId
                    )
                    .ToListAsync();

            return interfaces.ToDictionary(
                x => x.Name,
                StringComparer.OrdinalIgnoreCase
            );
        }

        private static void ValidateInterfacesExist(
            List<BridgeGetPortResponse> remotePorts,
            Dictionary<string, Models.MikrotikInterface>
                interfacesByName
        )
        {
            List<string> missingInterfaces =
                remotePorts
                    .Where(
                        x =>
                            string.IsNullOrWhiteSpace(
                                x.Interface
                            )
                            || !interfacesByName.ContainsKey(
                                x.Interface
                            )
                    )
                    .Select(
                        x =>
                            string.IsNullOrWhiteSpace(
                                x.Interface
                            )
                                ? "(sin nombre)"
                                : x.Interface
                    )
                    .Distinct(
                        StringComparer.OrdinalIgnoreCase
                    )
                    .ToList();

            if (missingInterfaces.Count > 0)
            {
                throw new InvalidOperationException(
                    "Las siguientes interfaces no existen "
                    + "en la base de datos: "
                    + string.Join(", ", missingInterfaces)
                    + ". Sincronice primero las interfaces."
                );
            }
        }

        private static bool ParseDisabled(string? value)
        {
            return value?.Trim().ToLowerInvariant() switch
            {
                "true" => true,
                "yes" => true,
                "1" => true,
                _ => false
            };
        }
    }
}
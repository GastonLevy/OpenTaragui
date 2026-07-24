using Microsoft.EntityFrameworkCore;
using OpenTaragui.Api.Data;
using OpenTaragui.Api.DTOs.MikrotikInterface;
using OpenTaragui.Api.Enums;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.Mikro;

namespace OpenTaragui.Api.Services.MikrotikInterface
{
    public class MikrotikInterfaceSyncService
    {
        private readonly OpenTaraguiContext _context;
        private readonly MikrotikApiClient _mikrotikApiClient;

        public MikrotikInterfaceSyncService(
            OpenTaraguiContext context,
            MikrotikApiClient mikrotikApiClient
        )
        {
            _context = context;
            _mikrotikApiClient = mikrotikApiClient;
        }

        public async Task SyncInterfacesAsync(MikrotikDevice mikrotik)
        {
            List<MikrotikInterfaceApiResponse> apiInterfaces =
                await _mikrotikApiClient.GetInterfacesAsync(mikrotik);

            List<MikrotikInterfaceApiResponse> physicalInterfaces =
                apiInterfaces
                    .Where(x =>
                        x.Type.Equals("ether", StringComparison.OrdinalIgnoreCase) ||
                        x.Type.Equals("wifi", StringComparison.OrdinalIgnoreCase) ||
                        x.Type.Equals("wlan", StringComparison.OrdinalIgnoreCase)
                    )
                    .ToList();

            List<Models.MikrotikInterface> storedInterfaces =
                await _context.Interfaces
                    .Where(x =>
                        x.MikrotikId == mikrotik.Id &&
                        x.IsPhysical
                    )
                    .ToListAsync();

            foreach (MikrotikInterfaceApiResponse apiInterface in physicalInterfaces)
            {
                string normalizedMacAddress =
                    NormalizeMacAddress(apiInterface.MacAddress!);

                Models.MikrotikInterface? storedInterface =
                    storedInterfaces.FirstOrDefault(x =>
                        NormalizeMacAddress(x.MacAddress!) == normalizedMacAddress
                    );

                MikrotikInterfaceType interfaceType =
                    ParseInterfaceType(apiInterface.Type);

                bool isDisabled =
                    ParseRouterOsBoolean(apiInterface.Disabled);

                if (storedInterface == null)
                {
                    Models.MikrotikInterface newInterface =
                        new Models.MikrotikInterface()
                        {
                            MikrotikId = mikrotik.Id,
                            Name = apiInterface.Name,
                            IsPhysical = true,
                            Type = interfaceType,
                            MacAddress = normalizedMacAddress,
                            IsDisabled = isDisabled,
                            Comment = apiInterface.Comment,
                            CreatedAt = DateTime.UtcNow
                        };

                    _context.Interfaces.Add(newInterface);

                    continue;
                }

                bool hasChanges = false;

                if (storedInterface.Name != apiInterface.Name)
                {
                    storedInterface.Name = apiInterface.Name;
                    hasChanges = true;
                }

                if (storedInterface.Type != interfaceType)
                {
                    storedInterface.Type = interfaceType;
                    hasChanges = true;
                }

                if (storedInterface.MacAddress != normalizedMacAddress)
                {
                    storedInterface.MacAddress = normalizedMacAddress;
                    hasChanges = true;
                }

                if (storedInterface.IsDisabled != isDisabled)
                {
                    storedInterface.IsDisabled = isDisabled;
                    hasChanges = true;
                }

                if (storedInterface.Comment != apiInterface.Comment)
                {
                    storedInterface.Comment = apiInterface.Comment;
                    hasChanges = true;
                }

                if (hasChanges)
                {
                    storedInterface.UpdatedAt = DateTime.UtcNow;
                }
            }

            await _context.SaveChangesAsync();
        }

        public async Task<List<Models.MikrotikInterface>> SyncVirtualInterfacesAsync(MikrotikDevice mikrotik)
        {
            List<MikrotikInterfaceApiResponse> apiInterfaces =
                await _mikrotikApiClient.GetInterfacesAsync(mikrotik);

            List<MikrotikInterfaceApiResponse> virtualInterfaces =
                apiInterfaces
                    .Where(x =>
                        !x.Type.Equals(
                            "ether",
                            StringComparison.OrdinalIgnoreCase
                        ) &&
                        !x.Type.Equals(
                            "wifi",
                            StringComparison.OrdinalIgnoreCase
                        ) &&
                        !x.Type.Equals(
                            "wlan",
                            StringComparison.OrdinalIgnoreCase
                        )
                    )
                    .ToList();

            List<Models.MikrotikInterface> storedVirtualInterfaces =
                await _context.Interfaces
                    .Where(x =>
                        x.MikrotikId == mikrotik.Id &&
                        !x.IsPhysical
                    )
                    .ToListAsync();

            foreach (MikrotikInterfaceApiResponse apiInterface in virtualInterfaces)
            {
                Models.MikrotikInterface? storedInterface =
                    storedVirtualInterfaces.FirstOrDefault(x =>
                        x.RemoteId == apiInterface.RemoteId
                    );

                /*
                 * Permite enlazar registros antiguos que todavía no tienen
                 * RemoteId, usando temporalmente el nombre.
                 */
                if (storedInterface == null)
                {
                    storedInterface =
                        storedVirtualInterfaces.FirstOrDefault(x =>
                            x.RemoteId == null &&
                            x.Name == apiInterface.Name
                        );
                }

                MikrotikInterfaceType interfaceType =
                    ParseInterfaceType(apiInterface.Type);

                bool isDisabled =
                    ParseRouterOsBoolean(apiInterface.Disabled);

                if (storedInterface == null)
                {
                    Models.MikrotikInterface newInterface =
                        new Models.MikrotikInterface
                        {
                            MikrotikId = mikrotik.Id,
                            RemoteId = apiInterface.RemoteId,
                            Name = apiInterface.Name,
                            IsPhysical = false,
                            Type = interfaceType,
                            MacAddress = apiInterface.MacAddress,
                            IsDisabled = isDisabled,
                            Comment = apiInterface.Comment,
                            CreatedAt = DateTime.UtcNow
                        };

                    _context.Interfaces.Add(newInterface);

                    continue;
                }

                bool hasChanges = false;

                if (storedInterface.RemoteId != apiInterface.RemoteId)
                {
                    storedInterface.RemoteId = apiInterface.RemoteId;
                    hasChanges = true;
                }

                if (storedInterface.Name != apiInterface.Name)
                {
                    storedInterface.Name = apiInterface.Name;
                    hasChanges = true;
                }

                if (storedInterface.Type != interfaceType)
                {
                    storedInterface.Type = interfaceType;
                    hasChanges = true;
                }

                if (storedInterface.MacAddress != apiInterface.MacAddress)
                {
                    storedInterface.MacAddress = apiInterface.MacAddress;
                    hasChanges = true;
                }

                if (storedInterface.IsDisabled != isDisabled)
                {
                    storedInterface.IsDisabled = isDisabled;
                    hasChanges = true;
                }

                if (storedInterface.Comment != apiInterface.Comment)
                {
                    storedInterface.Comment = apiInterface.Comment;
                    hasChanges = true;
                }

                if (hasChanges)
                {
                    storedInterface.UpdatedAt = DateTime.UtcNow;
                }
            }

            HashSet<string> remoteIds =
                virtualInterfaces
                    .Select(x => x.RemoteId)
                    .ToHashSet();

            List<Models.MikrotikInterface> missingInterfaces =
                storedVirtualInterfaces
                    .Where(x =>
                        x.RemoteId == null ||
                        !remoteIds.Contains(x.RemoteId)
                    )
                    .ToList();

            await _context.SaveChangesAsync();

            return missingInterfaces;
        }

        private static string NormalizeMacAddress(string macAddress)
        {
            return macAddress
                .Trim()
                .Replace("-", ":")
                .ToUpperInvariant();
        }

        private static bool ParseRouterOsBoolean(string value)
        {
            return bool.TryParse(value, out bool result) && result;
        }

        private static MikrotikInterfaceType ParseInterfaceType(string type)
        {
            return type.ToLowerInvariant() switch
            {
                "ether" => MikrotikInterfaceType.Ethernet,
                "vlan" => MikrotikInterfaceType.Vlan,
                "bridge" => MikrotikInterfaceType.Bridge,
                "bonding" => MikrotikInterfaceType.Bonding,
                "wireguard" => MikrotikInterfaceType.WireGuard,
                "pppoe-out" => MikrotikInterfaceType.PppoeClient,
                "eoip" => MikrotikInterfaceType.Eoip,

                _ => MikrotikInterfaceType.Other
            };
        }
    }
}
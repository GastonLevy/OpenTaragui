using OpenTaragui.Api.Models;

namespace OpenTaragui.Api.DTOs.MikrotikInterface.Bridge
{
    public class BridgeComparisonResult
    {
        public required Models.MikrotikInterface Bridge { get; set; }

        public required MikrotikDevice Mikrotik { get; set; }

        public required List<BridgeGetPortResponse> RemotePorts { get; set; }

        public required List<MikrotikBridgePort> LocalPorts { get; set; }

        public required List<BridgeGetPortResponse> MissingLocally { get; set; }

        public required List<MikrotikBridgePort> MissingRemotely { get; set; }
    }
}
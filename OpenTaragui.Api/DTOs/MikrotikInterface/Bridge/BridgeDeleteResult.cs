namespace OpenTaragui.Api.DTOs.MikrotikInterface.Bridge
{
    public class DeleteBridgeResult
    {
        public BridgeDeleteStatus Status { get; set; }

        public int SynchronizedPorts { get; set; }

        public int RemovedStalePorts { get; set; }
    }
}
using OpenTaragui.Api.DTOs.MikrotikInterface.Bridge;

namespace OpenTaragui.Api.Services.MikrotikInterface.Bridge
{
    public class MikrotikBridgeDelete
    {
        private readonly MikrotikBridgeComparison
            _bridgeComparison;

        private readonly MikrotikBridgeSynchronization
            _bridgeSynchronization;

        private readonly MikrotikBridgeRemoval
            _bridgeRemoval;

        public MikrotikBridgeDelete(
            MikrotikBridgeComparison bridgeComparison,
            MikrotikBridgeSynchronization bridgeSynchronization,
            MikrotikBridgeRemoval bridgeRemoval
        )
        {
            _bridgeComparison = bridgeComparison;
            _bridgeSynchronization = bridgeSynchronization;
            _bridgeRemoval = bridgeRemoval;
        }

        public async Task<DeleteBridgeResult> DeleteAsync(
            int bridgeId
        )
        {
            BridgeComparisonResult comparison =
                await _bridgeComparison.CompareAsync(
                    bridgeId
                );

            if (comparison.MissingLocally.Count > 0)
            {
                await _bridgeSynchronization
                    .SynchronizeAsync(comparison);

                return new DeleteBridgeResult
                {
                    Status =
                        BridgeDeleteStatus
                            .SynchronizationRequired,

                    SynchronizedPorts =
                        comparison.MissingLocally.Count,

                    RemovedStalePorts =
                        comparison.MissingRemotely.Count
                };
            }

            await _bridgeRemoval.DeleteAsync(
                comparison
            );

            return new DeleteBridgeResult
            {
                Status = BridgeDeleteStatus.Deleted,
                SynchronizedPorts = 0,
                RemovedStalePorts =
                    comparison.MissingRemotely.Count
            };
        }
    }
}
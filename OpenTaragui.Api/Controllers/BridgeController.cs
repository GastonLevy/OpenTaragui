using Microsoft.AspNetCore.Mvc;
using OpenTaragui.Api.DTOs.MikrotikInterface.Bridge;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.MikrotikInterface.Bridge;

namespace OpenTaragui.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BridgeController : ControllerBase
    {
        private readonly MikrotikVirtualBridgeCreator
            _mikrotikVirtualBridgeCreator;

        private readonly MikrotikBridgeManager
            _mikrotikBridgeManager;

        public BridgeController(
            MikrotikVirtualBridgeCreator mikrotikVirtualBridgeCreator,
            MikrotikBridgeManager mikrotikBridgeManager
        )
        {
            _mikrotikVirtualBridgeCreator =
                mikrotikVirtualBridgeCreator;

            _mikrotikBridgeManager =
                mikrotikBridgeManager;
        }

        [HttpPost]
        public async Task<IActionResult> CreateBridge(
            [FromBody] BridgeCreateRequest request
        )
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return BadRequest(
                    "El nombre del bridge es obligatorio."
                );
            }

            try
            {
                Models.MikrotikInterface bridge =
                    await _mikrotikVirtualBridgeCreator.CreateAsync(
                        request.MikrotikId,
                        request.Name,
                        request.Comment,
                        request.IsDisabled
                    );

                BridgeCreateResponse response =
                    new BridgeCreateResponse
                    {
                        Id = bridge.Id,
                        RemoteId = bridge.RemoteId,
                        MikrotikId = bridge.MikrotikId,
                        Name = bridge.Name,
                        IsDisabled = bridge.IsDisabled,
                        Comment = bridge.Comment
                    };

                return Ok(response);
            }
            catch (ArgumentException exception)
            {
                return BadRequest(exception.Message);
            }
            catch (InvalidOperationException exception)
            {
                return Conflict(exception.Message);
            }
            catch (HttpRequestException exception)
            {
                return StatusCode(
                    StatusCodes.Status502BadGateway,
                    exception.Message
                );
            }
        }

        [HttpPost("{bridgeId:int}/ports")]
        public async Task<IActionResult> AssignPort(
            [FromRoute] int bridgeId,
            [FromBody] BridgePortAssignRequest request
        )
        {
            try
            {
                MikrotikBridgePort bridgePort =
                    await _mikrotikBridgeManager.AssignPortAsync(
                        bridgeId,
                        request.InterfaceId,
                        request.IsDisabled
                    );

                BridgePortAssignResponse response =
                    new BridgePortAssignResponse
                    {
                        Id = bridgePort.Id,
                        RemoteId = bridgePort.RemoteId,
                        BridgeId = bridgePort.BridgeId,
                        InterfaceId = bridgePort.InterfaceId,
                        IsDisabled = bridgePort.IsDisabled
                    };

                return Ok(response);
            }
            catch (InvalidOperationException exception)
            {
                return Conflict(exception.Message);
            }
            catch (HttpRequestException exception)
            {
                return StatusCode(
                    StatusCodes.Status502BadGateway,
                    exception.Message
                );
            }
        }

        [HttpDelete("ports/{bridgePortId:int}")]
        public async Task<IActionResult> UnassignPort(
            [FromRoute] int bridgePortId
        )
        {
            try
            {
                await _mikrotikBridgeManager.UnassignPortAsync(
                    bridgePortId
                );

                return NoContent();
            }
            catch (InvalidOperationException exception)
            {
                return NotFound(exception.Message);
            }
            catch (HttpRequestException exception)
            {
                return StatusCode(
                    StatusCodes.Status502BadGateway,
                    exception.Message
                );
            }
        }
    }
}
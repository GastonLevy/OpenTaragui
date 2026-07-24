using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OpenTaragui.Api.Data;
using OpenTaragui.Api.DTOs.MikrotikInterface;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.MikrotikInterface;

namespace OpenTaragui.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class InterfaceController : ControllerBase
    {
        private readonly OpenTaraguiContext _context;
        private readonly MikrotikInterfaceService _mikrotikInterfaceService;

        public InterfaceController(
            OpenTaraguiContext context,
            MikrotikInterfaceService mikrotikInterfaceService
        )
        {
            _context = context;
            _mikrotikInterfaceService = mikrotikInterfaceService;
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetOneInterface(
            [FromRoute] int id
        )
        {
            MikrotikInterface? mikrotikInterface =
                await _context.Interfaces
                    .FirstOrDefaultAsync(x => x.Id == id);

            if (mikrotikInterface == null)
            {
                return NotFound();
            }

            InterfaceGetOneResponse response =
                new InterfaceGetOneResponse()
                {
                    Id = mikrotikInterface.Id,
                    MikrotikId = mikrotikInterface.MikrotikId,
                    Name = mikrotikInterface.Name,
                    IsPhysical = mikrotikInterface.IsPhysical,
                    Type = mikrotikInterface.Type,
                    MacAddress = mikrotikInterface.MacAddress,
                    IsDisabled = mikrotikInterface.IsDisabled,
                    Comment = mikrotikInterface.Comment,
                    CreatedAt = mikrotikInterface.CreatedAt,
                    UpdatedAt = mikrotikInterface.UpdatedAt
                };

            return Ok(response);
        }

        [HttpGet("mikrotik/{id}")]
        public async Task<IActionResult> GetAllInterfaceByMikrotik(
            [FromRoute] int id
        )
        {
            bool mikrotikExists =
                await _context.Mikrotiks
                    .AnyAsync(x => x.Id == id);

            if (!mikrotikExists)
            {
                return NotFound();
            }

            List<InterfaceGetOneResponse> mikrotikInterfaces =
                await _context.Interfaces
                    .Where(x => x.MikrotikId == id)
                    .Select(x => new InterfaceGetOneResponse
                    {
                        Id = x.Id,
                        MikrotikId = x.MikrotikId,
                        Name = x.Name,
                        IsPhysical = x.IsPhysical,
                        Type = x.Type,
                        MacAddress = x.MacAddress,
                        IsDisabled = x.IsDisabled,
                        Comment = x.Comment,
                        CreatedAt = x.CreatedAt,
                        UpdatedAt = x.UpdatedAt
                    })
                    .ToListAsync();

            return Ok(mikrotikInterfaces);
        }

        [HttpPost]
        public async Task<IActionResult> CreateInterface(
            [FromBody] InterfaceGetOneRequest request
        )
        {
            MikrotikDevice? mikrotik =
                await _context.Mikrotiks
                    .FirstOrDefaultAsync(
                        x => x.Id == request.MikrotikId
                    );

            if (mikrotik == null)
            {
                return NotFound();
            }

            MikrotikInterface newMikrotikInterface =
                new MikrotikInterface()
                {
                    MikrotikId = request.MikrotikId,
                    Mikrotik = mikrotik,
                    Name = request.Name,
                    IsPhysical = false,
                    Type = request.Type,
                    MacAddress = request.MacAddress,
                    IsDisabled = request.IsDisabled,
                    Comment = request.Comment,
                    CreatedAt = DateTime.UtcNow
                };

            try
            {
                await _context.Interfaces
                    .AddAsync(newMikrotikInterface);

                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError
                );
            }

            return Ok(newMikrotikInterface.Id);
        }

        [HttpPost("mikrotik/{mikrotikId}/vlan")]
        public async Task<IActionResult> CreateVlan(
            [FromRoute] int mikrotikId,
            [FromBody] MikrotikCreateVlanRequest request
        )
        {
            MikrotikDevice? mikrotik =
                await _context.Mikrotiks
                    .FirstOrDefaultAsync(
                        x => x.Id == mikrotikId
                    );

            if (mikrotik == null)
            {
                return NotFound();
            }

            MikrotikInterfaceApiResponse response =
                await _mikrotikInterfaceService.CreateVlanAsync(
                    mikrotik,
                    request
                );

            return Ok(response);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateInterface(
            [FromRoute] int id,
            [FromBody] InterfaceGetOneRequest request
        )
        {
            MikrotikInterface? mikrotikInterface =
                await _context.Interfaces
                    .FirstOrDefaultAsync(x => x.Id == id);

            if (mikrotikInterface == null)
            {
                return NotFound();
            }

            bool mikrotikExists =
                await _context.Mikrotiks
                    .AnyAsync(
                        x => x.Id == request.MikrotikId
                    );

            if (!mikrotikExists)
            {
                return NotFound();
            }

            mikrotikInterface.MikrotikId =
                request.MikrotikId;

            mikrotikInterface.Name =
                request.Name;

            mikrotikInterface.Type =
                request.Type;

            mikrotikInterface.MacAddress =
                request.MacAddress;

            mikrotikInterface.IsDisabled =
                request.IsDisabled;

            mikrotikInterface.Comment =
                request.Comment;

            mikrotikInterface.UpdatedAt =
                DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError
                );
            }

            return Ok();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteInterface(
            [FromRoute] int id
        )
        {
            MikrotikInterface? mikrotikInterface =
                await _context.Interfaces
                    .FirstOrDefaultAsync(x => x.Id == id);

            if (mikrotikInterface == null)
            {
                return NotFound();
            }

            if (mikrotikInterface.IsPhysical)
            {
                return BadRequest();
            }

            _context.Interfaces.Remove(mikrotikInterface);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError
                );
            }

            return Ok();
        }
    }
}
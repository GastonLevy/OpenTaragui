using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OpenTaragui.Api.Data;
using OpenTaragui.Api.DTOs.Mikrotik;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.Mikro;
using OpenTaragui.Api.Services.Security;

namespace OpenTaragui.Api.Controllers
{
    [Route("api/[Controller]")]
    [ApiController]
    public class MikrotikController : ControllerBase
    {
        private readonly OpenTaraguiContext _context;
        private readonly MikrotikValidationService _mikrotikValidation;
        private readonly MikrotikPasswordEncryptionService _mikrotikPasswordEncryption;

        public MikrotikController(OpenTaraguiContext context,
                                  MikrotikValidationService mikrotikValidation,
                                  MikrotikPasswordEncryptionService mikrotikPasswordEncryption)
        {
            _context = context;
            _mikrotikValidation = mikrotikValidation;
            _mikrotikPasswordEncryption = mikrotikPasswordEncryption;
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetOneMikrotik([FromRoute] int id)
        {
            MikrotikDevice? mikrotik = await _context.Mikrotiks.FirstOrDefaultAsync(x => x.Id == id);

            if (mikrotik == null)
            {
                return NotFound();
            }

            MikrotikGetOneResponse response = new MikrotikGetOneResponse()
            {
                Id = mikrotik.Id,
                Name = mikrotik.Name,
                ManagementIp = mikrotik.ManagementIp,
                Username = mikrotik.Username,
                ApiPort = mikrotik.ApiPort,
                IsActive = mikrotik.IsActive,
                LastCheckedAt = mikrotik.LastCheckedAt,
                IsOnline = mikrotik.isOnline,
                CreatedAt = mikrotik.CreatedAt,
                UpdatedAt = mikrotik.UpdatedAt
            };

            return Ok(response);
        }

        [HttpGet("{page}/{pageSize}")]
        public async Task<IActionResult> GetMikrotiks([FromRoute] int page, [FromRoute] int pageSize)
        {
            if (page <= 0 || pageSize <= 0)
            {
                return BadRequest(new
                {
                    message = "Page and Items must be bigger than 0"
                });
            }

            List<MikrotikGetOneResponse> mikrotiks = await _context.Mikrotiks
                .OrderBy(x => x.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new MikrotikGetOneResponse
                {
                    Id = x.Id,
                    Name = x.Name,
                    ManagementIp = x.ManagementIp,
                    Username = x.Username,
                    ApiPort = x.ApiPort,
                    IsActive = x.IsActive,
                    LastCheckedAt = x.LastCheckedAt,
                    IsOnline = x.isOnline,
                    CreatedAt = x.CreatedAt,
                    UpdatedAt = x.UpdatedAt
                })
                .ToListAsync();

            return Ok(mikrotiks);
        }

        [HttpPost()]
        public async Task<IActionResult> CreateMikrotik([FromBody] MikrotikCreateRequest request)
        {
            bool conflict = false;

            bool isNameAvailable = await _mikrotikValidation.IsNameAvailable(request.Name);
            bool isManagementIpAvailable = await _mikrotikValidation.IsManagementIpAvailable(request.ManagementIp);

            List<string> message = new List<String>();

            if (!isNameAvailable)
            {
                conflict = true;
                message.Add("Name already in use");
            }
            if (!isManagementIpAvailable)
            {
                conflict = true;
                message.Add("Management IP already in use");
            }

            if (conflict)
            {
                return Conflict(message);
            }

            string encryptedPassword = _mikrotikPasswordEncryption.Encrypt(request.Password);

            MikrotikDevice mikrotik = new MikrotikDevice()
            {
                Name = request.Name,
                ManagementIp = request.ManagementIp,
                Username = request.Username,
                Password = encryptedPassword,
                ApiPort = request.ApiPort,
                IsActive = request.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            await _context.Mikrotiks.AddAsync(mikrotik);
            await _context.SaveChangesAsync();

            return Ok(new MikrotikCreateResponse()
            {
                Id = mikrotik.Id
            });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteMikrotik([FromRoute] int id)
        {
            MikrotikDevice? mikrotik = await _context.Mikrotiks.FirstOrDefaultAsync(x => x.Id == id);

            if (mikrotik == null)
            {
                return NotFound();
            }

            _context.Mikrotiks.Remove(mikrotik);
            await _context.SaveChangesAsync();

            return Ok();
        }


        [HttpPut("{id}")]
        public async Task<IActionResult> PutMikrotik([FromRoute] int id, [FromBody] MikrotikPutRequest request)
        {
            MikrotikDevice? mikrotik = await _context.Mikrotiks.FirstOrDefaultAsync(x => x.Id == id);

            if (mikrotik == null)
            {
                return NotFound();
            }

            bool nameExists = await _context.Mikrotiks
                .AnyAsync(x => x.Name == request.Name && x.Id != id);

            bool managementIpExists = await _context.Mikrotiks
                .AnyAsync(x =>
                    x.ManagementIp == request.ManagementIp &&
                    x.Id != id
                );

            List<string> messages = new List<string>();

            if (nameExists)
            {
                messages.Add("Name already in use");
            }

            if (managementIpExists)
            {
                messages.Add("Management IP already in use");
            }

            if (messages.Count > 0)
            {
                return Conflict(messages);
            }

            mikrotik.Name = request.Name;
            mikrotik.ManagementIp = request.ManagementIp;
            mikrotik.Username = request.Username;
            if (request.Password != null)
            {
                string encryptedPassword = _mikrotikPasswordEncryption.Encrypt(request.Password);
                mikrotik.Password = encryptedPassword;
            }
            if (request.ApiPort != null)
            {
                mikrotik.ApiPort = request.ApiPort;
            }
            mikrotik.IsActive = request.IsActive;
            mikrotik.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            MikrotikPutResponse response = new MikrotikPutResponse()
            {
                Id = mikrotik.Id,
                Name = mikrotik.Name,
                ManagementIp = mikrotik.ManagementIp,
                Username = mikrotik.Username,
                ApiPort = mikrotik.ApiPort,
                IsActive = mikrotik.IsActive,
                LastCheckedAt = mikrotik.LastCheckedAt,
                IsOnline = mikrotik.isOnline,
                CreatedAt = mikrotik.CreatedAt,
                UpdatedAt = mikrotik.UpdatedAt
            };

            return Ok(response);
        }
    }
}

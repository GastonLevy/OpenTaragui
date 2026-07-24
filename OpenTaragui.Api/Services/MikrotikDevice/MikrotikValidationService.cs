using Microsoft.EntityFrameworkCore;
using OpenTaragui.Api.Data;
using OpenTaragui.Api.Models;

namespace OpenTaragui.Api.Services.Mikro
{
    public class MikrotikValidationService
    {
        private readonly OpenTaraguiContext _context;

        public MikrotikValidationService(OpenTaraguiContext context)
        {
            _context = context;
        }

        public async Task<bool> IsNameAvailable(string name)
        {
            MikrotikDevice? mikrotik = await _context.Mikrotiks.FirstOrDefaultAsync(x => x.Name == name);

            if (mikrotik == null)
            {
                return true;
            }
            return false;
        }

        public async Task<bool> IsManagementIpAvailable(string managementIp)
        {
            MikrotikDevice? mikrotik = await _context.Mikrotiks.FirstOrDefaultAsync(x => x.ManagementIp == managementIp);

            if (mikrotik == null)
            {
                return true;
            }
            return false;
        }
    }
}

using Microsoft.AspNetCore.DataProtection;

namespace OpenTaragui.Api.Services.Security
{
    public class MikrotikPasswordEncryptionService
    {
        private readonly IDataProtector _protector;

        public MikrotikPasswordEncryptionService(
            IDataProtectionProvider dataProtectionProvider
        )
        {
            _protector = dataProtectionProvider.CreateProtector(
                "OpenTaragui.Mikrotik.Passwords.v1"
            );
        }

        public string Encrypt(string value)
        {
            return _protector.Protect(value);
        }

        public string Decrypt(string encryptedValue)
        {
            return _protector.Unprotect(encryptedValue);
        }
    }
}
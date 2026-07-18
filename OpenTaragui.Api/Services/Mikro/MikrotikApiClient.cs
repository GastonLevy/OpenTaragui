using System.Net.Http.Headers;
using System.Text;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.Security;

namespace OpenTaragui.Api.Services.Mikro
{
    public class MikrotikApiClient
    {
        private readonly HttpClient _client;
        private readonly MikrotikPasswordEncryptionService
            _mikrotikPasswordEncryption;

        public MikrotikApiClient(
            HttpClient client,
            MikrotikPasswordEncryptionService mikrotikPasswordEncryption
        )
        {
            _client = client;
            _mikrotikPasswordEncryption = mikrotikPasswordEncryption;
        }

        public async Task<bool> ValidateConnectionAsync(Mikrotik mikrotik)
        {
            try
            {
                using HttpRequestMessage request =
                    new HttpRequestMessage(
                        HttpMethod.Get,
                        $"https://{mikrotik.ManagementIp}:{mikrotik.ApiPort}/rest/system/resource"
                    );

                string decryptedPassword =
                    _mikrotikPasswordEncryption.Decrypt(
                        mikrotik.Password
                    );

                string credentials =
                    $"{mikrotik.Username}:{decryptedPassword}";

                string encodedCredentials =
                    Convert.ToBase64String(
                        Encoding.UTF8.GetBytes(credentials)
                    );

                request.Headers.Authorization =
                    new AuthenticationHeaderValue(
                        "Basic",
                        encodedCredentials
                    );

                using HttpResponseMessage response =
                    await _client.SendAsync(request);

                return response.IsSuccessStatusCode;
            }
            catch (HttpRequestException)
            {
                return false;
            }
            catch (TaskCanceledException)
            {
                return false;
            }
        }
    }
}
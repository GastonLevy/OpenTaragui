using OpenTaragui.Api.DTOs.MikrotikInterface;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.Security;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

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

        public async Task<bool> ValidateConnectionAsync(
            MikrotikDevice mikrotik
        )
        {
            try
            {
                using HttpRequestMessage request =
                    CreateHttpRequest(
                        mikrotik,
                        HttpMethod.Get,
                        "/rest/system/resource"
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

        public async Task<TResponse> GetAsync<TResponse>(
            MikrotikDevice mikrotik,
            string endpoint
        )
        {
            using HttpRequestMessage request =
                CreateHttpRequest(
                    mikrotik,
                    HttpMethod.Get,
                    endpoint
                );

            using HttpResponseMessage response =
                await _client.SendAsync(request);

            response.EnsureSuccessStatusCode();

            TResponse? result =
                await response.Content.ReadFromJsonAsync<TResponse>();

            if (result == null)
            {
                throw new InvalidOperationException(
                    "El MikroTik devolvió una respuesta vacía."
                );
            }

            return result;
        }

        public async Task<TResponse> PostAsync<TRequest, TResponse>(
            MikrotikDevice mikrotik,
            string endpoint,
            TRequest request
        )
        {
            using HttpRequestMessage httpRequest =
                CreateHttpRequest(
                    mikrotik,
                    HttpMethod.Post,
                    endpoint
                );

            string json =
                JsonSerializer.Serialize(request);

            httpRequest.Content = new StringContent(
                json,
                Encoding.UTF8,
                "application/json"
            );

            using HttpResponseMessage response =
                await _client.SendAsync(httpRequest);

            return await ReadResponseAsync<TResponse>(response);
        }

        public async Task<TResponse> PutAsync<TRequest, TResponse>(
            MikrotikDevice mikrotik,
            string endpoint,
            TRequest request
        )
        {
            using HttpRequestMessage httpRequest =
                CreateHttpRequest(
                    mikrotik,
                    HttpMethod.Put,
                    endpoint
                );

            string json =
                JsonSerializer.Serialize(request);

            httpRequest.Content = new StringContent(
                json,
                Encoding.UTF8,
                "application/json"
            );

            using HttpResponseMessage response =
                await _client.SendAsync(httpRequest);

            return await ReadResponseAsync<TResponse>(response);
        }

        public async Task DeleteAsync(
            MikrotikDevice mikrotik,
            string endpoint
        )
        {
            using HttpRequestMessage request =
                CreateHttpRequest(
                    mikrotik,
                    HttpMethod.Delete,
                    endpoint
                );

            using HttpResponseMessage response =
                await _client.SendAsync(request);

            string content =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"MikroTik returned status " +
                    $"{(int)response.StatusCode}: {content}"
                );
            }
        }

        public async Task<List<MikrotikInterfaceApiResponse>>
            GetInterfacesAsync(
                MikrotikDevice mikrotik
            )
        {
            using HttpRequestMessage request =
                CreateHttpRequest(
                    mikrotik,
                    HttpMethod.Get,
                    "/rest/interface"
                );

            using HttpResponseMessage response =
                await _client.SendAsync(request);

            string content =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"MikroTik returned status " +
                    $"{(int)response.StatusCode}: {content}"
                );
            }

            List<MikrotikInterfaceApiResponse>? interfaces =
                JsonSerializer.Deserialize<
                    List<MikrotikInterfaceApiResponse>
                >(content);

            return interfaces
                ?? new List<MikrotikInterfaceApiResponse>();
        }

        private HttpRequestMessage CreateHttpRequest(
            MikrotikDevice mikrotik,
            HttpMethod method,
            string endpoint
        )
        {
            HttpRequestMessage request =
                new HttpRequestMessage(
                    method,
                    $"https://{mikrotik.ManagementIp}:" +
                    $"{mikrotik.ApiPort}{endpoint}"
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

            return request;
        }

        private static async Task<TResponse>
            ReadResponseAsync<TResponse>(
                HttpResponseMessage response
            )
        {
            string content =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"MikroTik returned status " +
                    $"{(int)response.StatusCode}: {content}"
                );
            }

            TResponse? result =
                JsonSerializer.Deserialize<TResponse>(content);

            if (result == null)
            {
                throw new InvalidOperationException(
                    "MikroTik returned an empty response."
                );
            }

            return result;
        }
    }
}
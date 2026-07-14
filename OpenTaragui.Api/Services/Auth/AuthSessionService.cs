using OpenTaragui.Api.Data;
using OpenTaragui.Api.Models;

namespace OpenTaragui.Api.Services.Auth
{
    public class AuthSessionService
    {
        private readonly OpenTaraguiContext _context;
        private readonly TokenService _tokenService;
        private readonly CookieService _cookieService;

        public AuthSessionService(OpenTaraguiContext context,
                                  TokenService tokenService,
                                  CookieService cookieService)
        {
            _context = context;
            _tokenService = tokenService;
            _cookieService = cookieService;
        }

        public async Task CreateSessionAsync(User user, HttpResponse response)
        {
            DateTime accessTokenExpiresAt = DateTime.UtcNow.AddMinutes(15);
            DateTime refreshTokenExpiresAt = DateTime.UtcNow.AddDays(7);

            string accessToken = _tokenService.GenerateToken(user, accessTokenExpiresAt);
            string refreshToken = _tokenService.GenerateRefreshToken();

            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiresAt = refreshTokenExpiresAt;

            await _context.SaveChangesAsync();

            _cookieService.AccessTokenCookie(accessToken, accessTokenExpiresAt, response);
            _cookieService.RefreshTokenCookie(refreshToken, refreshTokenExpiresAt, response);
        }
    }
}

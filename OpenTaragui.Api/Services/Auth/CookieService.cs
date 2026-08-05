namespace OpenTaragui.Api.Services.Auth
{
    public class CookieService
    {
        public void AccessTokenCookie(
            string accessToken,
            DateTime accessTokenExpiresAt,
            HttpResponse response
        )
        {
            response.Cookies.Append(
                "access_token",
                accessToken,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict,
                    Expires = accessTokenExpiresAt,
                    Path = "/"
                }
            );
        }

        public void RefreshTokenCookie(
            string refreshToken,
            DateTime refreshTokenExpiresAt,
            HttpResponse response
        )
        {
            response.Cookies.Append(
                "refresh_token",
                refreshToken,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict,
                    Expires = refreshTokenExpiresAt,
                    Path = "/api/auth"
                }
            );
        }

        public void DeleteAuthCookies(HttpResponse response)
        {
            response.Cookies.Delete(
                "access_token",
                new CookieOptions
                {
                    Secure = true,
                    SameSite = SameSiteMode.Strict,
                    Path = "/"
                }
            );

            response.Cookies.Delete(
                "refresh_token",
                new CookieOptions
                {
                    Secure = true,
                    SameSite = SameSiteMode.Strict,
                    Path = "/api/auth"
                }
            );
        }
    }
}
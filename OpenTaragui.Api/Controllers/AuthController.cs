using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OpenTaragui.Api.Data;
using OpenTaragui.Api.DTOs.Auth;
using OpenTaragui.Api.Models;
using OpenTaragui.Api.Services.Auth;

namespace OpenTaragui.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly OpenTaraguiContext _context;
        private readonly AuthSessionService _authSession;
        private readonly CookieService _cookieService;

        public AuthController(OpenTaraguiContext context,
                              AuthSessionService authSession,
                              CookieService cookieService)
        {
            _context = context;
            _authSession = authSession;
            _cookieService = cookieService;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(x => x.Name == request.Name);

            if (user == null) 
            {
                return Unauthorized();
            }

            PasswordHasher<User> passwordHasher = new PasswordHasher<User>();
            var result = passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.Password
                );

            if (result == PasswordVerificationResult.Failed)
            {
                return Unauthorized();
            }

            await _authSession.CreateSessionAsync(user, Response);

            return Ok(new
            {
                message = "Logged in successfully"
            });
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            if (request.Password != request.PasswordConfirmation)
            {
                return BadRequest(new
                {
                    message = "Password do not match"
                });
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(x => x.Name == request.Name);

            if (user != null)
            {
                return Conflict(new
                {
                    message = "User already exists"
                });
            }

            User newUser = new User();
            newUser.Name = request.Name;

            PasswordHasher<User> passwordHasher = new PasswordHasher<User>();
            newUser.PasswordHash = passwordHasher.HashPassword(
                    newUser,
                    request.Password
                );

            await _context.Users.AddAsync(newUser);
            await _context.SaveChangesAsync();

            return StatusCode(201, new
            {
                message = "User created successfully"
            });
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> RefreshToken()
        {
            string? refreshToken = Request.Cookies["refresh_token"];

            if (refreshToken == null)
            {
                return Unauthorized( new
                {
                    message = "Session expired or invalid"
                });
            }

            User? user = await _context.Users.FirstOrDefaultAsync(x => x.RefreshToken == refreshToken);

            if (user == null || user.RefreshTokenExpiresAt < DateTime.UtcNow)
            {
                return Unauthorized();
            }

            await _authSession.CreateSessionAsync(user, Response);
            return Ok();

        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            string? refreshToken = Request.Cookies["refresh_token"];

            if (refreshToken != null)
            {
                User? user = await _context.Users
                    .FirstOrDefaultAsync(x => x.RefreshToken == refreshToken);

                if (user != null)
                {
                    user.RefreshToken = null;
                    user.RefreshTokenExpiresAt = null;

                    await _context.SaveChangesAsync();
                }
            }

            _cookieService.DeleteAuthCookies(Response);

            return Ok(new
            {
                message = "Logged out successfully"
            });
        }
    }
}

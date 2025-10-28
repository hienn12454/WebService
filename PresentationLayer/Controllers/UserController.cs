using System.Security.Claims;
using BusinessLayer.Services;
using DataAccessLayer.Enum;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;

namespace PresentationLayer.Controllers
{
    [ApiController]
    [Route("auth")]
    public class UserController : ControllerBase
    {
        private readonly IUserService _users;

        public UserController(IUserService users) => _users = users;

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest dto)
        {
            var res = await _users.RegisterAsync(dto.Username, dto.Email, dto.Password, dto.Role);
            if (!res.Success) return BadRequest(new { res.Error });
            return Ok(res);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest dto)
        {
            var res = await _users.LoginAsync(dto.EmailOrUsername, dto.Password);
            if (!res.Success) return Unauthorized(new { res.Error });

            // tạo cookie auth tại Presentation
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, res.UserId!.Value.ToString()),
                new Claim(ClaimTypes.Name, res.Username!),
                new Claim(ClaimTypes.Email, res.Email!),
                new Claim(ClaimTypes.Role, res.Role!)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var props = new AuthenticationProperties
            {
                IsPersistent = dto.RememberMe,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(dto.RememberMe ? 48 : 8),
                AllowRefresh = true
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, props);

            // tùy chọn: session
            HttpContext.Session.SetInt32("UserId", res.UserId!.Value);
            HttpContext.Session.SetString("Username", res.Username!);

            return Ok(res);
        }

        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            return NoContent();
        }

        [Authorize]
        [HttpGet("me")]
        public IActionResult Me()
        {
            var u = User;
            return Ok(new
            {
                userId = u.FindFirstValue(ClaimTypes.NameIdentifier),
                username = u.Identity?.Name,
                email = u.FindFirstValue(ClaimTypes.Email),
                role = u.FindFirstValue(ClaimTypes.Role)
            });
        }
    }

    public class RegisterRequest
    {
        public string Username { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string Password { get; set; } = null!;
        public UserRole Role { get; set; } = UserRole.User;
    }

    public class LoginRequest
    {
        public string EmailOrUsername { get; set; } = null!;
        public string Password { get; set; } = null!;
        public bool RememberMe { get; set; } = false;
    }
}

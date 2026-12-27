using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace AddSolBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly SymmetricSecurityKey _signingKey;

        public AuthController(IConfiguration config, SymmetricSecurityKey signingKey)
        {
            _config = config;
            _signingKey = signingKey;
        }

        // POST: api/auth/login
        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginModel login)
        {
            var validUser = Matches(login.Username, _config["AdminUser:Username"]);
            var validPassword = Matches(login.Password, _config["AdminUser:Password"]);
            if (!validUser || !validPassword)
                return Unauthorized(new { message = "Invalid username or password" });

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: new[] { new Claim(ClaimTypes.Name, login.Username!), new Claim(ClaimTypes.Role, "Admin") },
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256));

            return Ok(new { token = new JwtSecurityTokenHandler().WriteToken(token), message = "Login successful" });
        }

        // Hash first so the comparison takes the same time whatever the input is.
        private static bool Matches(string? supplied, string? expected) =>
            !string.IsNullOrEmpty(expected) &&
            CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(supplied ?? "")),
                SHA256.HashData(Encoding.UTF8.GetBytes(expected)));
    }

    public class LoginModel
    {
        public string? Username { get; set; }
        public string? Password { get; set; }
    }
}

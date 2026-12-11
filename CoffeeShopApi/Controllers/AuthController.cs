using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CoffeeShopApi.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace CoffeeShopApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly SymmetricSecurityKey _key;

        public AuthController(IConfiguration config, SymmetricSecurityKey key)
        {
            _config = config;
            _key = key;
        }

        [HttpPost("login")]
        public IActionResult Login(LoginDto login)
        {
            var username = _config["Admin:Username"];
            var password = _config["Admin:Password"];

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password)
                || !Same(login.Username, username) || !Same(login.Password, password))
                return Unauthorized(new { Message = "Неправильний логін або пароль." });

            var token = new JwtSecurityToken(
                issuer: "CoffeeShopApi",
                audience: "CoffeeShopApi",
                claims: new[] { new Claim(ClaimTypes.Name, username), new Claim(ClaimTypes.Role, "Admin") },
                expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: new SigningCredentials(_key, SecurityAlgorithms.HmacSha256));

            return Ok(new { Token = new JwtSecurityTokenHandler().WriteToken(token) });
        }

        private static bool Same(string a, string b) =>
            CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(a)),
                SHA256.HashData(Encoding.UTF8.GetBytes(b)));
    }
}

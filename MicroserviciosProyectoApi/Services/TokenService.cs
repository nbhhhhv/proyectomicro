using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Proyecto.Models;

namespace Proyecto.Services;

public class TokenService
{
    private readonly IConfiguration _cfg;
    private readonly JsonWebTokenHandler _handler = new();

    public TokenService(IConfiguration cfg) => _cfg = cfg;

    public static TokenValidationParameters BuildParameters(IConfiguration cfg) => new()
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = cfg["JwtSettings:Issuer"],
        ValidAudience = cfg["JwtSettings:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(cfg["JwtSettings:SecretKey"]!)),
        ClockSkew = TimeSpan.Zero
    };

    public string CreateAccessToken(User user) =>
        Create(user, isAccess: true, TimeSpan.FromMinutes(double.Parse(_cfg["JwtSettings:AccessTokenDuration"] ?? "60", System.Globalization.CultureInfo.InvariantCulture)));

    public string CreateRefreshToken(User user) =>
        Create(user, isAccess: false, TimeSpan.FromMinutes(double.Parse(_cfg["JwtSettings:RefreshTokenDuration"] ?? "1440", System.Globalization.CultureInfo.InvariantCulture)));

    private string Create(User user, bool isAccess, TimeSpan lifetime)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            // El rol viaja como "True"/"False" (así lo espera la política AdminOnly).
            new(ClaimTypes.Role, user.IsAdmin.ToString()),
            new("is_access", isAccess.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.Add(lifetime),
            Issuer = _cfg["JwtSettings:Issuer"],
            Audience = _cfg["JwtSettings:Audience"],
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_cfg["JwtSettings:SecretKey"]!)),
                SecurityAlgorithms.HmacSha256)
        };

        return _handler.CreateToken(descriptor);
    }

    /// <summary>Valida firma/expiración de un refresh token y devuelve el id de usuario.</summary>
    public async Task<int?> ValidateRefreshTokenAsync(string token)
    {
        var result = await _handler.ValidateTokenAsync(token, BuildParameters(_cfg));
        if (!result.IsValid) return null;

        if (result.ClaimsIdentity.FindFirst("is_access")?.Value != "False") return null;

        var idClaim = result.ClaimsIdentity.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(idClaim, out var id) ? id : null;
    }

    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
}

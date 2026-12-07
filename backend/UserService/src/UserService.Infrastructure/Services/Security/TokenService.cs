using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using UserService.Application.Abstractions;
using UserService.Domain.Entities;

namespace UserService.Infrastructure.Services.Security;

public class TokenService(IConfiguration configuration) : ITokenService
{
    private readonly IConfiguration _configuration = configuration;

    /// <summary>
    /// Generates a signed JWT token containing user identity claims, with built-in exception safeguards for missing configuration keys.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when JWT configuration keys are missing or unconfigured.</exception>
    public string GenerateJwtToken(User user)
    {
        var secretKey = _configuration["JwtSettings:Key"]
            ?? throw new InvalidOperationException("JWT Secret Key is not configured in application settings.");

        var issuer = _configuration["JwtSettings:Issuer"]
            ?? throw new InvalidOperationException("JWT Issuer is not configured in application settings.");

        var audience = _configuration["JwtSettings:Audience"]
            ?? throw new InvalidOperationException("JWT Audience is not configured in application settings.");

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new Claim(ClaimTypes.Role, user.Role ?? "User"),
            new Claim(ClaimTypes.Name, user.UserName),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var keyBytes = Encoding.UTF8.GetBytes(secretKey);

        // HS256 requires a key of at least 256 bits.
        if (keyBytes.Length < 32)
        {
            throw new InvalidOperationException(
                "JWT Secret Key must contain at least 32 bytes for HS256.");
        }

        var key = new SymmetricSecurityKey(keyBytes);

        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(60),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>
    /// Cryptographically secure random refresh token (64 bytes → base64).
    /// </summary>
    public string GenerateRefreshToken()
    {
        var randomBytes = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        return Convert.ToBase64String(randomBytes);
    }
}
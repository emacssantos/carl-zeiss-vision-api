using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CarlZeiss.Vision.BL.Common.Abstractions;
using CarlZeiss.Vision.BL.Common.Services.Interface;
using CarlZeiss.Vision.DM.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CarlZeiss.Vision.BL.Common.Services.Impl;

/// <summary>
/// Creates signed JWT access tokens.
/// </summary>
public class JwtTokenService : CarlZeiss.Vision.BL.Common.Services.Interface.IJwtTokenService
{
    private readonly JwtSettings _settings;

    /// <summary>
    /// Initializes the token service.
    /// </summary>
    /// <param name="settings">The JWT settings.</param>
    public JwtTokenService(IOptions<JwtSettings> settings)
    {
        _settings = settings.Value;
    }

    /// <inheritdoc />
    public AuthToken GenerateToken(User user)
    {
        if (string.IsNullOrWhiteSpace(_settings.SigningKey))
        {
            throw new InvalidOperationException("JwtSettings:SigningKey is not configured.");
        }

        var expires = DateTime.UtcNow.AddMinutes(_settings.AccessTokenMinutes > 0 ? _settings.AccessTokenMinutes : 60);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, user.UserName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.Role, user.Role)
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: expires,
            signingCredentials: credentials);
        var encoded = new JwtSecurityTokenHandler().WriteToken(token);
        return new AuthToken(encoded, expires);
    }
}

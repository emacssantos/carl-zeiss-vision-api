using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CarlZeiss.Vision.Api.DM.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CarlZeiss.Vision.Api.Common.Security;

/// <summary>
/// Holds password-security configuration.
/// </summary>
/// <remarks>
/// <see cref="PasswordPepper"/> is a global application salt/pepper. In this assessment it is supplied through
/// appsettings for local development; in production it must come from Vault, Azure Key Vault, AWS Secrets Manager,
/// or an equivalent secrets store and must never be committed as a real production secret.
/// </remarks>
public sealed class SecuritySettings
{
    /// <summary>
    /// Gets or sets the global pepper combined with each password before hashing.
    /// </summary>
    public string PasswordPepper { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the PBKDF2 iteration count.
    /// </summary>
    public int PasswordIterations { get; set; } = 100000;
}

/// <summary>
/// Holds JWT issuer, audience, signing, and lifetime configuration.
/// </summary>
public sealed class JwtSettings
{
    /// <summary>
    /// Gets or sets the token issuer.
    /// </summary>
    public string Issuer { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the expected token audience.
    /// </summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the symmetric signing key.
    /// </summary>
    /// <remarks>
    /// For local assessment this value lives in appsettings; production deployments must load it from a secrets store.
    /// </remarks>
    public string SigningKey { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the access-token lifetime in minutes.
    /// </summary>
    public int AccessTokenMinutes { get; set; } = 60;
}

/// <summary>
/// Represents an issued JWT access token and its expiry.
/// </summary>
/// <param name="AccessToken">The encoded JWT.</param>
/// <param name="ExpiresAtUtc">The token expiry timestamp in UTC.</param>
public sealed record AuthToken(string AccessToken, DateTime ExpiresAtUtc);

/// <summary>
/// Defines password hashing operations using a per-user salt and a global application pepper.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>
    /// Generates a new random per-user salt.
    /// </summary>
    /// <returns>A Base64-encoded salt.</returns>
    string GenerateSalt();

    /// <summary>
    /// Hashes a password with the given per-user salt and the configured global pepper.
    /// </summary>
    /// <param name="password">The plain-text password supplied only at login/registration time.</param>
    /// <param name="salt">The Base64-encoded per-user salt stored on the user row.</param>
    /// <returns>A Base64-encoded PBKDF2 hash.</returns>
    string HashPassword(string password, string salt);

    /// <summary>
    /// Verifies a password against a stored hash using a fixed-time comparison.
    /// </summary>
    /// <param name="password">The password supplied at login.</param>
    /// <param name="salt">The Base64-encoded per-user salt stored on the user row.</param>
    /// <param name="expectedHash">The Base64-encoded stored hash.</param>
    /// <returns><see langword="true"/> when the password matches; otherwise <see langword="false"/>.</returns>
    bool VerifyPassword(string password, string salt, string expectedHash);
}

/// <summary>
/// Implements PBKDF2-HMAC-SHA256 password hashing.
/// </summary>
/// <remarks>
/// The per-user salt is generated independently for every user and stored in the database. The global pepper
/// remains only in configuration/secrets and is never persisted with the user row.
/// </remarks>
public sealed class PasswordHasher : IPasswordHasher
{
    /// <summary>
    /// The configured global pepper.
    /// </summary>
    private readonly string _passwordPepper;

    /// <summary>
    /// The PBKDF2 iteration count.
    /// </summary>
    private readonly int _iterations;

    /// <summary>
    /// Initializes the password hasher from configuration.
    /// </summary>
    /// <param name="settings">The security settings.</param>
    public PasswordHasher(IOptions<SecuritySettings> settings)
        : this(settings.Value.PasswordPepper, settings.Value.PasswordIterations)
    {
    }

    /// <summary>
    /// Initializes the password hasher with explicit values. This constructor is also useful in unit tests.
    /// </summary>
    /// <param name="passwordPepper">The global application pepper.</param>
    /// <param name="iterations">The PBKDF2 iteration count.</param>
    public PasswordHasher(string passwordPepper, int iterations)
    {
        _passwordPepper = passwordPepper ?? string.Empty;
        _iterations = iterations > 0 ? iterations : 100000;
    }

    /// <inheritdoc />
    public string GenerateSalt()
    {
        var saltBytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(saltBytes);
    }

    /// <inheritdoc />
    public string HashPassword(string password, string salt)
    {
        var saltBytes = Convert.FromBase64String(salt);
        var passwordBytes = Encoding.UTF8.GetBytes(password + _passwordPepper);
        var hashBytes = Rfc2898DeriveBytes.Pbkdf2(passwordBytes, saltBytes, _iterations, HashAlgorithmName.SHA256, 32);
        return Convert.ToBase64String(hashBytes);
    }

    /// <inheritdoc />
    public bool VerifyPassword(string password, string salt, string expectedHash)
    {
        try
        {
            var computedHash = HashPassword(password, salt);
            var computedBytes = Convert.FromBase64String(computedHash);
            var expectedBytes = Convert.FromBase64String(expectedHash);
            return CryptographicOperations.FixedTimeEquals(computedBytes, expectedBytes);
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            return false;
        }
    }
}

/// <summary>
/// Defines JWT creation for authenticated users.
/// </summary>
public interface IJwtTokenService
{
    /// <summary>
    /// Creates a signed JWT for a user.
    /// </summary>
    /// <param name="user">The authenticated user.</param>
    /// <returns>The encoded token and expiry.</returns>
    AuthToken GenerateToken(User user);
}

/// <summary>
/// Creates signed JWT access tokens.
/// </summary>
public sealed class JwtTokenService : IJwtTokenService
{
    /// <summary>
    /// The JWT configuration.
    /// </summary>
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
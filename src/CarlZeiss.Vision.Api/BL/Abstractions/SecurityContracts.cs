using CarlZeiss.Vision.Api.DM.Entities;

namespace CarlZeiss.Vision.Api.BL.Abstractions;

/// <summary>
/// Defines password hashing operations used by authentication and database seeding.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>Creates a cryptographically random per-user salt.</summary>
    string GenerateSalt();

    /// <summary>Hashes a password using its per-user salt and configured pepper.</summary>
    string HashPassword(string password, string salt);

    /// <summary>Compares a password with a stored hash using a fixed-time comparison.</summary>
    bool VerifyPassword(string password, string salt, string expectedHash);
}

/// <summary>
/// Represents a signed access token and its expiry.
/// </summary>
/// <param name="AccessToken">The encoded JWT.</param>
/// <param name="ExpiresAtUtc">The token expiry timestamp in UTC.</param>
public sealed record AuthToken(string AccessToken, DateTime ExpiresAtUtc);

/// <summary>
/// Defines JWT creation for an authenticated user.
/// </summary>
public interface IJwtTokenService
{
    /// <summary>Creates an access token for the authenticated user.</summary>
    AuthToken GenerateToken(User user);
}

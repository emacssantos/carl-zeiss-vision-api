namespace CarlZeiss.Vision.BL.Common.Helpers.Interface;

/// <summary>
/// Defines password hashing operations used by authentication and database seeding.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>
    /// Creates a cryptographically random per-user salt.
    /// </summary>
    string GenerateSalt();

    /// <summary>
    /// Hashes a password using its per-user salt and configured pepper.
    /// </summary>
    string HashPassword(string password, string salt);

    /// <summary>
    /// Compares a password with a stored hash using a fixed-time comparison.
    /// </summary>
    bool VerifyPassword(string password, string salt, string expectedHash);
}

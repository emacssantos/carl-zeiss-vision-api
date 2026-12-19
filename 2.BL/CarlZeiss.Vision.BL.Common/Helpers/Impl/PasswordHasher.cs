using System.Security.Cryptography;
using System.Text;
using CarlZeiss.Vision.BL.Common.Helpers.Interface;
using CarlZeiss.Vision.BL.Common.Services;
using Microsoft.Extensions.Options;

namespace CarlZeiss.Vision.BL.Common.Helpers.Impl;

/// <summary>
/// Implements PBKDF2-HMAC-SHA256 password hashing.
/// </summary>
public class PasswordHasher : IPasswordHasher
{
    private readonly string _passwordPepper;
    private readonly int _iterations;

    /// <summary>
    /// Initializes the password hasher from configuration.
    /// </summary>
    public PasswordHasher(IOptions<SecuritySettings> settings)
        : this(settings.Value.PasswordPepper, settings.Value.PasswordIterations)
    {
    }

    /// <summary>
    /// Initializes the password hasher with explicit values.
    /// </summary>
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

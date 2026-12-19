using CarlZeiss.Vision.BL.Common.Helpers.Impl;
using FluentAssertions;

namespace CarlZeiss.Vision.TL.UnitTests.Domain;

/// <summary>
/// Tests for PBKDF2 password hashing with per-user salts and the global pepper.
/// </summary>
public sealed class PasswordHasherTests
{
    /// <summary>
    /// Verifies that the same password produces different hashes when the per-user salt differs.
    /// </summary>
    [Fact]
    public void HashPassword_WithDifferentSalts_ProducesDifferentHashes()
    {
        var hasher = new PasswordHasher("test-pepper", 1000);
        var salt1 = hasher.GenerateSalt();
        var salt2 = hasher.GenerateSalt();
        var hash1 = hasher.HashPassword("Password123!", salt1);
        var hash2 = hasher.HashPassword("Password123!", salt2);
        hash1.Should().NotBe(hash2);
    }

    /// <summary>
    /// Verifies correct and incorrect password checks.
    /// </summary>
    [Fact]
    public void VerifyPassword_WithCorrectPassword_ReturnsTrueAndWithWrongPassword_ReturnsFalse()
    {
        var hasher = new PasswordHasher("test-pepper", 1000);
        var salt = hasher.GenerateSalt();
        var hash = hasher.HashPassword("Secret123!", salt);
        hasher.VerifyPassword("Secret123!", salt, hash).Should().BeTrue();
        hasher.VerifyPassword("Wrong123!", salt, hash).Should().BeFalse();
    }

    /// <summary>
    /// Verifies that the global pepper participates in the derived hash.
    /// </summary>
    [Fact]
    public void HashPassword_WithDifferentPepper_ProducesDifferentHash()
    {
        var salt = new PasswordHasher("pepper-a", 1000).GenerateSalt();
        var hashA = new PasswordHasher("pepper-a", 1000).HashPassword("Password123!", salt);
        var hashB = new PasswordHasher("pepper-b", 1000).HashPassword("Password123!", salt);
        hashA.Should().NotBe(hashB);
    }
}

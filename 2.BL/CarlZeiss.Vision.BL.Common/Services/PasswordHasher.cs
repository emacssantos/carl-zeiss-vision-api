using CarlZeiss.Vision.BL.Common.Helpers.Impl;
using Microsoft.Extensions.Options;

namespace CarlZeiss.Vision.BL.Common.Services;

/// <summary>
/// Compatibility wrapper for callers using the original password-hasher type.
/// </summary>
[Obsolete("Use CarlZeiss.Vision.BL.Common.Helpers.Impl.PasswordHasher instead.")]
#pragma warning disable CS0618
public sealed class PasswordHasher : Helpers.Impl.PasswordHasher, Abstractions.IPasswordHasher
{
    /// <summary>
    /// Initializes the password hasher from configuration.
    /// </summary>
    public PasswordHasher(IOptions<SecuritySettings> settings)
        : base(settings)
    {
    }

    /// <summary>
    /// Initializes the password hasher with explicit values.
    /// </summary>
    public PasswordHasher(string passwordPepper, int iterations)
        : base(passwordPepper, iterations)
    {
    }
}
#pragma warning restore CS0618

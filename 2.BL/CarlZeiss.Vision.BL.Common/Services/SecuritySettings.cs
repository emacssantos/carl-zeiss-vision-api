namespace CarlZeiss.Vision.BL.Common.Services;

/// <summary>
/// Holds password-security configuration.
/// </summary>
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

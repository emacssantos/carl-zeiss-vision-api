namespace CarlZeiss.Vision.BL.Common.Services;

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
    public string SigningKey { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the access-token lifetime in minutes.
    /// </summary>
    public int AccessTokenMinutes { get; set; } = 60;
}

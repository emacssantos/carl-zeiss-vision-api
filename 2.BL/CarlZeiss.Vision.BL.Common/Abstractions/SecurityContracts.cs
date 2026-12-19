namespace CarlZeiss.Vision.BL.Common.Abstractions;

/// <summary>
/// Compatibility interface for callers using the original password-hasher namespace.
/// </summary>
[Obsolete("Use CarlZeiss.Vision.BL.Common.Helpers.Interface.IPasswordHasher instead.")]
public interface IPasswordHasher : CarlZeiss.Vision.BL.Common.Helpers.Interface.IPasswordHasher
{
}

/// <summary>
/// Represents a signed access token and its expiry.
/// </summary>
/// <param name="AccessToken">The encoded JWT.</param>
/// <param name="ExpiresAtUtc">The token expiry timestamp in UTC.</param>
public sealed record AuthToken(string AccessToken, DateTime ExpiresAtUtc);

/// <summary>
/// Compatibility interface for callers using the original JWT-service namespace.
/// </summary>
[Obsolete("Use CarlZeiss.Vision.BL.Common.Services.Interface.IJwtTokenService instead.")]
public interface IJwtTokenService : CarlZeiss.Vision.BL.Common.Services.Interface.IJwtTokenService
{
}

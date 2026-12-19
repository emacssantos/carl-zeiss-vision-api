using CarlZeiss.Vision.BL.Common.Abstractions;
using Microsoft.Extensions.Options;

namespace CarlZeiss.Vision.BL.Common.Services;

/// <summary>
/// Compatibility wrapper for callers using the original JWT token service type.
/// </summary>
[Obsolete("Use CarlZeiss.Vision.BL.Common.Services.Impl.JwtTokenService instead.")]
#pragma warning disable CS0618
public sealed class JwtTokenService : Impl.JwtTokenService, Abstractions.IJwtTokenService
{
    /// <summary>
    /// Initializes the token service.
    /// </summary>
    public JwtTokenService(IOptions<JwtSettings> settings)
        : base(settings)
    {
    }
}
#pragma warning restore CS0618

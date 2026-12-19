using CarlZeiss.Vision.BL.Common.Abstractions;
using CarlZeiss.Vision.DM.Entities;

namespace CarlZeiss.Vision.BL.Common.Services.Interface;

/// <summary>
/// Defines JWT creation for an authenticated user.
/// </summary>
public interface IJwtTokenService
{
    /// <summary>
    /// Creates an access token for the authenticated user.
    /// </summary>
    AuthToken GenerateToken(User user);
}

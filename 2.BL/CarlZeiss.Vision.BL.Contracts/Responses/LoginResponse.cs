using CarlZeiss.Vision.BL.Contracts.Entities;

namespace CarlZeiss.Vision.BL.Contracts.Responses;

/// <summary>
/// Represents a successful login response.
/// </summary>
/// <param name="AccessToken">The JWT access token.</param>
/// <param name="ExpiresAtUtc">The token expiry timestamp in UTC.</param>
/// <param name="UserId">The authenticated user identifier.</param>
/// <param name="UserName">The authenticated username.</param>
/// <param name="Role">The authenticated user role.</param>
public sealed record LoginResponse(string AccessToken, DateTime ExpiresAtUtc, int UserId, string UserName, string Role) : IResponseContract;

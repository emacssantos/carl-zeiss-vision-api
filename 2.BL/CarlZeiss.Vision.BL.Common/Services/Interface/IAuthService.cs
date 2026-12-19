using CarlZeiss.Vision.BL.Common.Errors;
using CarlZeiss.Vision.BL.Common.Models;

namespace CarlZeiss.Vision.BL.Common.Services.Interface;

/// <summary>
/// Defines authentication operations.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Authenticates a user and creates an access token when the credentials are valid.
    /// </summary>
    /// <param name="command">The login command.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A successful login result or an authentication/validation failure.</returns>
    Task<Result<AuthLoginResult>> LoginAsync(LoginCommand command, CancellationToken cancellationToken = default);
}

using CarlZeiss.Vision.BL.Common.Models;
using CarlZeiss.Vision.BL.Common.Services.Interface;
using CarlZeiss.Vision.BL.Contracts.Requests;
using CarlZeiss.Vision.BL.Contracts.Responses;
using CarlZeiss.Vision.Api.Middleware;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarlZeiss.Vision.Api.Controllers;

/// <summary>
/// Exposes authentication endpoints.
/// </summary>
/// <remarks>
/// This iteration supports login for seeded database users. Full user CRUD is intentionally deferred to a future
/// iteration, as recorded in DECISIONS.md.
/// </remarks>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController : ControllerBase
{
    /// <summary>
    /// The authentication service.
    /// </summary>
    private readonly IAuthService _authService;

    /// <summary>
    /// Initializes the controller.
    /// </summary>
    /// <param name="authService">The authentication service.</param>
    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Authenticates a user and returns a JWT access token.
    /// </summary>
    /// <param name="request">The login request.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The access token and public user information.</returns>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var command = new LoginCommand(request.UserName, request.Password);
        var result = await _authService.LoginAsync(command, cancellationToken);
        return ApiProblem.Execute(result, login => Ok(new LoginResponse(login.AccessToken, login.ExpiresAtUtc, login.UserId, login.UserName, login.Role)));
    }
}

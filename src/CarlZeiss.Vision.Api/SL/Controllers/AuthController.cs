using Asp.Versioning;
using CarlZeiss.Vision.Api.BL.Models;
using CarlZeiss.Vision.Api.BL.Services;
using CarlZeiss.Vision.Api.SL.DTOs;
using CarlZeiss.Vision.Api.SL.Middleware;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarlZeiss.Vision.Api.SL.Controllers;

/// <summary>
/// Exposes authentication endpoints.
/// </summary>
/// <remarks>
/// This iteration supports login for seeded database users. Full user CRUD is intentionally deferred to a future
/// iteration, as recorded in DECISIONS.md.
/// </remarks>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/auth")]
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

/// <summary>
/// Exposes cached product-type reference data for frontend selection lists.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/product-types")]
[Authorize]
[Produces("application/json")]
public sealed class ProductTypesController : ControllerBase
{
    /// <summary>
    /// The product service.
    /// </summary>
    private readonly IProductService _productService;

    /// <summary>
    /// Initializes the controller.
    /// </summary>
    /// <param name="productService">The product service.</param>
    public ProductTypesController(IProductService productService)
    {
        _productService = productService;
    }

    /// <summary>
    /// Gets all product types ordered by name.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>Product types from cache or database.</returns>
    /// <remarks>
    /// Product types are seeded reference data in this iteration. The business layer reads them through HybridCache;
    /// stock quantities are never served from this endpoint or cache.
    /// </remarks>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProductTypeResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _productService.GetProductTypesAsync(cancellationToken);
        return ApiProblem.Execute(result, types => Ok(types.Select(type => new ProductTypeResponse(type.Id, type.Name, type.Description)).ToList()));
    }
}
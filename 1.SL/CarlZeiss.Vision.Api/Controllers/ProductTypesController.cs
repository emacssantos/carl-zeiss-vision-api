using CarlZeiss.Vision.BL.Common.Services.Interface;
using CarlZeiss.Vision.BL.Contracts.Requests;
using CarlZeiss.Vision.BL.Contracts.Responses;
using CarlZeiss.Vision.Api.Middleware;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarlZeiss.Vision.Api.Controllers;

/// <summary>
/// Exposes product-type reference data for product selection lists.
/// </summary>
[ApiController]
[Route("api/product-types")]
[Authorize]
[Produces("application/json")]
public sealed class ProductTypesController : ControllerBase
{
    /// <summary>
    /// The product-types service.
    /// </summary>
    private readonly IProductTypesService _productTypesService;

    /// <summary>
    /// Initializes the controller.
    /// </summary>
    /// <param name="productTypesService">The product-types service.</param>
    public ProductTypesController(IProductTypesService productTypesService)
    {
        _productTypesService = productTypesService;
    }

    /// <summary>
    /// Gets all product types ordered by name.
    /// </summary>
    /// <param name="request">Pagination and optional identifier filters.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>Product types ordered by name.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<GetProductTypesResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAll([FromQuery] GetProductTypesRequest request, CancellationToken cancellationToken)
    {
        var result = await _productTypesService.GetAllAsync(request.ToServiceListRequest(), cancellationToken);
        return ApiProblem.Execute(result, types => Ok(types.Select(GetProductTypesResponse.From).ToArray()));
    }
}

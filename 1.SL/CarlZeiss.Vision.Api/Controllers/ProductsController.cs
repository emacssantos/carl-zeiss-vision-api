using CarlZeiss.Vision.BL.Common.Models;
using CarlZeiss.Vision.BL.Common.Services.Interface;
using CarlZeiss.Vision.BL.Contracts.Requests;
using CarlZeiss.Vision.BL.Contracts.Responses;
using CarlZeiss.Vision.Api.Middleware;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarlZeiss.Vision.Api.Controllers;

/// <summary>
/// Exposes product catalogue and stock endpoints.
/// </summary>
/// <remarks>
/// Controllers translate HTTP requests into business commands, delegate rules to BL services, and return response
/// contracts that include current available stock.
/// </remarks>
[ApiController]
[Route("api/products")]
[Authorize]
[Produces("application/json")]
public sealed class ProductsController : ControllerBase
{
    /// <summary>
    /// The product service.
    /// </summary>
    private readonly IProductService _productService;

    /// <summary>
    /// Initializes the controller.
    /// </summary>
    /// <param name="productService">The product service.</param>
    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    /// <summary>
    /// Gets all active products, optionally including product type and inventory data.
    /// </summary>
    /// <param name="request">Pagination and optional identifier filters.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>All active products ordered by name.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<GetProductsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAll([FromQuery] GetProductsRequest request, CancellationToken cancellationToken)
    {
        var result = await _productService.GetAllAsync(request, cancellationToken);
        return ApiProblem.Execute(result, products => Ok(products.Select(GetProductsResponse.From).ToArray()));
    }

    /// <summary>
    /// Gets one active product by its six-digit identifier.
    /// </summary>
    /// <param name="id">The route identifier for the product.</param>
    /// <param name="request">Optional associated-data includes.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The product and any requested associated data.</returns>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(GetProductByIdResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [FromRoute] int id,
        [FromQuery] GetProductByIdRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _productService.GetByIdAsync(id, request, cancellationToken);
        return ApiProblem.Execute(result, product => Ok(GetProductByIdResponse.From(product)));
    }

    /// <summary>
    /// Creates a product with validated catalogue data and initial stock.
    /// </summary>
    /// <param name="request">The creation request.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The created product including its generated six-digit identifier and stock.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateProductRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateProductCommand(request.Name, request.Description, request.Price, request.ProductTypeId, request.InitialStock);
        var result = await _productService.CreateAsync(command, cancellationToken);
        return ApiProblem.Execute(result, product => CreatedAtAction(
            nameof(GetById),
            new { id = product.Id },
            request.IncludeResults
                ? new[] { CreateProductResponse.From(product) }
                : CreateProductResponse.From(product)));
    }

    /// <summary>
    /// Updates the catalogue data of an existing product.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="request">The update request.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The updated product including available stock.</returns>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateProductCommand(id, request.Name, request.Description, request.Price, request.ProductTypeId);
        var result = await _productService.UpdateAsync(command, cancellationToken);
        return ApiProblem.Execute(result, product =>
        {
            var response = UpdateProductResponse.From(product);
            return request.IncludeResults ? Ok(new[] { response }) : Ok(response);
        });
    }

    /// <summary>
    /// Deactivates a product.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="request">Whether to include the changed product in the response.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>No content, or the changed product when requested.</returns>
    /// <remarks>
    /// The assessment calls this DELETE, but the implementation deactivates the row to preserve referential history.
    /// </remarks>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(IReadOnlyList<DeleteProductResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        int id,
        [FromQuery] DeleteProductRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _productService.DeleteAsync(id, cancellationToken);
        return ApiProblem.Execute(result, product => request.IncludeResults
            ? Ok(new[] { DeleteProductResponse.From(product) })
            : NoContent());
    }

    /// <summary>
    /// Decrements available stock by the specified quantity.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="quantity">The positive quantity to remove.</param>
    /// <param name="request">Whether to include the changed product in the response.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>OK with the updated product and remaining stock.</returns>
    [HttpPost("{id:int}/decrement-stock/{quantity:int}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DecrementStock(
        int id,
        int quantity,
        [FromQuery] DecrementStockRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _productService.DecrementStockAsync(id, quantity, cancellationToken);
        return ApiProblem.Execute(result, product =>
        {
            var response = DecrementStockResponse.From(product);
            return request.IncludeResults ? Ok(new[] { response }) : Ok(response);
        });
    }

    /// <summary>
    /// Adds stock by the specified quantity.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="quantity">The positive quantity to add.</param>
    /// <param name="request">Whether to include the changed product in the response.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>OK with the updated product and new stock.</returns>
    [HttpPost("{id:int}/add-to-stock/{quantity:int}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddToStock(
        int id,
        int quantity,
        [FromQuery] AddToStockRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _productService.IncrementStockAsync(id, quantity, cancellationToken);
        return ApiProblem.Execute(result, product =>
        {
            var response = AddToStockResponse.From(product);
            return request.IncludeResults ? Ok(new[] { response }) : Ok(response);
        });
    }

    /// <summary>
    /// Searches active products by partial name.
    /// </summary>
    /// <param name="request">Search text, pagination, and optional identifier filters.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>Matching products and any requested associated data.</returns>
    [HttpGet("search")]
    [ProducesResponseType(typeof(IReadOnlyList<SearchProductsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SearchByName(
        [FromQuery] SearchProductsRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _productService.SearchByNameAsync(request, cancellationToken);
        return ApiProblem.Execute(result, products => Ok(products.Select(SearchProductsResponse.From).ToArray()));
    }

    /// <summary>
    /// Gets active products within an inclusive available-stock range, optionally including associated data.
    /// </summary>
    /// <param name="request">Stock bounds, pagination, and optional identifier filters.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>Products in the requested stock range.</returns>
    [HttpGet("stock-level")]
    [ProducesResponseType(typeof(IReadOnlyList<GetStockLevelProductsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetByStockLevel(
        [FromQuery] GetStockLevelProductsRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _productService.GetByStockRangeAsync(request, cancellationToken);
        return ApiProblem.Execute(result, products => Ok(products.Select(GetStockLevelProductsResponse.From).ToArray()));
    }
}
using Asp.Versioning;
using CarlZeiss.Vision.Api.BL.Models;
using CarlZeiss.Vision.Api.BL.Services;
using CarlZeiss.Vision.Api.SL.DTOs;
using CarlZeiss.Vision.Api.SL.Middleware;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarlZeiss.Vision.Api.SL.Controllers;

/// <summary>
/// Exposes product catalogue and stock endpoints.
/// </summary>
/// <remarks>
/// Controllers translate HTTP requests into business commands, delegate all business rules to BL services, and map
/// entities to response DTOs that include current available stock.
/// </remarks>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/products")]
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
    /// Gets all active products including available stock.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>All active products ordered by name.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProductResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _productService.GetAllAsync(cancellationToken);
        return ApiProblem.Execute(result, products => Ok(products.ToResponse()));
    }

    /// <summary>
    /// Gets one active product by its six-digit identifier.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The product including available stock.</returns>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await _productService.GetByIdAsync(id, cancellationToken);
        return ApiProblem.Execute(result, product => Ok(product.ToResponse()));
    }

    /// <summary>
    /// Creates a product with validated catalogue data and initial stock.
    /// </summary>
    /// <param name="request">The creation request.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The created product including its generated six-digit identifier and stock.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateProductRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateProductCommand(request.Name, request.Description, request.Price, request.ProductTypeId, request.InitialStock);
        var result = await _productService.CreateAsync(command, cancellationToken);
        return ApiProblem.Execute(result, product => Created($"/api/v1/products/{product.Id}", product.ToResponse()));
    }

    /// <summary>
    /// Updates the catalogue data of an existing product.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="request">The update request.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The updated product including available stock.</returns>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateProductCommand(id, request.Name, request.Description, request.Price, request.ProductTypeId);
        var result = await _productService.UpdateAsync(command, cancellationToken);
        return ApiProblem.Execute(result, product => Ok(product.ToResponse()));
    }

    /// <summary>
    /// Deactivates a product.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>No content when deactivation succeeds.</returns>
    /// <remarks>
    /// The assessment calls this DELETE, but the implementation deactivates the row to preserve referential history.
    /// </remarks>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _productService.DeleteAsync(id, cancellationToken);
        return ApiProblem.Execute(result, _ => NoContent());
    }

    /// <summary>
    /// Decrements available stock by the specified quantity.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="quantity">The positive quantity to remove.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>OK with the updated product and remaining stock.</returns>
    [HttpPost("{id:int}/decrement-stock/{quantity:int}")]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DecrementStock(int id, int quantity, CancellationToken cancellationToken)
    {
        var result = await _productService.DecrementStockAsync(id, quantity, cancellationToken);
        return ApiProblem.Execute(result, product => Ok(product.ToResponse()));
    }

    /// <summary>
    /// Adds stock by the specified quantity.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="quantity">The positive quantity to add.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>OK with the updated product and new stock.</returns>
    [HttpPost("{id:int}/add-to-stock/{quantity:int}")]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddToStock(int id, int quantity, CancellationToken cancellationToken)
    {
        var result = await _productService.IncrementStockAsync(id, quantity, cancellationToken);
        return ApiProblem.Execute(result, product => Ok(product.ToResponse()));
    }

    /// <summary>
    /// Searches active products by partial name.
    /// </summary>
    /// <param name="name">The partial name text.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>Matching products including available stock.</returns>
    [HttpGet("search")]
    [ProducesResponseType(typeof(IReadOnlyList<ProductResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SearchByName([FromQuery] string name, CancellationToken cancellationToken)
    {
        var result = await _productService.SearchByNameAsync(name, cancellationToken);
        return ApiProblem.Execute(result, products => Ok(products.ToResponse()));
    }

    /// <summary>
    /// Gets active products within an inclusive available-stock range.
    /// </summary>
    /// <param name="min">The inclusive minimum stock.</param>
    /// <param name="max">The inclusive maximum stock.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>Products in the requested stock range.</returns>
    [HttpGet("stock-level")]
    [ProducesResponseType(typeof(IReadOnlyList<ProductResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetByStockLevel([FromQuery] int min, [FromQuery] int max, CancellationToken cancellationToken)
    {
        var result = await _productService.GetByStockRangeAsync(min, max, cancellationToken);
        return ApiProblem.Execute(result, products => Ok(products.ToResponse()));
    }
}
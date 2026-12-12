using CarlZeiss.Vision.Api.DM.Entities;

namespace CarlZeiss.Vision.Api.SL.DTOs;

/// <summary>
/// Represents the HTTP request body for creating a product.
/// </summary>
/// <param name="Name">The unique product name.</param>
/// <param name="Description">An optional product description.</param>
/// <param name="Price">The unit price.</param>
/// <param name="ProductTypeId">The product type identifier.</param>
/// <param name="InitialStock">The initial available stock quantity.</param>
public sealed record CreateProductRequest(string Name, string? Description, decimal Price, int ProductTypeId, int InitialStock);

/// <summary>
/// Represents the HTTP request body for updating a product.
/// </summary>
/// <param name="Name">The unique product name.</param>
/// <param name="Description">An optional product description.</param>
/// <param name="Price">The unit price.</param>
/// <param name="ProductTypeId">The product type identifier.</param>
public sealed record UpdateProductRequest(string Name, string? Description, decimal Price, int ProductTypeId);

/// <summary>
/// Represents an HTTP login request.
/// </summary>
/// <param name="UserName">The username.</param>
/// <param name="Password">The plain-text password sent only over the login request.</param>
public sealed record LoginRequest(string UserName, string Password);

/// <summary>
/// Represents a product returned by the API, including current available stock.
/// </summary>
/// <param name="Id">The six-digit product identifier.</param>
/// <param name="Name">The product name.</param>
/// <param name="Description">The optional product description.</param>
/// <param name="Price">The unit price.</param>
/// <param name="ProductTypeId">The product type identifier.</param>
/// <param name="ProductTypeName">The product type name.</param>
/// <param name="StockQuantity">The currently available stock quantity.</param>
/// <param name="IsActive">Whether the product is active.</param>
/// <param name="CreatedAt">The creation timestamp in UTC.</param>
/// <param name="UpdatedAt">The last update timestamp in UTC, if any.</param>
public sealed record ProductResponse(
    int Id,
    string Name,
    string? Description,
    decimal Price,
    int ProductTypeId,
    string ProductTypeName,
    int StockQuantity,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

/// <summary>
/// Represents a product type returned by the API.
/// </summary>
/// <param name="Id">The product type identifier.</param>
/// <param name="Name">The product type name.</param>
/// <param name="Description">The optional product type description.</param>
public sealed record ProductTypeResponse(int Id, string Name, string? Description);

/// <summary>
/// Represents a successful login response.
/// </summary>
/// <param name="AccessToken">The JWT access token.</param>
/// <param name="ExpiresAtUtc">The token expiry timestamp in UTC.</param>
/// <param name="UserId">The authenticated user identifier.</param>
/// <param name="UserName">The authenticated username.</param>
/// <param name="Role">The authenticated user role.</param>
public sealed record LoginResponse(string AccessToken, DateTime ExpiresAtUtc, int UserId, string UserName, string Role);

/// <summary>
/// Provides manual mappings from domain entities to API response DTOs.
/// </summary>
/// <remarks>
/// Manual mapping is deliberately small and explicit for this assessment and avoids hiding field selection behind
/// reflection-based configuration.
/// </remarks>
public static class ProductMappingExtensions
{
    /// <summary>
    /// Maps a product entity to its API response.
    /// </summary>
    /// <param name="product">The product entity.</param>
    /// <returns>The product response including available stock.</returns>
    public static ProductResponse ToResponse(this Product product)
    {
        return new ProductResponse(
            product.Id,
            product.Name,
            product.Description,
            product.Price,
            product.ProductTypeId,
            product.ProductType?.Name ?? string.Empty,
            product.ProductInventory?.QuantityAvailable ?? 0,
            product.IsActive,
            product.CreatedAt,
            product.UpdatedAt);
    }

    /// <summary>
    /// Maps a collection of products to API responses.
    /// </summary>
    /// <param name="products">The product entities.</param>
    /// <returns>The product responses.</returns>
    public static IReadOnlyList<ProductResponse> ToResponse(this IEnumerable<Product> products)
    {
        return products.Select(product => product.ToResponse()).ToList();
    }

    /// <summary>
    /// Maps a product type entity to its API response.
    /// </summary>
    /// <param name="productType">The product type entity.</param>
    /// <returns>The product type response.</returns>
    public static ProductTypeResponse ToResponse(this ProductType productType)
    {
        return new ProductTypeResponse(productType.Id, productType.Name, productType.Description);
    }
}
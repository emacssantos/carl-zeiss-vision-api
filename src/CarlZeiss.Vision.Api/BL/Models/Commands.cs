namespace CarlZeiss.Vision.Api.BL.Models;

/// <summary>
/// Represents the data required to create a product.
/// </summary>
/// <param name="Name">The unique product name.</param>
/// <param name="Description">An optional product description.</param>
/// <param name="Price">The unit price.</param>
/// <param name="ProductTypeId">The product type identifier.</param>
/// <param name="InitialStock">The initial available stock quantity.</param>
/// <remarks>
/// Keeping commands in the business layer prevents BL services from depending on HTTP DTO types declared in SL.
/// </remarks>
public sealed record CreateProductCommand(string Name, string? Description, decimal Price, int ProductTypeId, int InitialStock);

/// <summary>
/// Represents the data required to update a product catalogue record.
/// </summary>
/// <param name="Id">The product identifier.</param>
/// <param name="Name">The unique product name.</param>
/// <param name="Description">An optional product description.</param>
/// <param name="Price">The unit price.</param>
/// <param name="ProductTypeId">The product type identifier.</param>
public sealed record UpdateProductCommand(int Id, string Name, string? Description, decimal Price, int ProductTypeId);

/// <summary>
/// Represents a login attempt.
/// </summary>
/// <param name="UserName">The username.</param>
/// <param name="Password">The plain-text password supplied only for this authentication request.</param>
public sealed record LoginCommand(string UserName, string Password);

/// <summary>
/// Represents a product-type snapshot returned by the business layer and stored in the cache.
/// </summary>
/// <param name="Id">The product type identifier.</param>
/// <param name="Name">The product type name.</param>
/// <param name="Description">The optional product type description.</param>
/// <remarks>
/// A simple immutable snapshot is cached instead of the EF entity because HybridCache serializes cached values;
/// entities with private constructors/setters and navigation graphs are not suitable cache payloads.
/// </remarks>
public sealed record ProductTypeResult(int Id, string Name, string? Description);
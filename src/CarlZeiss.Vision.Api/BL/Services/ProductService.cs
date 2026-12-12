using CarlZeiss.Vision.Api.BL.Models;
using CarlZeiss.Vision.Api.Common.Errors;
using CarlZeiss.Vision.Api.DL.Repositories;
using CarlZeiss.Vision.Api.DM.Entities;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace CarlZeiss.Vision.Api.BL.Services;

/// <summary>
/// Implements product business operations.
/// </summary>
/// <remarks>
/// The service validates commands, checks unique names and product types, delegates persistence to repositories,
/// and commits through <see cref="IUnitOfWork"/>. Expected failures are returned as <see cref="Result{T}"/> values.
/// </remarks>
public sealed class ProductService : IProductService
{
    /// <summary>
    /// The product repository.
    /// </summary>
    private readonly IProductRepository _productRepository;

    /// <summary>
    /// The product-type repository.
    /// </summary>
    private readonly IProductTypeRepository _productTypeRepository;

    /// <summary>
    /// The unit of work used to commit repository changes.
    /// </summary>
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// The create-product validator.
    /// </summary>
    private readonly IValidator<CreateProductCommand> _createValidator;

    /// <summary>
    /// The update-product validator.
    /// </summary>
    private readonly IValidator<UpdateProductCommand> _updateValidator;

    /// <summary>
    /// The hybrid cache used only for infrequently changing product-type reference data.
    /// </summary>
    private readonly HybridCache _cache;

    /// <summary>
    /// The logger.
    /// </summary>
    private readonly ILogger<ProductService> _logger;

    /// <summary>
    /// Initializes the product service.
    /// </summary>
    /// <param name="productRepository">The product repository.</param>
    /// <param name="productTypeRepository">The product-type repository.</param>
    /// <param name="unitOfWork">The unit of work.</param>
    /// <param name="createValidator">The create-product validator.</param>
    /// <param name="updateValidator">The update-product validator.</param>
    /// <param name="cache">The hybrid cache.</param>
    /// <param name="logger">The logger.</param>
    public ProductService(
        IProductRepository productRepository,
        IProductTypeRepository productTypeRepository,
        IUnitOfWork unitOfWork,
        IValidator<CreateProductCommand> createValidator,
        IValidator<UpdateProductCommand> updateValidator,
        HybridCache cache,
        ILogger<ProductService> logger)
    {
        _productRepository = productRepository;
        _productTypeRepository = productTypeRepository;
        _unitOfWork = unitOfWork;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _cache = cache;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<Product>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var products = await _productRepository.GetAllWithInventoryAsync(cancellationToken);
        return Result<IReadOnlyList<Product>>.Success(products);
    }

    /// <inheritdoc />
    public async Task<Result<Product>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdWithInventoryAsync(id, trackChanges: false, cancellationToken);
        return product is null
            ? Result<Product>.Failure(ErrorCodes.ProductNotFound, "Product was not found.")
            : Result<Product>.Success(product);
    }

    /// <inheritdoc />
    public async Task<Result<Product>> CreateAsync(CreateProductCommand command, CancellationToken cancellationToken = default)
    {
        var validation = await _createValidator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<Product>.Failure(ErrorCodes.ValidationFailed, ValidationMessage(validation));
        }

        if (!await ProductTypeExistsAsync(command.ProductTypeId, cancellationToken))
        {
            return Result<Product>.Failure(ErrorCodes.ProductTypeNotFound, "Product type was not found.");
        }

        if (await _productRepository.NameExistsAsync(command.Name.Trim(), null, cancellationToken))
        {
            return Result<Product>.Failure(ErrorCodes.ProductAlreadyExists, "A product with the same name already exists.");
        }

        var product = Product.Create(command.Name, command.Description, command.Price, command.ProductTypeId, command.InitialStock);
        await _productRepository.AddAsync(product, cancellationToken);
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Failed to create product {ProductName} due to a persistence conflict.", command.Name);
            return Result<Product>.Failure(ErrorCodes.ProductAlreadyExists, "A product with the same name already exists.");
        }

        _logger.LogInformation("Created product {ProductId} with stock {Stock}.", product.Id, command.InitialStock);
        return Result<Product>.Success(product);
    }

    /// <inheritdoc />
    public async Task<Result<Product>> UpdateAsync(UpdateProductCommand command, CancellationToken cancellationToken = default)
    {
        var validation = await _updateValidator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<Product>.Failure(ErrorCodes.ValidationFailed, ValidationMessage(validation));
        }

        var product = await _productRepository.GetByIdWithInventoryAsync(command.Id, trackChanges: true, cancellationToken);
        if (product is null)
        {
            return Result<Product>.Failure(ErrorCodes.ProductNotFound, "Product was not found.");
        }

        if (!await ProductTypeExistsAsync(command.ProductTypeId, cancellationToken))
        {
            return Result<Product>.Failure(ErrorCodes.ProductTypeNotFound, "Product type was not found.");
        }

        if (await _productRepository.NameExistsAsync(command.Name.Trim(), command.Id, cancellationToken))
        {
            return Result<Product>.Failure(ErrorCodes.ProductAlreadyExists, "A product with the same name already exists.");
        }

        product.UpdateDetails(command.Name, command.Description, command.Price, command.ProductTypeId);
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict while updating product {ProductId}.", command.Id);
            return Result<Product>.Failure(ErrorCodes.ConcurrencyConflict, "The product was changed by another request. Reload and try again.");
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Failed to update product {ProductId} due to a persistence conflict.", command.Id);
            return Result<Product>.Failure(ErrorCodes.ProductAlreadyExists, "A product with the same name already exists.");
        }

        return Result<Product>.Success(product);
    }

    /// <inheritdoc />
    public async Task<Result<Product>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdWithInventoryAsync(id, trackChanges: true, cancellationToken);
        if (product is null)
        {
            return Result<Product>.Failure(ErrorCodes.ProductNotFound, "Product was not found.");
        }

        product.Deactivate();
        await SaveWithConcurrencyHandlingAsync(product.Id, cancellationToken);
        return Result<Product>.Success(product);
    }

    /// <inheritdoc />
    public async Task<Result<Product>> DecrementStockAsync(int id, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
        {
            return Result<Product>.Failure(ErrorCodes.InvalidStockQuantity, "Quantity must be greater than zero.");
        }

        var product = await _productRepository.GetByIdWithInventoryAsync(id, trackChanges: true, cancellationToken);
        if (product is null || product.ProductInventory is null)
        {
            return Result<Product>.Failure(ErrorCodes.ProductNotFound, "Product was not found.");
        }

        if (quantity > product.ProductInventory.QuantityAvailable)
        {
            return Result<Product>.Failure(ErrorCodes.StockInsufficient, "Insufficient stock for this operation.");
        }

        try
        {
            product.ProductInventory.DecrementStock(quantity);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict while decrementing stock for product {ProductId}.", id);
            return Result<Product>.Failure(ErrorCodes.ConcurrencyConflict, "Stock was changed by another request. Reload and try again.");
        }
        catch (InvalidOperationException)
        {
            return Result<Product>.Failure(ErrorCodes.StockInsufficient, "Insufficient stock for this operation.");
        }

        return Result<Product>.Success(product);
    }

    /// <inheritdoc />
    public async Task<Result<Product>> IncrementStockAsync(int id, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
        {
            return Result<Product>.Failure(ErrorCodes.InvalidStockQuantity, "Quantity must be greater than zero.");
        }

        var product = await _productRepository.GetByIdWithInventoryAsync(id, trackChanges: true, cancellationToken);
        if (product is null || product.ProductInventory is null)
        {
            return Result<Product>.Failure(ErrorCodes.ProductNotFound, "Product was not found.");
        }

        product.ProductInventory.IncrementStock(quantity);
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict while incrementing stock for product {ProductId}.", id);
            return Result<Product>.Failure(ErrorCodes.ConcurrencyConflict, "Stock was changed by another request. Reload and try again.");
        }

        return Result<Product>.Success(product);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<Product>>> SearchByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result<IReadOnlyList<Product>>.Failure(ErrorCodes.ValidationFailed, "Search name is required.");
        }

        var products = await _productRepository.SearchByNameAsync(name.Trim(), cancellationToken);
        return Result<IReadOnlyList<Product>>.Success(products);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<Product>>> GetByStockRangeAsync(int minimum, int maximum, CancellationToken cancellationToken = default)
    {
        if (minimum < 0 || maximum < minimum)
        {
            return Result<IReadOnlyList<Product>>.Failure(ErrorCodes.ValidationFailed, "Stock range is invalid. Minimum must be zero or greater and maximum must be greater than or equal to minimum.");
        }

        var products = await _productRepository.GetByStockRangeAsync(minimum, maximum, cancellationToken);
        return Result<IReadOnlyList<Product>>.Success(products);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ProductTypeResult>>> GetProductTypesAsync(CancellationToken cancellationToken = default)
    {
        var types = await GetProductTypesFromCacheAsync(cancellationToken);
        return Result<IReadOnlyList<ProductTypeResult>>.Success(types);
    }

    /// <summary>
    /// Determines whether a product type exists, using cached reference data.
    /// </summary>
    /// <param name="productTypeId">The product type identifier.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns><see langword="true"/> when the type exists.</returns>
    private async Task<bool> ProductTypeExistsAsync(int productTypeId, CancellationToken cancellationToken)
    {
        var types = await GetProductTypesFromCacheAsync(cancellationToken);
        return types.Any(type => type.Id == productTypeId);
    }

    /// <summary>
    /// Gets product types from <see cref="HybridCache"/> or loads them from the repository on a cache miss.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>Product types ordered by name.</returns>
    /// <remarks>
    /// Product types are seeded reference data and are not modified in this iteration, so a bounded cache lifetime is safe.
    /// Stock data is intentionally never cached.
    /// </remarks>
    private async Task<IReadOnlyList<ProductTypeResult>> GetProductTypesFromCacheAsync(CancellationToken cancellationToken)
    {
        var options = new HybridCacheEntryOptions
        {
            Expiration = TimeSpan.FromMinutes(30),
            LocalCacheExpiration = TimeSpan.FromMinutes(30)
        };
        var types = await _cache.GetOrCreateAsync(
            "product-types",
            async token => (await _productTypeRepository.GetAllOrderedAsync(token))
                .Select(type => new ProductTypeResult(type.Id, type.Name, type.Description))
                .ToArray(),
            options,
            tags: null,
            cancellationToken);
        return types;
    }

    /// <summary>
    /// Saves tracked product changes and translates concurrency failures into a result where the caller needs one.
    /// </summary>
    /// <param name="productId">The product identifier used for logging.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <remarks>
    /// This helper is used only by deactivation, where the public error translation is handled by middleware if an
    /// unexpected concurrency exception escapes. Keeping it private avoids duplicating save logic.
    /// </remarks>
    private async Task SaveWithConcurrencyHandlingAsync(int productId, CancellationToken cancellationToken)
    {
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict while saving product {ProductId}.", productId);
            throw;
        }
    }

    /// <summary>
    /// Builds a single client-readable message from FluentValidation failures.
    /// </summary>
    /// <param name="validationResult">The validation result.</param>
    /// <returns>A semicolon-separated message.</returns>
    private static string ValidationMessage(FluentValidation.Results.ValidationResult validationResult)
    {
        return string.Join("; ", validationResult.Errors.Select(error => error.ErrorMessage));
    }
}
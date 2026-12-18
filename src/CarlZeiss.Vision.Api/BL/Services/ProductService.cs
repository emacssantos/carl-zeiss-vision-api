using CarlZeiss.Vision.Api.BL.Abstractions;
using CarlZeiss.Vision.Api.BL.Models;
using CarlZeiss.Vision.Api.Common.Errors;
using CarlZeiss.Vision.Api.DM.Entities;
using FluentValidation;

namespace CarlZeiss.Vision.Api.BL.Services;

/// <summary>
/// Implements product business operations.
/// </summary>
/// <remarks>
/// The service validates commands, checks product rules, delegates persistence through application-owned
/// repository contracts, and commits through <see cref="IUnitOfWork"/>.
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
    /// <param name="logger">The logger.</param>
    public ProductService(
        IProductRepository productRepository,
        IProductTypeRepository productTypeRepository,
        IUnitOfWork unitOfWork,
        IValidator<CreateProductCommand> createValidator,
        IValidator<UpdateProductCommand> updateValidator,
        ILogger<ProductService> logger)
    {
        _productRepository = productRepository;
        _productTypeRepository = productTypeRepository;
        _unitOfWork = unitOfWork;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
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

        var product = Product.Create(
            command.Name,
            command.Description,
            command.Price,
            command.ProductTypeId,
            command.InitialStock);
        await _productRepository.AddAsync(product, cancellationToken);
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateProductNameException ex)
        {
            _logger.LogWarning(ex, "A product named {ProductName} was created concurrently.", command.Name);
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
        catch (PersistenceConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict while updating product {ProductId}.", command.Id);
            return Result<Product>.Failure(ErrorCodes.ConcurrencyConflict, "The product was changed by another request. Reload and try again.");
        }
        catch (DuplicateProductNameException ex)
        {
            _logger.LogWarning(ex, "A product name conflict occurred while updating product {ProductId}.", command.Id);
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
        catch (PersistenceConcurrencyException ex)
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

        try
        {
            product.ProductInventory.IncrementStock(quantity);
        }
        catch (ArgumentOutOfRangeException)
        {
            return Result<Product>.Failure(ErrorCodes.InvalidStockQuantity, "The resulting stock quantity is too large.");
        }

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (PersistenceConcurrencyException ex)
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
    public async Task<Result<IReadOnlyList<ProductType>>> GetProductTypesAsync(CancellationToken cancellationToken = default)
    {
        var types = await _productTypeRepository.GetAllOrderedAsync(cancellationToken);
        return Result<IReadOnlyList<ProductType>>.Success(types);
    }

    /// <summary>
    /// Determines whether a product type exists.
    /// </summary>
    /// <param name="productTypeId">The product type identifier.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns><see langword="true"/> when the type exists.</returns>
    private async Task<bool> ProductTypeExistsAsync(int productTypeId, CancellationToken cancellationToken)
    {
        var types = await _productTypeRepository.GetAllOrderedAsync(cancellationToken);
        return types.Any(type => type.Id == productTypeId);
    }

    /// <summary>
    /// Saves tracked product changes and translates concurrency failures into a result where the caller needs one.
    /// </summary>
    /// <param name="productId">The product identifier used for logging.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <remarks>
    /// The exception is rethrown so the API middleware can translate it to a conflict response.
    /// </remarks>
    private async Task SaveWithConcurrencyHandlingAsync(int productId, CancellationToken cancellationToken)
    {
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (PersistenceConcurrencyException ex)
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
using CarlZeiss.Vision.BL.Common.Errors;
using CarlZeiss.Vision.BL.Common.Mappings;
using CarlZeiss.Vision.BL.Common.Models;
using CarlZeiss.Vision.BL.Contracts.Requests;
using CarlZeiss.Vision.BL.Contracts.Responses;
using CarlZeiss.Vision.DL;
using CarlZeiss.Vision.DL.Repositories.Interface;
using CarlZeiss.Vision.DL.UnitOfWork;
using CarlZeiss.Vision.DM.Entities;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace CarlZeiss.Vision.BL.Common.Services;

/// <summary>
/// Implements product business operations.
/// </summary>
/// <remarks>
/// The service validates commands, checks product rules, delegates persistence through application-owned
/// repository contracts, and commits through <see cref="IUnitOfWork"/>.
/// </remarks>
#pragma warning disable CS0618
public sealed class ProductService : Interface.IProductService
#pragma warning restore CS0618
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
    /// The cached product-type service.
    /// </summary>
    private readonly Interface.IProductTypesService _productTypesService;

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
    /// The list-request validator.
    /// </summary>
    private readonly IValidator<ListRequest> _listRequestValidator;

    /// <summary>
    /// The logger.
    /// </summary>
    private readonly ILogger<ProductService> _logger;

    /// <summary>
    /// Initializes the product service.
    /// </summary>
    /// <param name="productRepository">The product repository.</param>
    /// <param name="productTypeRepository">The product-type repository.</param>
    /// <param name="productTypesService">The cached product-type service.</param>
    /// <param name="unitOfWork">The unit of work.</param>
    /// <param name="createValidator">The create-product validator.</param>
    /// <param name="updateValidator">The update-product validator.</param>
    /// <param name="listRequestValidator">The shared list-request validator.</param>
    /// <param name="logger">The logger.</param>
    public ProductService(
        IProductRepository productRepository,
        IProductTypeRepository productTypeRepository,
        Interface.IProductTypesService productTypesService,
        IUnitOfWork unitOfWork,
        IValidator<CreateProductCommand> createValidator,
        IValidator<UpdateProductCommand> updateValidator,
        IValidator<ListRequest> listRequestValidator,
        ILogger<ProductService> logger)
    {
        _productRepository = productRepository;
        _productTypeRepository = productTypeRepository;
        _productTypesService = productTypesService;
        _unitOfWork = unitOfWork;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _listRequestValidator = listRequestValidator;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ProductResponse>>> GetAllAsync(GetProductsRequest request, CancellationToken cancellationToken = default)
    {
        var validationMessage = await ListRequestValidationMessageAsync(request.ToListRequest(), cancellationToken);
        if (validationMessage is not null)
        {
            return Result<IReadOnlyList<ProductResponse>>.Failure(ErrorCodes.ValidationFailed, validationMessage);
        }

        var criteria = request.ToCriteria(includeProductTypeNavigation: false);
        var products = await _productRepository.FindByCriteriaAsync(criteria, cancellationToken);
        var responses = await IncludeProductTypesFromCacheAsync(
            products.ToResponse(),
            request.IncludeProductType,
            cancellationToken);
        return Result<IReadOnlyList<ProductResponse>>.Success(responses);
    }

    /// <inheritdoc />
    public async Task<Result<ProductResponse>> GetByIdAsync(
        int id,
        GetProductByIdRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (id <= 0)
        {
            return Result<ProductResponse>.Failure(ErrorCodes.ValidationFailed, "Product identifier is required.");
        }

        var criteria = request.ToCriteria(id, includeProductTypeNavigation: false);
        var product = (await _productRepository.FindByCriteriaAsync(criteria, cancellationToken)).FirstOrDefault();
        if (product is null)
        {
            return Result<ProductResponse>.Failure(ErrorCodes.ProductNotFound, "Product was not found.");
        }

        var productResponse = product.ToResponse();
        var responses = await IncludeProductTypesFromCacheAsync(
            [productResponse],
            request.IncludeProductType,
            cancellationToken);
        return Result<ProductResponse>.Success(responses[0]);
    }

    /// <inheritdoc />
    public async Task<Result<ProductResponse>> CreateAsync(CreateProductCommand command, CancellationToken cancellationToken = default)
    {
        var validation = await _createValidator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<ProductResponse>.Failure(ErrorCodes.ValidationFailed, ValidationMessage(validation));
        }

        var productType = await _productTypeRepository.GetByIdAsync(command.ProductTypeId, cancellationToken);
        if (productType is null)
        {
            return Result<ProductResponse>.Failure(ErrorCodes.ProductTypeNotFound, "Product type was not found.");
        }

        if (await _productRepository.NameExistsAsync(command.Name.Trim(), null, cancellationToken))
        {
            return Result<ProductResponse>.Failure(ErrorCodes.ProductAlreadyExists, "A product with the same name already exists.");
        }

        var productInventory = _productRepository.CreateInitialInventory(command.InitialStock);
        var product = _productRepository.CreateProduct(
            command.Name,
            command.Description,
            command.Price,
            command.ProductTypeId,
            productInventory);
        await _productRepository.AddAsync(product, cancellationToken);
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateProductNameException ex)
        {
            _logger.LogWarning(ex, "A product named {ProductName} was created concurrently.", command.Name);
            return Result<ProductResponse>.Failure(ErrorCodes.ProductAlreadyExists, "A product with the same name already exists.");
        }

        _logger.LogInformation("Created product {ProductId} with stock {Stock}.", product.Id, command.InitialStock);
        return Result<ProductResponse>.Success(product.ToResponse() with { ProductTypeName = productType.Name });
    }

    /// <inheritdoc />
    public async Task<Result<ProductResponse>> UpdateAsync(UpdateProductCommand command, CancellationToken cancellationToken = default)
    {
        var validation = await _updateValidator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<ProductResponse>.Failure(ErrorCodes.ValidationFailed, ValidationMessage(validation));
        }

        var product = await _productRepository.GetByIdWithInventoryAsync(command.Id, trackChanges: true, cancellationToken);
        if (product is null)
        {
            return Result<ProductResponse>.Failure(ErrorCodes.ProductNotFound, "Product was not found.");
        }

        var productType = await _productTypeRepository.GetByIdAsync(command.ProductTypeId, cancellationToken);
        if (productType is null)
        {
            return Result<ProductResponse>.Failure(ErrorCodes.ProductTypeNotFound, "Product type was not found.");
        }

        if (await _productRepository.NameExistsAsync(command.Name.Trim(), command.Id, cancellationToken))
        {
            return Result<ProductResponse>.Failure(ErrorCodes.ProductAlreadyExists, "A product with the same name already exists.");
        }

        _productRepository.UpdateDetails(product, command.Name, command.Description, command.Price, command.ProductTypeId);
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (PersistenceConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict while updating product {ProductId}.", command.Id);
            return Result<ProductResponse>.Failure(ErrorCodes.ConcurrencyConflict, "The product was changed by another request. Reload and try again.");
        }
        catch (DuplicateProductNameException ex)
        {
            _logger.LogWarning(ex, "A product name conflict occurred while updating product {ProductId}.", command.Id);
            return Result<ProductResponse>.Failure(ErrorCodes.ProductAlreadyExists, "A product with the same name already exists.");
        }

        return Result<ProductResponse>.Success(product.ToResponse() with { ProductTypeName = productType.Name });
    }

    /// <inheritdoc />
    public async Task<Result<ProductResponse>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdWithInventoryAsync(id, trackChanges: true, cancellationToken);
        if (product is null)
        {
            return Result<ProductResponse>.Failure(ErrorCodes.ProductNotFound, "Product was not found.");
        }

        _productRepository.Deactivate(product);
        await SaveWithConcurrencyHandlingAsync(product.Id, cancellationToken);
        return Result<ProductResponse>.Success(product.ToResponse());
    }

    /// <inheritdoc />
    public async Task<Result<ProductResponse>> DecrementStockAsync(int id, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
        {
            return Result<ProductResponse>.Failure(ErrorCodes.InvalidStockQuantity, "Quantity must be greater than zero.");
        }

        var product = await _productRepository.GetByIdWithInventoryAsync(id, trackChanges: true, cancellationToken);
        if (product is null || product.ProductInventory is null)
        {
            return Result<ProductResponse>.Failure(ErrorCodes.ProductNotFound, "Product was not found.");
        }

        if (quantity > product.ProductInventory.QuantityAvailable)
        {
            return Result<ProductResponse>.Failure(ErrorCodes.StockInsufficient, "Insufficient stock for this operation.");
        }

        try
        {
            _productRepository.DecrementStock(product.ProductInventory, quantity);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (PersistenceConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict while decrementing stock for product {ProductId}.", id);
            return Result<ProductResponse>.Failure(ErrorCodes.ConcurrencyConflict, "Stock was changed by another request. Reload and try again.");
        }
        catch (InvalidOperationException)
        {
            return Result<ProductResponse>.Failure(ErrorCodes.StockInsufficient, "Insufficient stock for this operation.");
        }

        return Result<ProductResponse>.Success(product.ToResponse());
    }

    /// <inheritdoc />
    public async Task<Result<ProductResponse>> IncrementStockAsync(int id, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
        {
            return Result<ProductResponse>.Failure(ErrorCodes.InvalidStockQuantity, "Quantity must be greater than zero.");
        }

        var product = await _productRepository.GetByIdWithInventoryAsync(id, trackChanges: true, cancellationToken);
        if (product is null || product.ProductInventory is null)
        {
            return Result<ProductResponse>.Failure(ErrorCodes.ProductNotFound, "Product was not found.");
        }

        try
        {
            _productRepository.IncrementStock(product.ProductInventory, quantity);
        }
        catch (ArgumentOutOfRangeException)
        {
            return Result<ProductResponse>.Failure(ErrorCodes.InvalidStockQuantity, "The resulting stock quantity is too large.");
        }

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (PersistenceConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict while incrementing stock for product {ProductId}.", id);
            return Result<ProductResponse>.Failure(ErrorCodes.ConcurrencyConflict, "Stock was changed by another request. Reload and try again.");
        }

        return Result<ProductResponse>.Success(product.ToResponse());
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ProductResponse>>> SearchByNameAsync(
        SearchProductsRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return Result<IReadOnlyList<ProductResponse>>.Failure(ErrorCodes.ValidationFailed, "Search name is required.");
        }

        var validationMessage = await ListRequestValidationMessageAsync(request.ToListRequest(), cancellationToken);
        if (validationMessage is not null)
        {
            return Result<IReadOnlyList<ProductResponse>>.Failure(ErrorCodes.ValidationFailed, validationMessage);
        }

        var criteria = request.ToCriteria(includeProductTypeNavigation: false);
        var products = await _productRepository.FindByCriteriaAsync(criteria, cancellationToken);
        var responses = await IncludeProductTypesFromCacheAsync(
            products.ToResponse(),
            request.IncludeProductType,
            cancellationToken);
        return Result<IReadOnlyList<ProductResponse>>.Success(responses);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ProductResponse>>> GetByStockRangeAsync(
        GetStockLevelProductsRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Min < 0 || request.Max < request.Min)
        {
            return Result<IReadOnlyList<ProductResponse>>.Failure(ErrorCodes.ValidationFailed, "Stock range is invalid. Minimum must be zero or greater and maximum must be greater than or equal to minimum.");
        }

        var validationMessage = await ListRequestValidationMessageAsync(request.ToListRequest(), cancellationToken);
        if (validationMessage is not null)
        {
            return Result<IReadOnlyList<ProductResponse>>.Failure(ErrorCodes.ValidationFailed, validationMessage);
        }

        var criteria = request.ToCriteria(includeProductTypeNavigation: false);
        var products = await _productRepository.FindByCriteriaAsync(criteria, cancellationToken);
        var responses = await IncludeProductTypesFromCacheAsync(
            products.ToResponse(),
            request.IncludeProductType,
            cancellationToken);
        return Result<IReadOnlyList<ProductResponse>>.Success(responses);
    }

    private async Task<IReadOnlyList<ProductResponse>> IncludeProductTypesFromCacheAsync(
        IReadOnlyList<ProductResponse> products,
        bool includeProductType,
        CancellationToken cancellationToken)
    {
        if (!includeProductType || products.Count == 0)
        {
            return products;
        }

        var productTypes = await _productTypesService.GetByIdsAsync(
            products.Select(product => product.ProductTypeId).Distinct().ToArray(),
            cancellationToken);
        var productTypesById = productTypes.ToDictionary(productType => productType.Id);

        return products
            .Select(product => productTypesById.TryGetValue(product.ProductTypeId, out var productType)
                ? product with { ProductType = productType, ProductTypeName = productType.Name }
                : product)
            .ToArray();
    }

    private async Task<string?> ListRequestValidationMessageAsync(ListRequest request, CancellationToken cancellationToken)
    {
        var validation = await _listRequestValidator.ValidateAsync(request, cancellationToken);
        return validation.IsValid ? null : ValidationMessage(validation);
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
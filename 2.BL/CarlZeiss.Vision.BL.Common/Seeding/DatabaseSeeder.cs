using CarlZeiss.Vision.BL.Common.Helpers.Interface;
using CarlZeiss.Vision.DL.Repositories.Interface;
using CarlZeiss.Vision.DL.Seeding;
using CarlZeiss.Vision.DL.UnitOfWork;
using CarlZeiss.Vision.DM.Entities;
using Microsoft.Extensions.Logging;

namespace CarlZeiss.Vision.BL.Common.Seeding;

/// <summary>
/// Creates initial reference data, assessment users, and sample products.
/// </summary>
public sealed class DatabaseSeeder : IDatabaseSeeder
{
    private readonly IProductRepository _productRepository;
    private readonly IProductTypeRepository _productTypeRepository;
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<DatabaseSeeder> _logger;

    /// <summary>
    /// Initializes the seeder with the domain repositories and password hasher.
    /// </summary>
    public DatabaseSeeder(
        IProductRepository productRepository,
        IProductTypeRepository productTypeRepository,
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IUnitOfWork unitOfWork,
        ILogger<DatabaseSeeder> logger)
    {
        _productRepository = productRepository;
        _productTypeRepository = productTypeRepository;
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

#pragma warning disable CS0618
    /// <summary>
    /// Compatibility constructor for callers using the original password-hasher interface.
    /// </summary>
    public DatabaseSeeder(
        IProductRepository productRepository,
        IProductTypeRepository productTypeRepository,
        IUserRepository userRepository,
        Abstractions.IPasswordHasher passwordHasher,
        IUnitOfWork unitOfWork,
        ILogger<DatabaseSeeder> logger)
        : this(
            productRepository,
            productTypeRepository,
            userRepository,
            (CarlZeiss.Vision.BL.Common.Helpers.Interface.IPasswordHasher)passwordHasher,
            unitOfWork,
            logger)
    {
    }
#pragma warning restore CS0618

    /// <inheritdoc />
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedProductTypesAsync(cancellationToken);
        await SeedUsersAsync(cancellationToken);
        await SeedProductsAsync(cancellationToken);
    }

    private async Task SeedProductTypesAsync(CancellationToken cancellationToken)
    {
        if (await _productTypeRepository.ExistsAsync(_ => true, cancellationToken))
        {
            return;
        }

        var productTypes = new[]
        {
            _productTypeRepository.CreateProductType("Eyewear", "Prescription frames and related eyewear products."),
            _productTypeRepository.CreateProductType("Sunglasses", "Sun-protection eyewear."),
            _productTypeRepository.CreateProductType("Contact Lenses", "Contact lenses for daily or extended wear."),
            _productTypeRepository.CreateProductType("Ophthalmic Lenses", "Prescription ophthalmic lenses."),
            _productTypeRepository.CreateProductType("Accessories", "Cases, cleaning products, and other accessories.")
        };

        foreach (var productType in productTypes)
        {
            await _productTypeRepository.AddAsync(productType, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded product types.");
    }

    private async Task SeedUsersAsync(CancellationToken cancellationToken)
    {
        if (await _userRepository.ExistsAsync(_ => true, cancellationToken))
        {
            return;
        }

        const string assessmentPassword = "Password123!";
        var users = new[]
        {
            CreateSeedUser("admin", "Admin", assessmentPassword),
            CreateSeedUser("user", "User", assessmentPassword),
            CreateSeedUser("clinician", "User", assessmentPassword)
        };

        foreach (var user in users)
        {
            await _userRepository.AddAsync(user, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded assessment users.");
    }

    private async Task SeedProductsAsync(CancellationToken cancellationToken)
    {
        if (await _productRepository.ExistsAsync(_ => true, cancellationToken))
        {
            return;
        }

        var productTypes = await _productTypeRepository.GetAllAsync(cancellationToken);
        var typesByName = productTypes.ToDictionary(productType => productType.Name);
        var products = new[]
        {
            _productRepository.CreateProduct("ZEISS ClearView Single Vision", "Premium single-vision ophthalmic lenses.", 249.90m, typesByName["Ophthalmic Lenses"].Id, _productRepository.CreateInitialInventory(25)),
            _productRepository.CreateProduct("ZEISS DriveSafe Sunglasses", "Sunglasses optimised for driving comfort.", 189.90m, typesByName["Sunglasses"].Id, _productRepository.CreateInitialInventory(40)),
            _productRepository.CreateProduct("ZEISS Contact Lenses Daily 30", "Daily disposable contact lenses, pack of 30.", 59.90m, typesByName["Contact Lenses"].Id, _productRepository.CreateInitialInventory(120)),
            _productRepository.CreateProduct("ZEISS Eyewear Frame Classic", "Classic prescription eyewear frame.", 129.90m, typesByName["Eyewear"].Id, _productRepository.CreateInitialInventory(15)),
            _productRepository.CreateProduct("ZEISS Lens Cleaning Kit", "Cleaning spray and microfibre cloth kit.", 14.90m, typesByName["Accessories"].Id, _productRepository.CreateInitialInventory(200))
        };

        foreach (var product in products)
        {
            await _productRepository.AddAsync(product, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} sample products.", products.Length);
    }

    private User CreateSeedUser(string userName, string role, string password)
    {
        var salt = _passwordHasher.GenerateSalt();
        var hash = _passwordHasher.HashPassword(password, salt);
        return _userRepository.CreateUser(userName, role, hash, salt);
    }
}

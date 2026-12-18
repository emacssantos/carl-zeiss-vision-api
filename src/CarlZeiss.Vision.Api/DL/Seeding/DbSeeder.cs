using CarlZeiss.Vision.Api.BL.Abstractions;
using CarlZeiss.Vision.Api.DL.Context;
using CarlZeiss.Vision.Api.DM.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarlZeiss.Vision.Api.DL.Seeding;

/// <summary>
/// Seeds reference data, assessment users, and sample products.
/// </summary>
/// <remarks>
/// Seeding is idempotent: each section runs only when its table is empty. Product identifiers are left unset so the
/// SQL Server sequence allocates the six-digit values. User passwords are assessment-only values; even when users share
/// the same password, each row receives a distinct random salt and therefore a distinct hash.
/// </remarks>
public sealed class DbSeeder
{
    /// <summary>
    /// The EF Core context.
    /// </summary>
    private readonly AppDbContext _context;

    /// <summary>
    /// The password hasher used for seeded users.
    /// </summary>
    private readonly IPasswordHasher _passwordHasher;

    /// <summary>
    /// The logger.
    /// </summary>
    private readonly ILogger<DbSeeder> _logger;

    /// <summary>
    /// Initializes the seeder.
    /// </summary>
    /// <param name="context">The EF Core context.</param>
    /// <param name="passwordHasher">The password hasher.</param>
    /// <param name="logger">The logger.</param>
    public DbSeeder(AppDbContext context, IPasswordHasher passwordHasher, ILogger<DbSeeder> logger)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    /// <summary>
    /// Seeds product types, users, and sample products when their tables are empty.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedProductTypesAsync(cancellationToken);
        await SeedUsersAsync(cancellationToken);
        await SeedProductsAsync(cancellationToken);
    }

    /// <summary>
    /// Seeds the reference product types.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    private async Task SeedProductTypesAsync(CancellationToken cancellationToken)
    {
        if (await _context.ProductTypes.AnyAsync(cancellationToken))
        {
            return;
        }

        _context.ProductTypes.AddRange(
            ProductType.Create("Eyewear", "Prescription frames and related eyewear products."),
            ProductType.Create("Sunglasses", "Sun-protection eyewear."),
            ProductType.Create("Contact Lenses", "Contact lenses for daily or extended wear."),
            ProductType.Create("Ophthalmic Lenses", "Prescription ophthalmic lenses."),
            ProductType.Create("Accessories", "Cases, cleaning products, and other accessories."));
        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded product types.");
    }

    /// <summary>
    /// Seeds assessment users with distinct per-user salts.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <remarks>
    /// The shared assessment password is intentional for local testing only and must be changed in any real deployment.
    /// </remarks>
    private async Task SeedUsersAsync(CancellationToken cancellationToken)
    {
        if (await _context.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        const string assessmentPassword = "Password123!";
        _context.Users.AddRange(
            CreateSeedUser("admin", "Admin", assessmentPassword),
            CreateSeedUser("user", "User", assessmentPassword),
            CreateSeedUser("clinician", "User", assessmentPassword));
        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded assessment users.");
    }

    /// <summary>
    /// Seeds sample products and inventory when the products table is empty.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    private async Task SeedProductsAsync(CancellationToken cancellationToken)
    {
        if (await _context.Products.AnyAsync(cancellationToken))
        {
            return;
        }

        var types = await _context.ProductTypes.AsNoTracking().ToDictionaryAsync(type => type.Name, cancellationToken);
        var products = new List<Product>
        {
            Product.Create("ZEISS ClearView Single Vision", "Premium single-vision ophthalmic lenses.", 249.90m, types["Ophthalmic Lenses"].Id, 25),
            Product.Create("ZEISS DriveSafe Sunglasses", "Sunglasses optimised for driving comfort.", 189.90m, types["Sunglasses"].Id, 40),
            Product.Create("ZEISS Contact Lenses Daily 30", "Daily disposable contact lenses, pack of 30.", 59.90m, types["Contact Lenses"].Id, 120),
            Product.Create("ZEISS Eyewear Frame Classic", "Classic prescription eyewear frame.", 129.90m, types["Eyewear"].Id, 15),
            Product.Create("ZEISS Lens Cleaning Kit", "Cleaning spray and microfibre cloth kit.", 14.90m, types["Accessories"].Id, 200)
        };
        _context.Products.AddRange(products);
        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} sample products.", products.Count);
    }

    /// <summary>
    /// Creates a seeded user with a newly generated random salt.
    /// </summary>
    /// <param name="userName">The username.</param>
    /// <param name="role">The role.</param>
    /// <param name="password">The assessment password.</param>
    /// <returns>The seeded user.</returns>
    private User CreateSeedUser(string userName, string role, string password)
    {
        var salt = _passwordHasher.GenerateSalt();
        var hash = _passwordHasher.HashPassword(password, salt);
        return User.Create(userName, role, hash, salt);
    }
}
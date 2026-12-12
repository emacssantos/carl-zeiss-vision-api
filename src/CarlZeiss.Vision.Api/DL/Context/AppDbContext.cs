using CarlZeiss.Vision.Api.DM.Configurations;
using CarlZeiss.Vision.Api.DM.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CarlZeiss.Vision.Api.DL.Context;

/// <summary>
/// EF Core database context for the Carl Zeiss Vision API.
/// </summary>
/// <remarks>
/// The context exposes the agreed aggregates through typed sets. Business services do not consume this context
/// directly; they use repositories from the data layer instead.
/// </remarks>
public sealed class AppDbContext : DbContext
{
    /// <summary>
    /// Initializes the database context with EF Core options.
    /// </summary>
    /// <param name="options">The context options.</param>
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Gets or sets the products table.
    /// </summary>
    public DbSet<Product> Products => Set<Product>();

    /// <summary>
    /// Gets or sets the product types table.
    /// </summary>
    public DbSet<ProductType> ProductTypes => Set<ProductType>();

    /// <summary>
    /// Gets or sets the product inventory table.
    /// </summary>
    public DbSet<ProductInventory> ProductInventories => Set<ProductInventory>();

    /// <summary>
    /// Gets or sets the users table.
    /// </summary>
    public DbSet<User> Users => Set<User>();

    /// <summary>
    /// Configures sequences and applies all entity configurations in this assembly.
    /// </summary>
    /// <param name="modelBuilder">The model builder.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasProductIdSequence();
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}

/// <summary>
/// Creates an <see cref="AppDbContext"/> for EF Core design-time operations such as migrations.
/// </summary>
/// <remarks>
/// Design-time creation must not start the web host or attempt a runtime migration. The connection string is read
/// from the environment when available and otherwise uses the local Docker SQL Server default.
/// </remarks>
public sealed class AppDbContextDesignTimeFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    /// <summary>
    /// Creates a context using the local-development SQL Server connection string.
    /// </summary>
    /// <param name="args">Command-line arguments supplied by EF Core tools.</param>
    /// <returns>A configured database context.</returns>
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Server=localhost,1433;Database=CarlZeissVisionDb;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True";
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new AppDbContext(options);
    }
}
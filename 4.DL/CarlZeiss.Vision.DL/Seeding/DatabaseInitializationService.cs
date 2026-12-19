using CarlZeiss.Vision.DL;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CarlZeiss.Vision.DL.Seeding;

/// <summary>
/// Applies EF Core migrations and optional seeding when the host starts.
/// </summary>
/// <remarks>
/// Initialization runs in <see cref="IHostedService.StartAsync"/> so it completes before the host starts serving
/// requests. Putting this work in a hosted service also avoids awaiting database work in top-level Program
/// statements, which can deadlock when the host is created by <c>WebApplicationFactory</c> in integration tests.
/// </remarks>
public sealed class DatabaseInitializationService : IHostedService
{
    /// <summary>
    /// The service provider used to create a scope for the scoped database services.
    /// </summary>
    private readonly IServiceScopeFactory _scopeFactory;

    /// <summary>
    /// The application configuration.
    /// </summary>
    private readonly IConfiguration _configuration;

    /// <summary>
    /// The logger.
    /// </summary>
    private readonly ILogger<DatabaseInitializationService> _logger;

    /// <summary>
    /// Initializes the database initialization service.
    /// </summary>
    /// <param name="scopeFactory">The scope factory.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="logger">The logger.</param>
    public DatabaseInitializationService(IServiceScopeFactory scopeFactory, IConfiguration configuration, ILogger<DatabaseInitializationService> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_configuration.GetValue("DatabaseSettings:AutoMigrate", true))
        {
            _logger.LogInformation("Database auto-migration is disabled.");
            return;
        }

        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync(cancellationToken);
        _logger.LogInformation("Database migrations applied.");

        if (_configuration.GetValue("DatabaseSettings:AutoSeed", true))
        {
            var seeder = scope.ServiceProvider.GetRequiredService<IDatabaseSeeder>();
            await seeder.SeedAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
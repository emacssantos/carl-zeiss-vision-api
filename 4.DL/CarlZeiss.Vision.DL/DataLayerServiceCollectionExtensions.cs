using CarlZeiss.Vision.DL.Repositories.Impl;
using CarlZeiss.Vision.DL.Repositories.Interface;
using CarlZeiss.Vision.DL.Seeding;
using CarlZeiss.Vision.DL.UnitOfWork;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using EfUnitOfWork = CarlZeiss.Vision.DL.UnitOfWork.UnitOfWork;

namespace CarlZeiss.Vision.DL;

/// <summary>
/// Registers persistence and database-health-check services for the API host.
/// </summary>
public static class DataLayerServiceCollectionExtensions
{
    /// <summary>
    /// Adds EF Core persistence services and optional database initialization.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Application configuration.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddDataLayer(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");

        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IProductTypeRepository, ProductTypeRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddHealthChecks().AddCheck<AppDbHealthCheck>("database");

        if (configuration.GetValue("DatabaseSettings:AutoMigrate", true))
        {
            services.AddHostedService<DatabaseInitializationService>();
        }

        return services;
    }
}

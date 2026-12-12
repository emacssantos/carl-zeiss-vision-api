using CarlZeiss.Vision.Api.DL.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CarlZeiss.Vision.Api.Common.Observability;

/// <summary>
/// Checks that the application database can be reached.
/// </summary>
/// <remarks>
/// The check uses <c>Database.CanConnectAsync</c> so it validates connectivity without running a
/// domain query. It is exposed through the `/health` endpoint for Docker and load-balancer probes.
/// </remarks>
public sealed class AppDbHealthCheck : IHealthCheck
{
    /// <summary>
    /// The database context used only for the connectivity check.
    /// </summary>
    private readonly AppDbContext _context;

    /// <summary>
    /// Initializes the health check.
    /// </summary>
    /// <param name="context">The EF Core context.</param>
    public AppDbHealthCheck(AppDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await _context.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? HealthCheckResult.Healthy("Database is reachable.")
                : HealthCheckResult.Unhealthy("Database is not reachable.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database health check failed.", ex);
        }
    }
}
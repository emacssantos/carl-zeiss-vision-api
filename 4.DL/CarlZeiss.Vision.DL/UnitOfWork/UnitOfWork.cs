using CarlZeiss.Vision.DL;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CarlZeiss.Vision.DL.UnitOfWork;

/// <summary>
/// Commits changes through the scoped EF Core context.
/// </summary>
/// <remarks>
/// Repositories and the unit of work share one scoped <see cref="AppDbContext"/> per request.
/// </remarks>
public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    /// <summary>
    /// Initializes the unit of work.
    /// </summary>
    /// <param name="context">The scoped EF Core context.</param>
    public UnitOfWork(AppDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return SaveChangesWithPersistenceErrorsAsync(cancellationToken);
    }

    private async Task<int> SaveChangesWithPersistenceErrorsAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new PersistenceConcurrencyException(ex);
        }
        catch (DbUpdateException ex) when (IsActiveProductNameConflict(ex))
        {
            throw new DuplicateProductNameException(ex);
        }
    }

    private static bool IsActiveProductNameConflict(DbUpdateException exception)
    {
        return exception.InnerException is SqlException { Number: 2601 or 2627 } sqlException
            && sqlException.Message.Contains("UX_Products_Active_Name", StringComparison.Ordinal);
    }
}

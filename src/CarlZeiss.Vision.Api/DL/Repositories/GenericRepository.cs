using System.Linq.Expressions;
using CarlZeiss.Vision.Api.DL.Context;
using Microsoft.EntityFrameworkCore;

namespace CarlZeiss.Vision.Api.DL.Repositories;

/// <summary>
/// Defines common persistence operations for an entity type.
/// </summary>
/// <typeparam name="T">The entity type handled by the repository.</typeparam>
/// <remarks>
/// Business services depend on this abstraction instead of EF Core types such as <see cref="DbSet{TEntity}"/>.
/// </remarks>
public interface IRepository<T>
    where T : class
{
    /// <summary>
    /// Gets an entity by its primary key.
    /// </summary>
    /// <param name="id">The primary-key value.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The entity, or <see langword="null"/> when it was not found.</returns>
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all entities without change tracking.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>All entities.</returns>
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds the first entity matching a predicate without change tracking.
    /// </summary>
    /// <param name="predicate">The predicate used to select the entity.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The matching entity, or <see langword="null"/> when none matches.</returns>
    Task<T?> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Determines whether any entity matches a predicate.
    /// </summary>
    /// <param name="predicate">The predicate to evaluate.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns><see langword="true"/> when a match exists; otherwise <see langword="false"/>.</returns>
    Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new entity to the context.
    /// </summary>
    /// <param name="entity">The entity to add.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The tracked entity.</returns>
    Task<T> AddAsync(T entity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks an entity as updated.
    /// </summary>
    /// <param name="entity">The entity to update.</param>
    void Update(T entity);

    /// <summary>
    /// Marks an entity for deletion.
    /// </summary>
    /// <param name="entity">The entity to remove.</param>
    void Remove(T entity);
}

/// <summary>
/// Provides the default EF Core implementation of <see cref="IRepository{T}"/>.
/// </summary>
/// <typeparam name="T">The entity type handled by the repository.</typeparam>
/// <remarks>
/// Derived repositories should add only domain-specific queries and reuse these common operations.
/// </remarks>
public class Repository<T> : IRepository<T>
    where T : class
{
    /// <summary>
    /// Initializes the repository with a database context.
    /// </summary>
    /// <param name="context">The EF Core context shared by the current unit of work.</param>
    protected Repository(AppDbContext context)
    {
        Context = context;
        DbSet = context.Set<T>();
    }

    /// <summary>
    /// Gets the EF Core context used by this repository.
    /// </summary>
    protected AppDbContext Context { get; }

    /// <summary>
    /// Gets the EF Core set for the entity type.
    /// </summary>
    protected DbSet<T> DbSet { get; }

    /// <inheritdoc />
    public virtual async Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbSet.FindAsync(new object[] { id }, cancellationToken);
    }

    /// <inheritdoc />
    public virtual async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking().ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public virtual async Task<T?> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking().FirstOrDefaultAsync(predicate, cancellationToken);
    }

    /// <inheritdoc />
    public virtual async Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking().AnyAsync(predicate, cancellationToken);
    }

    /// <inheritdoc />
    public virtual async Task<T> AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        var entry = await DbSet.AddAsync(entity, cancellationToken);
        return entry.Entity;
    }

    /// <inheritdoc />
    public virtual void Update(T entity)
    {
        DbSet.Update(entity);
    }

    /// <inheritdoc />
    public virtual void Remove(T entity)
    {
        DbSet.Remove(entity);
    }
}

/// <summary>
/// Defines a unit of work that commits changes made by repositories in one operation.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Saves all pending changes.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The number of state entries written to the database.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Implements <see cref="IUnitOfWork"/> using the scoped EF Core context.
/// </summary>
/// <remarks>
/// Repositories and the unit of work must share the same scoped <see cref="AppDbContext"/> instance within a request.
/// </remarks>
public sealed class UnitOfWork : IUnitOfWork
{
    /// <summary>
    /// The EF Core context.
    /// </summary>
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
        return _context.SaveChangesAsync(cancellationToken);
    }
}
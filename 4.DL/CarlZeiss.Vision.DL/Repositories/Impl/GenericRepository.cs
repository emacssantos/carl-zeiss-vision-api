using System.Linq.Expressions;
using CarlZeiss.Vision.DL;
using CarlZeiss.Vision.DL.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace CarlZeiss.Vision.DL.Repositories.Impl;

/// <summary>
/// Provides the default EF Core implementation of <see cref="IGenericRepository{T}"/>.
/// </summary>
/// <typeparam name="T">The entity type handled by the repository.</typeparam>
/// <remarks>
/// Feature-specific repositories add queries and reuse these common operations.
/// </remarks>
public class GenericRepository<T> : IGenericRepository<T>
    where T : class
{
    /// <summary>
    /// Initializes the repository with a database context.
    /// </summary>
    /// <param name="context">The EF Core context shared by the current unit of work.</param>
    protected GenericRepository(AppDbContext context)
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

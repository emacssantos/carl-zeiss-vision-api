using CarlZeiss.Vision.DL;
using CarlZeiss.Vision.DL.Repositories.Interface;
using CarlZeiss.Vision.DM.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarlZeiss.Vision.DL.Repositories.Impl;

/// <summary>
/// Implements product-type queries using EF Core.
/// </summary>
public sealed class ProductTypeRepository : GenericRepository<ProductType>, IProductTypeRepository
{
    /// <summary>
    /// Initializes the product-type repository.
    /// </summary>
    /// <param name="context">The scoped EF Core context.</param>
    public ProductTypeRepository(AppDbContext context)
        : base(context)
    {
    }

    /// <inheritdoc />
    public ProductType CreateProductType(string name, string? description)
    {
        return new ProductType
        {
            Name = name.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim()
        };
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProductType>> GetAllOrderedAsync(
        int pageIndex,
        int pageSize,
        int[]? ids,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsNoTracking();
        if (ids is { Length: > 0 })
        {
            query = query.Where(type => ids.Contains(type.Id));
        }

        return await query
            .OrderBy(type => type.Name)
            .Skip(checked(pageIndex * pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }
}

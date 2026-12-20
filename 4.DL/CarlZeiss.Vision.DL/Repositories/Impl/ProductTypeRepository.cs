using CarlZeiss.Vision.DL;
using CarlZeiss.Vision.DL.Repositories.Criteria;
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
    public async Task<IReadOnlyList<ProductType>> FindByCriteriaAsync(
        ProductTypeCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        var query = DbSet.AsNoTracking();
        if (criteria.Id.HasValue)
        {
            query = query.Where(type => type.Id == criteria.Id.Value);
        }

        if (criteria.Ids is { Length: > 0 })
        {
            query = query.Where(type => criteria.Ids.Contains(type.Id));
        }

        if (criteria.Name is not null)
        {
            query = query.Where(type => type.Name == criteria.Name);
        }

        if (criteria.NameContains is not null)
        {
            query = query.Where(type => type.Name.Contains(criteria.NameContains));
        }

        if (criteria.Description is not null)
        {
            query = query.Where(type => type.Description == criteria.Description);
        }

        return await query
            .OrderBy(type => type.Name)
            .Skip(checked(criteria.PageIndex * criteria.PageSize))
            .Take(criteria.PageSize)
            .ToListAsync(cancellationToken);
    }
}

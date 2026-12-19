namespace CarlZeiss.Vision.DL.UnitOfWork;

/// <summary>
/// Commits pending changes made by repositories during one operation.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

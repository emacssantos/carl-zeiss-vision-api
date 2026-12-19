namespace CarlZeiss.Vision.DL.Seeding;

/// <summary>
/// Defines the seeding operation invoked after database migrations complete.
/// </summary>
public interface IDatabaseSeeder
{
    Task SeedAsync(CancellationToken cancellationToken = default);
}

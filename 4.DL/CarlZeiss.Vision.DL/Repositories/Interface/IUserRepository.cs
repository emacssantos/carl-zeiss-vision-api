using CarlZeiss.Vision.DM.Entities;

namespace CarlZeiss.Vision.DL.Repositories.Interface;

/// <summary>
/// Defines user persistence operations.
/// </summary>
public interface IUserRepository : IGenericRepository<User>
{
    User CreateUser(string userName, string role, string passwordHash, string salt);
    void Deactivate(User user);
    Task<User?> GetByUserNameAsync(string userName, CancellationToken cancellationToken = default);
}

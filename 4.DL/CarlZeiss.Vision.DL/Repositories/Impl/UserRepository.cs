using CarlZeiss.Vision.DL;
using CarlZeiss.Vision.DL.Repositories.Interface;
using CarlZeiss.Vision.DM.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarlZeiss.Vision.DL.Repositories.Impl;

/// <summary>
/// Implements user-specific queries using EF Core.
/// </summary>
public sealed class UserRepository : GenericRepository<User>, IUserRepository
{
    /// <summary>
    /// Initializes the user repository.
    /// </summary>
    /// <param name="context">The scoped EF Core context.</param>
    public UserRepository(AppDbContext context)
        : base(context)
    {
    }

    /// <inheritdoc />
    public User CreateUser(string userName, string role, string passwordHash, string salt)
    {
        return new User
        {
            UserName = userName.Trim(),
            Role = string.IsNullOrWhiteSpace(role) ? "User" : role.Trim(),
            PasswordHash = passwordHash,
            Salt = salt,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
    }

    /// <inheritdoc />
    public void Deactivate(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        user.IsActive = false;
        user.UpdatedAt = DateTime.UtcNow;
    }

    /// <inheritdoc />
    public async Task<User?> GetByUserNameAsync(string userName, CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking().FirstOrDefaultAsync(user => user.UserName == userName, cancellationToken);
    }
}

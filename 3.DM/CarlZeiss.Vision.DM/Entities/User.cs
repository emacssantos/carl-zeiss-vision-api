namespace CarlZeiss.Vision.DM.Entities;

/// <summary>
/// Represents an application user.
/// </summary>
/// <remarks>
/// Passwords are stored as derived hashes alongside per-user salts. The global pepper is configured by the application.
/// </remarks>
public class User
{
    /// <summary>
    /// Gets the unique user identifier.
    /// </summary>
    public int Id { get; private set; }

    /// <summary>
    /// Gets the login username. Usernames are unique.
    /// </summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>
    /// Gets the application role used for JWT claims and authorization checks.
    /// </summary>
    public string Role { get; set; } = "User";

    /// <summary>
    /// Gets the PBKDF2 password hash encoded as Base64.
    /// </summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>
    /// Gets the random per-user salt encoded as Base64.
    /// </summary>
    /// <remarks>
    /// The global pepper from configuration is not stored in the database and must not be confused with this value.
    /// </remarks>
    public string Salt { get; set; } = string.Empty;

    /// <summary>
    /// Gets a value indicating whether the user can still authenticate.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Gets the creation timestamp in UTC.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets the last update timestamp in UTC, if applicable.
    /// </summary>
    public DateTime? UpdatedAt { get; set; }
}

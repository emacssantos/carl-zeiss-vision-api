namespace CarlZeiss.Vision.Api.BL.Abstractions;

/// <summary>
/// Indicates that an active product already uses the requested name.
/// </summary>
public sealed class DuplicateProductNameException : Exception
{
    /// <summary>Initializes the exception with the persistence error that caused the conflict.</summary>
    /// <param name="innerException">The provider-specific error.</param>
    public DuplicateProductNameException(Exception innerException)
        : base("An active product already uses this name.", innerException)
    {
    }
}

/// <summary>
/// Indicates that persisted data changed since it was read.
/// </summary>
public sealed class PersistenceConcurrencyException : Exception
{
    /// <summary>Initializes the exception with the persistence error that caused the conflict.</summary>
    /// <param name="innerException">The provider-specific error.</param>
    public PersistenceConcurrencyException(Exception innerException)
        : base("The resource was changed by another request.", innerException)
    {
    }
}

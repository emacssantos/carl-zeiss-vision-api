namespace CarlZeiss.Vision.BL.Contracts.Requests;

/// <summary>
/// Defines a request that may carry a caller-supplied correlation identifier.
/// </summary>
public interface IRequestBase
{
    /// <summary>
    /// Gets the optional caller-supplied request identifier.
    /// </summary>
    string? RequestId { get; init; }
}

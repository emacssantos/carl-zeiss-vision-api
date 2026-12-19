namespace CarlZeiss.Vision.BL.Contracts.Requests;

/// <summary>
/// Defines common pagination and identifier filtering for list requests.
/// </summary>
public interface IListRequest : IRequestBase
{
    /// <summary>
    /// Gets the zero-based page index.
    /// </summary>
    int PageIndex { get; init; }

    /// <summary>
    /// Gets the requested page size.
    /// </summary>
    int PageSize { get; init; }

    /// <summary>
    /// Gets the optional entity identifiers to include.
    /// </summary>
    int[]? Ids { get; init; }
}

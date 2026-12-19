using CarlZeiss.Vision.BL.Contracts.Entities;

namespace CarlZeiss.Vision.BL.Contracts.Responses;

/// <summary>
/// Represents a product type returned by the API.
/// </summary>
public sealed record ProductTypeResponse(int Id, string Name, string? Description)
    : ProductTypeContract(Id, Name, Description);

namespace CarlZeiss.Vision.BL.Contracts.Entities;

/// <summary>
/// Represents product-type data shared with API consumers.
/// </summary>
/// <param name="Id">The product type identifier.</param>
/// <param name="Name">The product type name.</param>
/// <param name="Description">The optional product type description.</param>
public abstract record ProductTypeContract(int Id, string Name, string? Description) : IContractEntity, IResponseContract;

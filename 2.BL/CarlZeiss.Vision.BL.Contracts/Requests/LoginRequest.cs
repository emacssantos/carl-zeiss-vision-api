namespace CarlZeiss.Vision.BL.Contracts.Requests;

/// <summary>
/// Represents an HTTP login request.
/// </summary>
/// <param name="UserName">The username.</param>
/// <param name="Password">The plain-text password sent only over the login request.</param>
public sealed record LoginRequest(string UserName, string Password) : IRequestBase
{
    /// <inheritdoc />
    public string? RequestId { get; init; }
}

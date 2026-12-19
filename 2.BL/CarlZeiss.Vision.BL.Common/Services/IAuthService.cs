namespace CarlZeiss.Vision.BL.Common.Services;

/// <summary>
/// Compatibility interface for callers using the original service namespace.
/// </summary>
[Obsolete("Use CarlZeiss.Vision.BL.Common.Services.Interface.IAuthService instead.")]
public interface IAuthService : Interface.IAuthService
{
}

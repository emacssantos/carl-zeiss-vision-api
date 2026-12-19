using CarlZeiss.Vision.BL.Contracts.Requests;

namespace CarlZeiss.Vision.Api.Controllers;

internal static class RequestMappingExtensions
{
    public static ListRequest ToServiceListRequest(this IListRequest request) =>
        new()
        {
            RequestId = request.RequestId,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            Ids = request.Ids
        };
}

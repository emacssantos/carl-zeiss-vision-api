using CarlZeiss.Vision.BL.Contracts.Requests;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CarlZeiss.Vision.Api.Middleware;

/// <summary>
/// Selects the request identifier from the request model or, for bodyless requests, the X-Request-Id header.
/// </summary>
public sealed class RequestIdValidationFilter : IAsyncActionFilter
{
    /// <inheritdoc />
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var bodyRequestId = context.ActionArguments
            .Where(argument => IsBodyBoundParameter(context, argument.Key))
            .Select(argument => argument.Value)
            .OfType<IRequestBase>()
            .Select(request => request.RequestId)
            .FirstOrDefault(requestId => !string.IsNullOrWhiteSpace(requestId));
        var hasBody = context.ActionArguments.Any(argument => IsBodyBoundParameter(context, argument.Key));
        var requestId = hasBody
            ? bodyRequestId
            : context.ActionArguments.Values
                .OfType<IRequestBase>()
                .Select(request => request.RequestId)
                .FirstOrDefault(id => !string.IsNullOrWhiteSpace(id))
                ?? context.HttpContext.Request.Headers["X-Request-Id"].FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(requestId))
        {
            context.HttpContext.TraceIdentifier = requestId;
        }

        await next();
    }

    private static bool IsBodyBoundParameter(ActionExecutingContext context, string parameterName)
    {
        var parameter = context.ActionDescriptor.Parameters
            .FirstOrDefault(candidate => string.Equals(candidate.Name, parameterName, StringComparison.Ordinal));
        return parameter?.BindingInfo?.BindingSource?.CanAcceptDataFrom(BindingSource.Body) == true;
    }
}

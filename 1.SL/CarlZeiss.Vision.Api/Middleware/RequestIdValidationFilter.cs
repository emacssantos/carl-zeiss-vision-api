using CarlZeiss.Vision.BL.Common.Errors;
using CarlZeiss.Vision.BL.Contracts.Requests;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CarlZeiss.Vision.Api.Middleware;

/// <summary>
/// Rejects conflicting request identifiers supplied in a body and the X-Request-Id header.
/// </summary>
public sealed class RequestIdValidationFilter : IAsyncActionFilter
{
    /// <inheritdoc />
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!HttpMethods.IsGet(context.HttpContext.Request.Method))
        {
            var modelRequestId = context.ActionArguments
                .Where(argument => IsBodyBoundParameter(context, argument.Key))
                .Select(argument => argument.Value)
                .OfType<IRequestBase>()
                .Select(request => request.RequestId)
                .FirstOrDefault(requestId => !string.IsNullOrWhiteSpace(requestId));
            var headerRequestId = context.HttpContext.Request.Headers["X-Request-Id"].FirstOrDefault();

            if (!string.IsNullOrWhiteSpace(modelRequestId)
                && !string.IsNullOrWhiteSpace(headerRequestId)
                && !string.Equals(modelRequestId, headerRequestId, StringComparison.Ordinal))
            {
                context.Result = ApiProblem.ToActionResult(
                    ErrorCodes.ValidationFailed,
                    "The request ID in X-Request-Id must match the request model.");
                return;
            }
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

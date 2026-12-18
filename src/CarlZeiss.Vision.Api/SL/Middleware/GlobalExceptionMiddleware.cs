using System.Text.Json;
using CarlZeiss.Vision.Api.BL.Abstractions;
using CarlZeiss.Vision.Api.Common.Errors;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace CarlZeiss.Vision.Api.SL.Middleware;

/// <summary>
/// Creates consistent RFC 7807 <see cref="ProblemDetails"/> responses from application errors.
/// </summary>
public static class ApiProblem
{
    /// <summary>
    /// Creates a problem-details payload for an error code and message.
    /// </summary>
    /// <param name="errorCode">The stable application error code.</param>
    /// <param name="detail">The human-readable detail.</param>
    /// <returns>The HTTP status code and problem-details instance.</returns>
    public static (int StatusCode, ProblemDetails Problem) Create(ErrorCodes errorCode, string detail)
    {
        var statusCode = errorCode.ToHttpStatusCode();
        var problem = new ProblemDetails
        {
            Title = errorCode.ToString(),
            Detail = detail,
            Status = statusCode
        };
        problem.Extensions["code"] = (int)errorCode;
        problem.Extensions["errorCode"] = errorCode.ToString();
        return (statusCode, problem);
    }

    /// <summary>
    /// Converts a failed business result into an <see cref="ObjectResult"/> containing problem details.
    /// </summary>
    /// <param name="errorCode">The stable application error code.</param>
    /// <param name="detail">The human-readable detail.</param>
    /// <returns>An action result with the mapped HTTP status code.</returns>
    public static IActionResult ToActionResult(ErrorCodes errorCode, string detail)
    {
        var (statusCode, problem) = Create(errorCode, detail);
        return new ObjectResult(problem) { StatusCode = statusCode };
    }

    /// <summary>
    /// Executes a successful result callback or converts a failure result to problem details.
    /// </summary>
    /// <typeparam name="T">The successful result type.</typeparam>
    /// <param name="result">The business result.</param>
    /// <param name="onSuccess">The callback used when the result succeeded.</param>
    /// <returns>The callback result or a problem-details result.</returns>
    public static IActionResult Execute<T>(Result<T> result, Func<T, IActionResult> onSuccess)
    {
        return result.IsSuccess
            ? onSuccess(result.Value!)
            : ToActionResult(result.ErrorCode, result.ErrorMessage ?? "An error occurred.");
    }
}

/// <summary>
/// Handles unexpected exceptions centrally and returns sanitized problem-details responses.
/// </summary>
/// <remarks>
/// Expected business failures should already be represented by <see cref="Result{T}"/> in the business layer and
/// should not normally reach this middleware. This middleware is the safety net for concurrency, validation, and
/// infrastructure failures.
/// </remarks>
public sealed class GlobalExceptionMiddleware
{
    /// <summary>
    /// The next middleware in the pipeline.
    /// </summary>
    private readonly RequestDelegate _next;

    /// <summary>
    /// The logger.
    /// </summary>
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    /// <summary>
    /// Initializes the middleware.
    /// </summary>
    /// <param name="next">The next middleware.</param>
    /// <param name="logger">The logger.</param>
    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    /// <summary>
    /// Invokes the next middleware and translates known exceptions into problem details.
    /// </summary>
    /// <param name="context">The current HTTP context.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (PersistenceConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict while handling {Method} {Path}.", context.Request.Method, context.Request.Path);
            await WriteProblemAsync(context, ErrorCodes.ConcurrencyConflict, "The resource was changed by another request. Reload and try again.");
        }
        catch (ValidationException ex)
        {
            var detail = string.Join("; ", ex.Errors.Select(error => error.ErrorMessage));
            await WriteProblemAsync(context, ErrorCodes.ValidationFailed, detail);
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Unauthorized access attempt for {Path}.", context.Request.Path);
            await WriteProblemAsync(context, ErrorCodes.InvalidCredentials, "Authentication is required or the credentials are invalid.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception while handling {Method} {Path}.", context.Request.Method, context.Request.Path);
            await WriteProblemAsync(context, ErrorCodes.InternalServerError, "An unexpected error occurred.");
        }
    }

    /// <summary>
    /// Writes a problem-details response if the response has not started.
    /// </summary>
    /// <param name="context">The HTTP context.</param>
    /// <param name="errorCode">The application error code.</param>
    /// <param name="detail">The human-readable detail.</param>
    /// <returns>A task representing the asynchronous write.</returns>
    private static async Task WriteProblemAsync(HttpContext context, ErrorCodes errorCode, string detail)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        var (statusCode, problem) = ApiProblem.Create(errorCode, detail);
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, options));
    }
}
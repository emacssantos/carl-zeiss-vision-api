namespace CarlZeiss.Vision.Api.Common.Errors;

/// <summary>
/// Defines stable application error codes returned across service boundaries.
/// </summary>
/// <remarks>
/// Codes are grouped by intended HTTP category: 1000-series client/business errors, 2000-series not-found errors,
/// 3000-series conflicts, and 9999 for unexpected internal failures. Clients should rely on the code/title rather than
/// parsing free-text messages.
/// </remarks>
public enum ErrorCodes
{
    /// <summary>Indicates that no error occurred.</summary>
    None = 0,

    /// <summary>Indicates that request validation failed.</summary>
    ValidationFailed = 1000,

    /// <summary>Indicates that the supplied credentials are invalid.</summary>
    InvalidCredentials = 1001,

    /// <summary>Indicates that the requested product does not exist or is inactive.</summary>
    ProductNotFound = 1002,

    /// <summary>Indicates that a stock decrement exceeds the available quantity.</summary>
    StockInsufficient = 1003,

    /// <summary>Indicates that a product with the same unique name already exists.</summary>
    ProductAlreadyExists = 1004,

    /// <summary>Indicates that the referenced product type does not exist.</summary>
    ProductTypeNotFound = 1005,

    /// <summary>Indicates that a stock quantity is invalid for the requested operation.</summary>
    InvalidStockQuantity = 1006,

    /// <summary>Indicates that a generic resource was not found.</summary>
    ResourceNotFound = 2000,

    /// <summary>Indicates that optimistic-concurrency or uniqueness state changed before saving.</summary>
    ConcurrencyConflict = 3000,

    /// <summary>Indicates an unexpected internal server failure.</summary>
    InternalServerError = 9999
}

/// <summary>
/// Maps application error codes to HTTP status codes.
/// </summary>
public static class ErrorCodeExtensions
{
    /// <summary>
    /// Gets the HTTP status code appropriate for an error code.
    /// </summary>
    /// <param name="errorCode">The application error code.</param>
    /// <returns>The HTTP status code.</returns>
    public static int ToHttpStatusCode(this ErrorCodes errorCode)
    {
        return errorCode switch
        {
            ErrorCodes.None => 200,
            ErrorCodes.ProductNotFound or ErrorCodes.ProductTypeNotFound or ErrorCodes.ResourceNotFound => 404,
            ErrorCodes.ConcurrencyConflict or ErrorCodes.ProductAlreadyExists => 409,
            ErrorCodes.InvalidCredentials => 401,
            ErrorCodes.InternalServerError => 500,
            _ => 400
        };
    }
}

/// <summary>
/// Represents the outcome of an operation that can fail with a known <see cref="ErrorCodes"/> value.
/// </summary>
/// <typeparam name="T">The successful result type.</typeparam>
/// <remarks>
/// Services use this type for expected business failures instead of throwing exceptions. Unexpected failures still
/// bubble up to middleware so they are logged centrally.
/// </remarks>
public sealed class Result<T>
{
    /// <summary>
    /// Gets a value indicating whether the operation succeeded.
    /// </summary>
    public bool IsSuccess { get; }

    /// <summary>
    /// Gets the successful value, when <see cref="IsSuccess"/> is <see langword="true"/>.
    /// </summary>
    public T? Value { get; }

    /// <summary>
    /// Gets the error code when the operation failed.
    /// </summary>
    public ErrorCodes ErrorCode { get; }

    /// <summary>
    /// Gets the human-readable error message when the operation failed.
    /// </summary>
    public string? ErrorMessage { get; }

    /// <summary>
    /// Initializes a result instance.
    /// </summary>
    /// <param name="value">The successful value.</param>
    /// <param name="isSuccess">Whether the operation succeeded.</param>
    /// <param name="errorCode">The error code.</param>
    /// <param name="errorMessage">The error message.</param>
    private Result(T? value, bool isSuccess, ErrorCodes errorCode, string? errorMessage)
    {
        Value = value;
        IsSuccess = isSuccess;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
    }

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    /// <param name="value">The successful value.</param>
    /// <returns>A successful result.</returns>
    public static Result<T> Success(T value)
    {
        return new Result<T>(value, true, ErrorCodes.None, null);
    }

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    /// <param name="errorCode">The stable application error code.</param>
    /// <param name="errorMessage">A human-readable explanation.</param>
    /// <returns>A failed result.</returns>
    public static Result<T> Failure(ErrorCodes errorCode, string errorMessage)
    {
        return new Result<T>(default, false, errorCode, errorMessage);
    }
}
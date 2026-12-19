using CarlZeiss.Vision.BL.Contracts.Requests;
using FluentValidation;

namespace CarlZeiss.Vision.BL.Validations.Validators;

internal static class RequestValidationRules
{
    public static void AddRequestIdRule<TRequest>(this AbstractValidator<TRequest> validator)
        where TRequest : IRequestBase
    {
        validator.RuleFor(request => request.RequestId)
            .Must(requestId => requestId is null || !string.IsNullOrWhiteSpace(requestId))
            .WithMessage("Request ID cannot be empty when provided.");
    }

    public static void AddListRequestRules<TRequest>(this AbstractValidator<TRequest> validator)
        where TRequest : IListRequest
    {
        validator.RuleFor(request => request.PageIndex)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Page index must be zero or greater.")
            .Must((request, pageIndex) => (long)pageIndex * request.PageSize <= int.MaxValue)
            .WithMessage("Page index is too large for the requested page size.");
        validator.RuleFor(request => request.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("Page size must be between 1 and 100.");
        validator.RuleForEach(request => request.Ids)
            .GreaterThan(0)
            .WithMessage("Filtered identifiers must be greater than zero.");
    }
}

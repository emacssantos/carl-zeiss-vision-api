using System.Collections;
using CarlZeiss.Vision.BL.Common.Errors;
using CarlZeiss.Vision.BL.Contracts.Entities;
using CarlZeiss.Vision.BL.Contracts.Requests;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CarlZeiss.Vision.Api.Middleware;

/// <summary>
/// Validates request contracts before controller execution and response contracts after mapping.
/// </summary>
public sealed class ContractValidationFilter(IServiceProvider services) : IAsyncActionFilter
{
    /// <inheritdoc />
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var request in context.ActionArguments.Values.OfType<IRequestBase>())
        {
            var validation = await ValidateAsync(request, context.HttpContext.RequestAborted);
            if (!validation.IsValid)
            {
                context.Result = ApiProblem.ToActionResult(
                    ErrorCodes.ValidationFailed,
                    string.Join("; ", validation.Errors.Select(error => error.ErrorMessage)));
                return;
            }
        }

        var executed = await next();
        if (executed.Exception is null && executed.Result is ObjectResult objectResult)
        {
            foreach (var contract in GetContracts(objectResult.Value))
            {
                var validation = await ValidateAsync(contract, context.HttpContext.RequestAborted);
                if (!validation.IsValid)
                {
                    var message = string.Join("; ", validation.Errors.Select(error => error.ErrorMessage));
                    throw new InvalidOperationException(
                        $"Response contract {contract.GetType().Name} is invalid: {message}");
                }
            }
        }
    }

    private async Task<ValidationResult> ValidateAsync(object contract, CancellationToken cancellationToken)
    {
        var validatorType = FindValidatorType(contract.GetType());
        var validator = services.GetService(validatorType) as IValidator
            ?? throw new InvalidOperationException($"No validator is registered for contract {contract.GetType().Name}.");
        var contractType = validatorType.GetGenericArguments()[0];
        var validationContextType = typeof(ValidationContext<>).MakeGenericType(contractType);
        var validationContext = (IValidationContext?)Activator.CreateInstance(validationContextType, contract)
            ?? throw new InvalidOperationException($"Could not create a validation context for {contract.GetType().Name}.");

        return await validator.ValidateAsync(validationContext, cancellationToken);
    }

    private Type FindValidatorType(Type contractType)
    {
        for (var candidate = contractType; candidate is not null && candidate != typeof(object); candidate = candidate.BaseType)
        {
            var validatorType = typeof(IValidator<>).MakeGenericType(candidate);
            if (services.GetService(validatorType) is IValidator)
            {
                return validatorType;
            }
        }

        throw new InvalidOperationException($"No validator type exists for contract {contractType.Name}.");
    }

    private static IEnumerable<IResponseContract> GetContracts(object? value)
    {
        if (value is IResponseContract contract)
        {
            yield return contract;
            yield break;
        }

        if (value is not IEnumerable items || value is string)
        {
            yield break;
        }

        foreach (var item in items)
        {
            if (item is IResponseContract itemContract)
            {
                yield return itemContract;
            }
        }
    }
}

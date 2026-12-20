using CarlZeiss.Vision.Api.Middleware;
using CarlZeiss.Vision.BL.Contracts.Requests;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;

namespace CarlZeiss.Vision.TL.UnitTests.Controllers;

public sealed class RequestIdValidationFilterTests
{
    [Fact]
    public async Task OnActionExecutionAsync_UsesBodyIdWhenHeaderIsAlsoPresent()
    {
        var context = CreateContext(
            HttpMethods.Post,
            new Dictionary<string, object?> { ["request"] = new LoginRequest("user", "password") { RequestId = "body-id" } },
            headerRequestId: "header-id");
        var nextInvoked = false;
        var filter = new RequestIdValidationFilter();

        await filter.OnActionExecutionAsync(context, () =>
        {
            nextInvoked = true;
            return Task.FromResult(CreateExecutedContext(context));
        });

        nextInvoked.Should().BeTrue();
        context.Result.Should().BeNull();
        context.HttpContext.TraceIdentifier.Should().Be("body-id");
    }

    [Fact]
    public async Task OnActionExecutionAsync_IgnoresHeaderWhenBodyHasNoRequestId()
    {
        var context = CreateContext(
            HttpMethods.Post,
            new Dictionary<string, object?> { ["request"] = new LoginRequest("user", "password") },
            headerRequestId: "header-id");
        var originalTraceIdentifier = context.HttpContext.TraceIdentifier;
        var nextInvoked = false;
        var filter = new RequestIdValidationFilter();

        await filter.OnActionExecutionAsync(context, () =>
        {
            nextInvoked = true;
            return Task.FromResult(CreateExecutedContext(context));
        });

        nextInvoked.Should().BeTrue();
        context.Result.Should().BeNull();
        context.HttpContext.TraceIdentifier.Should().Be(originalTraceIdentifier);
    }

    [Fact]
    public async Task OnActionExecutionAsync_UsesHeaderForBodylessRequest()
    {
        var context = CreateContext(
            HttpMethods.Post,
            new Dictionary<string, object?> { ["request"] = new ListRequest() },
            headerRequestId: "header-id",
            bindingSource: BindingSource.Query);
        var nextInvoked = false;
        var filter = new RequestIdValidationFilter();

        await filter.OnActionExecutionAsync(context, () =>
        {
            nextInvoked = true;
            return Task.FromResult(CreateExecutedContext(context));
        });

        nextInvoked.Should().BeTrue();
        context.Result.Should().BeNull();
        context.HttpContext.TraceIdentifier.Should().Be("header-id");
    }

    private static ActionExecutingContext CreateContext(
        string method,
        IDictionary<string, object?> arguments,
        string headerRequestId,
        BindingSource? bindingSource = null)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Method = method;
        httpContext.Request.Headers["X-Request-Id"] = headerRequestId;
        var actionContext = new ActionContext(
            httpContext,
            new RouteData(),
            new ActionDescriptor
            {
                Parameters =
                [
                    new ControllerParameterDescriptor
                    {
                        Name = "request",
                        BindingInfo = new BindingInfo
                        {
                            BindingSource = bindingSource
                                ?? (HttpMethods.IsGet(method) ? BindingSource.Query : BindingSource.Body)
                        }
                    }
                ]
            });

        return new ActionExecutingContext(
            actionContext,
            new List<IFilterMetadata>(),
            arguments,
            new object());
    }

    private static ActionExecutedContext CreateExecutedContext(ActionContext context) =>
        new(context, new List<IFilterMetadata>(), new object());
}

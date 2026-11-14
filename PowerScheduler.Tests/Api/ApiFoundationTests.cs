using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using PowerScheduler.Application.Common;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;
using PowerScheduler.WebApi.Infrastructure;
using Shouldly;

namespace PowerScheduler.Tests.Api;

public sealed class ApiFoundationTests
{
    [Theory]
    [InlineData(-5, 1)]
    [InlineData(0, 1)]
    [InlineData(3, 3)]
    public void ClampPage_EnforcesMinimum(int page, int expected)
    {
        PagingRules.ClampPage(page).ShouldBe(expected);
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(0, 1)]
    [InlineData(50, 50)]
    [InlineData(101, 100)]
    public void ClampPageSize_EnforcesRange(int pageSize, int expected)
    {
        PagingRules.ClampPageSize(pageSize).ShouldBe(expected);
    }

    [Fact]
    public void Skip_UsesClampedValues()
    {
        PagingRules.Skip(3, 20).ShouldBe(40);
        PagingRules.Skip(0, 500).ShouldBe(0);
    }

    [Fact]
    public void PagedResult_ComputesTotalPages()
    {
        var result = new PagedResult<int>
        {
            Items = [1, 2],
            Page = 1,
            PageSize = 2,
            TotalCount = 5
        };

        result.TotalPages.ShouldBe(3);
    }

    [Theory]
    [InlineData(DomainErrorKind.Invalid, StatusCodes.Status400BadRequest)]
    [InlineData(DomainErrorKind.Conflict, StatusCodes.Status409Conflict)]
    public async Task ExceptionHandler_MapsDomainExceptionToStatusCode(DomainErrorKind kind, int expected)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddProblemDetails();
        services.AddSingleton<GlobalExceptionHandler>();
        await using var provider = services.BuildServiceProvider();

        var context = new DefaultHttpContext { RequestServices = provider };
        context.Response.Body = new MemoryStream();
        var handler = provider.GetRequiredService<GlobalExceptionHandler>();

        var handled = await handler.TryHandleAsync(
            context,
            new DomainException("boom", kind),
            CancellationToken.None);

        handled.ShouldBeTrue();
        context.Response.StatusCode.ShouldBe(expected);
    }

    [Fact]
    public async Task ExceptionHandler_IgnoresOtherExceptions()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddProblemDetails();
        services.AddSingleton<GlobalExceptionHandler>();
        await using var provider = services.BuildServiceProvider();

        var handler = provider.GetRequiredService<GlobalExceptionHandler>();

        var handled = await handler.TryHandleAsync(
            new DefaultHttpContext { RequestServices = provider },
            new InvalidOperationException(),
            CancellationToken.None);

        handled.ShouldBeFalse();
    }

    [Fact]
    public async Task ValidationFilter_ShortCircuitsWithBadRequest_WhenInvalid()
    {
        var (filter, context) = CreateFilter(new SampleRequest { Name = "" });
        var nextCalled = false;

        await filter.OnActionExecutionAsync(context, () =>
        {
            nextCalled = true;
            return Task.FromResult(new ActionExecutedContext(context, [], null!));
        });

        nextCalled.ShouldBeFalse();
        var result = context.Result.ShouldBeOfType<BadRequestObjectResult>();
        var details = result.Value.ShouldBeOfType<ValidationProblemDetails>();
        details.Errors.ShouldContainKey(nameof(SampleRequest.Name));
    }

    [Fact]
    public async Task ValidationFilter_CallsNext_WhenValid()
    {
        var (filter, context) = CreateFilter(new SampleRequest { Name = "ok" });
        var nextCalled = false;

        await filter.OnActionExecutionAsync(context, () =>
        {
            nextCalled = true;
            return Task.FromResult(new ActionExecutedContext(context, [], null!));
        });

        nextCalled.ShouldBeTrue();
        context.Result.ShouldBeNull();
    }

    [Fact]
    public void DeleteResult_MapsToStatusCodes()
    {
        var controller = new TestController();

        DeleteResult.Deleted.ToActionResult(controller).ShouldBeOfType<NoContentResult>();
        DeleteResult.NotFound.ToActionResult(controller).ShouldBeOfType<NotFoundResult>();
        DeleteResult.HasDependents.ToActionResult(controller).ShouldBeOfType<ConflictObjectResult>();
    }

    private static (FluentValidationActionFilter Filter, ActionExecutingContext Context) CreateFilter(
        SampleRequest request)
    {
        var services = new ServiceCollection();
        services.AddScoped<IValidator<SampleRequest>, SampleValidator>();
        var provider = services.BuildServiceProvider();

        var httpContext = new DefaultHttpContext { RequestServices = provider };
        var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
        var context = new ActionExecutingContext(
            actionContext,
            [],
            new Dictionary<string, object?> { ["request"] = request },
            new TestController());

        return (new FluentValidationActionFilter(provider), context);
    }

    private sealed class TestController : ControllerBase
    {
    }

    private sealed class SampleRequest
    {
        public required string Name { get; init; }
    }

    private sealed class SampleValidator : AbstractValidator<SampleRequest>
    {
        public SampleValidator()
        {
            RuleFor(x => x.Name).NotEmpty();
        }
    }
}

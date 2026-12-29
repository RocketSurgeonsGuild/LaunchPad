using Joinery.Dovetail.Joints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.AspNetCore.Joints;
using Rocket.Surgery.LaunchPad.Foundation;

namespace AspNetCore.Tests.Joints;

/// <summary>
///     The <see cref="ProblemDetailsJoint" /> answers the LaunchPad exceptions the exception handler catches: one thrown while a result is
///     written, as by a stream, which has no response to answer a failure with.
/// </summary>
public class ProblemDetailsJointTests
{
    [Test]
    [Arguments(typeof(NotFoundException), StatusCodes.Status404NotFound)]
    [Arguments(typeof(RequestFailedException), StatusCodes.Status400BadRequest)]
    [Arguments(typeof(NotAuthenticatedException), StatusCodes.Status401Unauthorized)]
    [Arguments(typeof(NotAuthorizedException), StatusCodes.Status403Forbidden)]
    [Arguments(typeof(InvalidOperationException), StatusCodes.Status500InternalServerError)]
    public async Task Should_Map_The_Exception_To_A_Status_Code(Type exceptionType, int expected)
    {
        var services = await JointTestContext.ApplyServicesAsync<ProblemDetailsJoint>();
        using var provider = JointTestContext.BuildServiceProvider(services);
        var exception = (Exception)Activator.CreateInstance(exceptionType, "message")!;

        var selector = await provider.GetRequiredService<IOptions<ExceptionHandlerOptions>>().Value.StatusCodeSelector.Should().NotBeNull();

        await selector(exception).Should().BeEqualTo(expected);
    }

    [Test]
    public async Task Should_Keep_The_Status_Code_Selector_That_Was_Already_Configured()
    {
        var context = await JointTestContext.CreateBuilder().AppendJoint<ProblemDetailsJoint>().CreateAsync();
        var services = new ServiceCollection();
        services.Configure<ExceptionHandlerOptions>(options => options.StatusCodeSelector = _ => StatusCodes.Status418ImATeapot);
        await services.ApplyService(context);
        using var provider = JointTestContext.BuildServiceProvider(services);

        var selector = await provider.GetRequiredService<IOptions<ExceptionHandlerOptions>>().Value.StatusCodeSelector.Should().NotBeNull();

        await selector(new InvalidOperationException()).Should().BeEqualTo(StatusCodes.Status418ImATeapot);
        await selector(new NotFoundException()).Should().BeEqualTo(StatusCodes.Status404NotFound);
    }

    // The exception's message is the detail, and what it was given replaces the defaults; MVC's writer gives no exception, so it is read
    // from the exception handler's feature.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Say_What_The_Exception_Says(bool fromContext)
    {
        var services = await JointTestContext.ApplyServicesAsync<ProblemDetailsJoint>();
        using var provider = JointTestContext.BuildServiceProvider(services);
        var exception = new NotFoundException("no rocket") { Title = "Gone", Link = "https://example.test/gone", Properties = { ["serial"] = "F9", }, };
        var httpContext = new DefaultHttpContext { RequestServices = provider, };
        if (!fromContext) httpContext.Features.Set<IExceptionHandlerFeature>(new ExceptionHandlerFeature { Error = exception, });
        var context = new ProblemDetailsContext { HttpContext = httpContext, Exception = fromContext ? exception : null, ProblemDetails = { Status = 404, }, };

        provider.GetRequiredService<IOptions<ProblemDetailsOptions>>().Value.CustomizeProblemDetails!(context);

        await context.ProblemDetails.Detail.Should().BeEqualTo("no rocket");
        await context.ProblemDetails.Title.Should().BeEqualTo("Gone");
        await context.ProblemDetails.Type.Should().BeEqualTo("https://example.test/gone");
        await context.ProblemDetails.Extensions["serial"].Should().BeEqualTo("F9");
    }

    // The case a union response has for the same refusal, unless the exception names one of the application's own.
    [Test]
    [Arguments(typeof(NotAuthenticatedException), null, "Unauthorized")]
    [Arguments(typeof(NotAuthorizedException), null, "Forbidden")]
    [Arguments(typeof(NotAuthorizedException), "NotTheOwner", "NotTheOwner")]
    [Arguments(typeof(NotFoundException), null, null)]
    public async Task Should_Name_The_Case_Of_A_Refusal(Type exceptionType, string? own, string? expected)
    {
        var services = await JointTestContext.ApplyServicesAsync<ProblemDetailsJoint>();
        using var provider = JointTestContext.BuildServiceProvider(services);
        var exception = (ProblemDetailsException)Activator.CreateInstance(exceptionType, "message")!;
        if (own is { }) exception.Properties["case"] = own;
        var context = new ProblemDetailsContext { HttpContext = new DefaultHttpContext(), Exception = exception, };

        provider.GetRequiredService<IOptions<ProblemDetailsOptions>>().Value.CustomizeProblemDetails!(context);

        await ( context.ProblemDetails.Extensions.TryGetValue("case", out var @case) ? @case as string : null ).Should().BeEqualTo(expected);
    }

    [Test]
    public async Task Should_Leave_Other_Exceptions_Alone()
    {
        var services = await JointTestContext.ApplyServicesAsync<ProblemDetailsJoint>();
        using var provider = JointTestContext.BuildServiceProvider(services);
        var context = new ProblemDetailsContext { HttpContext = new DefaultHttpContext(), Exception = new InvalidOperationException("secret"), };

        provider.GetRequiredService<IOptions<ProblemDetailsOptions>>().Value.CustomizeProblemDetails!(context);

        await context.ProblemDetails.Detail.Should().BeNull();
    }
}

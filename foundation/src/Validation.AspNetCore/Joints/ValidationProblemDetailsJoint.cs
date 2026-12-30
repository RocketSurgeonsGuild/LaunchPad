using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.AspNetCore.Joints;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Validation.AspNetCore.Joints;

/// <summary>
///     Turns a <see cref="ValidationFailedException" /> into a 422 with <see cref="ValidationFailedProblemDetails" />, for controllers and
///     for the exception handler alike (which is what answers one thrown while a result is written, as by a stream), and sends the warnings of a request, accepted or rejected, (<see cref="ValidationNotices" />) in a
///     header of its response.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <remarks>
///     Runs after the <see cref="ProblemDetailsJoint" />, so the status code selector it configures is kept for every other exception.
/// </remarks>
/// <seealso cref="IServiceJoint" />
/// <seealso cref="ProblemDetailsJoint" />
[PublicAPI]
[DovetailExport]
[AfterJoint<ProblemDetailsJoint>]
[DovetailCategory(DovetailCategory.Application)]
public sealed class ValidationProblemDetailsJoint : IServiceJoint
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        services.AddJsonTypeInfoResolver(ValidationFailedJsonContext.Default, JsonTypeInfoResolverRegistration.LibraryOrder);
        services.AddExceptionHandler(
            options =>
            {
                var previous = options.StatusCodeSelector;
                options.StatusCodeSelector = exception => exception is ValidationFailedException
                    ? StatusCodes.Status422UnprocessableEntity
                    : previous?.Invoke(exception) ?? StatusCodes.Status500InternalServerError;
            }
        );
        services.TryAddScoped(static _ => ValidationNotices.Current ?? new ValidationNotices());
        // Ahead of the writers registered so far: the problem details service asks them in order and the first that can write does, and
        // ASP.NET Core's own writes any problem, so behind it the failures of an exception the exception handler caught (one thrown while
        // a result is written, as by a stream whose request has errors) would be left out of the 422.
        if (!services.Any(static z => z.ServiceType == typeof(IProblemDetailsWriter) && z.ImplementationType == typeof(ValidationFailedProblemDetailsWriter)))
        {
            services.Insert(0, ServiceDescriptor.Singleton<IProblemDetailsWriter, ValidationFailedProblemDetailsWriter>());
        }
        services.TryAddEnumerable(ServiceDescriptor.Transient<IStartupFilter, ValidationNoticesStartupFilter>());
        services.Configure<MvcOptions>(options => options.Filters.Insert(0, new ValidationFailedExceptionFilter()));
    }

    internal sealed class ValidationFailedExceptionFilter : IExceptionFilter
    {
        public void OnException(ExceptionContext context)
        {
            if (context.Exception is not ValidationFailedException exception) return;
            context.ExceptionHandled = true;
            ValidationNotices.Current?.Add(exception.Result);
            context.Result = new UnprocessableEntityObjectResult(ValidationFailedProblemDetails.From(exception));
        }
    }

    internal sealed class ValidationFailedProblemDetailsWriter : IProblemDetailsWriter
    {
        public bool CanWrite(ProblemDetailsContext context) => context.Exception is ValidationFailedException;

        public ValueTask WriteAsync(ProblemDetailsContext context)
        {
            var exception = (ValidationFailedException)context.Exception!;
            ValidationNotices.Current?.Add(exception.Result);
            var details = ValidationFailedProblemDetails.From(exception);
            details.Instance = context.ProblemDetails.Instance;
            details.Extensions = context.ProblemDetails.Extensions;
            context.HttpContext.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            var options = context.HttpContext.RequestServices.GetRequiredService<IOptions<Microsoft.AspNetCore.Http.Json.JsonOptions>>().Value.SerializerOptions;
            var typeInfo = options.GetTypeInfo<ValidationFailedProblemDetails>();
            return new(context.HttpContext.Response.WriteAsJsonAsync(details, typeInfo, contentType: "application/problem+json"));
        }
    }
}

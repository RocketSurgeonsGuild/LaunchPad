using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.AspNetCore.Joints;

/// <summary>
///     Registers problem details, and answers the LaunchPad exceptions the exception handler catches with their status and what they say.
///     Rocket.Surgery.LaunchPad.AspNetCore.Mvc also fills in their title and type from MVC's client error mapping.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <remarks>
///     A stream has no response to answer with, so a stream request reports a failure by throwing (<see cref="NotFoundException" />,
///     <see cref="NotAuthenticatedException" />, <see cref="NotAuthorizedException" />, <see cref="RequestFailedException" />), when its
///     first item is asked for: that is while the result is written, where only the exception handler (<c>UseExceptionHandler()</c>) catches
///     it. A refused caller gets the problem details of the <see cref="Unauthorized" /> or <see cref="Forbidden" /> case of a union response.
/// </remarks>
/// <seealso cref="IServiceJoint" />
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Application)]
public sealed class ProblemDetailsJoint : IServiceJoint
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        services.AddProblemDetails(
            static options =>
            {
                var previous = options.CustomizeProblemDetails;
                options.CustomizeProblemDetails = problem =>
                                                  {
                                                      // MVC's writer, which answers for a controller, makes its problem details without the
                                                      // exception: the exception handler's feature still has it.
                                                      var thrown = problem.Exception ?? problem.HttpContext.Features.Get<IExceptionHandlerFeature>()?.Error;
                                                      if (thrown is ProblemDetailsException exception) Apply(exception, problem.ProblemDetails);
                                                      previous?.Invoke(problem);
                                                  };
            }
        );
        services.AddExceptionHandler(
            static options =>
            {
                var previous = options.StatusCodeSelector;
                options.StatusCodeSelector = exception => exception switch
                                                          {
                                                              NotFoundException => StatusCodes.Status404NotFound,
                                                              RequestFailedException => StatusCodes.Status400BadRequest,
                                                              NotAuthenticatedException => StatusCodes.Status401Unauthorized,
                                                              NotAuthorizedException => StatusCodes.Status403Forbidden,
                                                              _ => previous?.Invoke(exception) ?? StatusCodes.Status500InternalServerError,
                                                          };
            }
        );
    }

    // What the exception says about the problem: its message as the detail, and the title, type, instance and properties it was given.
    private static void Apply(ProblemDetailsException exception, Microsoft.AspNetCore.Mvc.ProblemDetails problem)
    {
        problem.Detail ??= exception.Message;
        if (exception.Title is { } title) problem.Title = title;
        if (exception.Link is { } link) problem.Type = link;
        if (exception.Instance is { } instance) problem.Instance = instance;
        foreach (var property in exception.Properties)
        {
            problem.Extensions.TryAdd(property.Key, property.Value);
        }

        // The name of the case a union response has for the same refusal.
        switch (exception)
        {
            case NotAuthenticatedException:
                problem.Extensions.TryAdd("case", nameof(Unauthorized));
                break;
            case NotAuthorizedException:
                problem.Extensions.TryAdd("case", nameof(Forbidden));
                break;
            default: break;
        }
    }
}

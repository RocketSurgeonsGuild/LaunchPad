using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Rocket.Surgery.LaunchPad.HotChocolate.Joints;

namespace Rocket.Surgery.LaunchPad.Validation.HotChocolate.Joints;

/// <summary>
///     Reports a request LaunchPad's validators rejected as one GraphQL error with all of its failures, and sends the warnings of a request,
///     accepted or not (<see cref="ValidationNotices" />), as an extension of its result.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <remarks>
///     Adds the <see cref="ValidationErrorFilter" /> to the GraphQL builder the other GraphQL joints share. Runs after the
///     <see cref="GraphqlJoint" />, so the filter comes after LaunchPad's error filter, which makes one error of all the failures for an
///     application without this package, without the name of the case.
/// </remarks>
/// <seealso cref="IServiceJoint" />
[PublicAPI]
[DovetailExport]
[AfterJoint<GraphqlJoint>]
[DovetailCategory(DovetailCategory.Application)]
public sealed class ValidationHotChocolateJoint : IServiceJoint
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        services.TryAddScoped(static _ => ValidationNotices.Current ?? new ValidationNotices());
        context
           .GetOrAdd(() => services.AddGraphQL())
           .AddErrorFilter<ValidationErrorFilter>()
           .UseValidationNotices();
    }
}

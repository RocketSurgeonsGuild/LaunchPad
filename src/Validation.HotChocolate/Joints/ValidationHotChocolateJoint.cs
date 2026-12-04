using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Rocket.Surgery.LaunchPad.HotChocolate.Validation;
using Rocket.Surgery.LaunchPad.Validation;

namespace Rocket.Surgery.LaunchPad.HotChocolate.Joints;

/// <summary>
///     Reports each failure of a request LaunchPad's validators rejected as a GraphQL <c>VALIDATION</c> error, and sends the warnings of
///     a request that was accepted (<see cref="ValidationNotices" />) as an extension of its result.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <remarks>
///     Adds the <see cref="ValidationErrorFilter" /> to the GraphQL builder the other GraphQL joints share. Runs after the
///     <see cref="GraphqlJoint" />, so the filter comes after LaunchPad's error filter, which rebuilds every error from its exception and would
///     collapse the one error per failure this filter reports.
/// </remarks>
/// <seealso cref="IServiceJoint" />
[PublicAPI]
[DovetailExport]
[AfterJoint<GraphqlJoint>]
[DovetailCategory(DovetailCategory.Application)]
public class ValidationHotChocolateJoint : IServiceJoint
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

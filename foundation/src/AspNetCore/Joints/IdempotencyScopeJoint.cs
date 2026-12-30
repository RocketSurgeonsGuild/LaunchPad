using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.AspNetCore.Joints;

/// <summary>
///     Scopes idempotency keys to the authenticated user who sends them: registers <see cref="UserIdempotencyScope" /> as the
///     <see cref="IIdempotencyScope" />, unless the application registered its own. An application that registers its own after this joint
///     replaces it too.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <remarks>
///     It runs after every joint that doesn't say when it runs, so that the scope of <c>Rocket.Surgery.LaunchPad.Authorization</c>, which knows
///     the caller its check used, comes first where an application has that package.
/// </remarks>
/// <seealso cref="IServiceJoint" />
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Application)]
public sealed class IdempotencyScopeJoint : IServiceJoint
{
    /// <summary>Runs after every joint that doesn't say when it runs.</summary>
    public int Priority => int.MaxValue;

    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.TryAddSingleton<IIdempotencyScope, UserIdempotencyScope>();
    }
}

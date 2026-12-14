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
/// <seealso cref="IServiceJoint" />
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Application)]
public class IdempotencyScopeJoint : IServiceJoint
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.TryAddSingleton<IIdempotencyScope, UserIdempotencyScope>();
    }
}

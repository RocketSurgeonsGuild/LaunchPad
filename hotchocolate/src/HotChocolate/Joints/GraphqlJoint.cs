using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.HotChocolate.Joints;

/// <summary>
///     The graph ql Joint
/// </summary>
/// <remarks>
///     Adds GraphQL with the LaunchPad error filter and the idempotency key as a <c>String</c>, and runs before the <see cref="HotChocolateJoint" />.
/// </remarks>
[PublicAPI]
[DovetailExport]
[BeforeJoint<HotChocolateJoint>]
[DovetailCategory(DovetailCategory.Application)]
public sealed class GraphqlJoint : IServiceJoint
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        context
           .GetOrAdd(() => services.AddGraphQL())
           .AddErrorFilter<GraphqlErrorFilter>()
           // An idempotency key is a String in the schema, as it is a string in every other transport.
           .BindRuntimeType<IdempotencyKey, global::HotChocolate.Types.StringType>()
           .AddTypeConverter<string, IdempotencyKey>(static text => new(text))
           .AddTypeConverter<IdempotencyKey, string>(static key => key.Value);
    }
}

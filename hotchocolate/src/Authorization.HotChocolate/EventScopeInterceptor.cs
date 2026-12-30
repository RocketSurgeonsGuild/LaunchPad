using HotChocolate.Configuration;
using HotChocolate.Language;
using HotChocolate.Types;
using HotChocolate.Types.Descriptors.Configurations;

namespace Rocket.Surgery.LaunchPad.Authorization.HotChocolate;

/// <summary>
///     Gives the service scope of a subscription's event the caller of its operation where the subscription's field is resolved in that scope
///     (<c>[UseRequestScope]</c>, or <c>DefaultQueryDependencyInjectionScope</c>). Hot Chocolate initializes only the scope of a resolver, and
///     <see cref="ResolverScopeInitializer" /> gives the event's scope its caller then.
/// </summary>
/// <remarks>
///     A subscription has one field, and Hot Chocolate resolves it before those below it, so they all find the caller.
/// </remarks>
internal sealed class EventScopeInterceptor : TypeInterceptor
{
    private static readonly FieldMiddlewareConfiguration Give = new(
        static next => context =>
        {
            OperationCaller.Of(context)?.GiveTo(context.RequestServices);
            return next(context);
        },
        isRepeatable: false,
        key: "Rocket.Surgery.LaunchPad.Authorization.EventScope"
    );

    private ITypeCompletionContext? _subscription;

    public override void OnAfterResolveRootType(ITypeCompletionContext completionContext, ObjectTypeConfiguration configuration, OperationType operationType)
    {
        if (operationType == OperationType.Subscription) _subscription = completionContext;
    }

    // Later than the root types are known, as the application's type extensions add fields in between.
    public override void OnBeforeCompleteType(ITypeCompletionContext completionContext, TypeSystemConfiguration configuration)
    {
        if (!ReferenceEquals(completionContext, _subscription) || configuration is not ObjectTypeConfiguration type) return;
        var byDefault = completionContext.DescriptorContext.Options.DefaultQueryDependencyInjectionScope;
        foreach (var field in type.Fields)
        {
            if (!field.IsIntrospectionField && ( field.DependencyInjectionScope ?? byDefault ) == DependencyInjectionScope.Request) field.MiddlewareConfigurations.Insert(0, Give);
        }
    }
}

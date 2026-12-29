using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Authorization;

/// <summary>Where Keryx puts a behavior in a pipeline: the lowest phase is outermost, and in a phase, the lowest order.</summary>
internal readonly record struct BehaviorOrder(int Phase, int Order)
{
    // Phase.Default, which a behavior without an order has.
    private const int DefaultPhase = 400;

    public static BehaviorOrder Of(INamedTypeSymbol behavior) => Read(behavior) ?? new(DefaultPhase, 0);

    /// <summary>
    ///     The first order a behavior of requests or streams has that is before another's, or null. Its method's own order replaces that of its
    ///     class.
    /// </summary>
    public static BehaviorOrder? IsBefore(INamedTypeSymbol behavior, BehaviorOrder check)
    {
        if (behavior.Is(AccessStatements.Check)) return null;
        if (!behavior.GetAttributes().Any(a => a.AttributeClass.Is("Keryx.RequestBehaviorAttribute") || a.AttributeClass.Is("Keryx.StreamBehaviorAttribute"))) return null;
        foreach (var method in behavior.GetMembers().OfType<IMethodSymbol>().Where(method => method is { MethodKind: MethodKind.Ordinary, Name: "Handle" or "HandleAsync" }))
        {
            if (method.TypeParameters.Any(parameter => parameter.ConstraintTypes.Any(constraint => constraint.Is("Keryx.INotification")))) continue;
            var order = Read(method) ?? Of(behavior);
            if (order.Phase < check.Phase || order.Phase == check.Phase && order.Order < check.Order) return order;
            // In the same place, the name of the class decides, unless the behavior says that it comes after.
            if (order == check && !RunsAfterCheck(method) && !RunsAfterCheck(behavior)) return order;
        }

        return null;
    }

    private static bool RunsAfterCheck(ISymbol symbol) =>
        symbol.GetAttributes().Any(a => a.AttributeClass.Is("Keryx.RunsAfterAttribute") && a.ConstructorArguments is [{ Value: ITypeSymbol type }] && type.Is(AccessStatements.Check));

    private static BehaviorOrder? Read(ISymbol symbol) =>
        symbol.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is("Keryx.BehaviorOrderAttribute")) is { ConstructorArguments: [{ Value: int phase }] } attribute
            ? new(phase, attribute.NamedArguments.FirstOrDefault(argument => argument.Key == "Order").Value.Value as int? ?? 0)
            : null;
}

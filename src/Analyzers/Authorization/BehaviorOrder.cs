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
            // A class can be a behavior of notifications too, by another method.
            if (method.TypeParameters.SelectMany(parameter => parameter.ConstraintTypes).Concat(method.Parameters.Select(parameter => parameter.Type)).Any(IsNotification)) continue;
            var order = Read(method) ?? Of(behavior);
            if (order.Phase < check.Phase || order.Phase == check.Phase && order.Order < check.Order) return order;
            // In the same place, the name of the class decides, unless the behavior says that it comes after.
            if (order == check && !( RunsAfterCheck(method) ?? RunsAfterCheck(behavior) ?? false )) return order;
        }

        return null;
    }

    // Null when it doesn't say what it comes after. What a method says replaces what its class does. Only the check itself counts: Keryx doesn't
    // look at what another behavior comes after when that one isn't in the pipeline.
    private static bool? RunsAfterCheck(ISymbol symbol) =>
        symbol.GetAttributes().Where(a => a.AttributeClass.Is("Keryx.RunsAfterAttribute")).ToArray() is { Length: > 0 } after
            ? after.Any(a => a.ConstructorArguments is [{ Value: ITypeSymbol type }] && type.Is(AccessStatements.Check))
            : null;

    private static bool IsNotification(ITypeSymbol type) => type.Is("Keryx.INotification") || type.AllInterfaces.Any(i => i.Is("Keryx.INotification"));

    private static BehaviorOrder? Read(ISymbol symbol) =>
        symbol.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is("Keryx.BehaviorOrderAttribute")) is { ConstructorArguments: [{ Value: int phase }] } attribute
            ? new(phase, attribute.NamedArguments.FirstOrDefault(argument => argument.Key == "Order").Value.Value as int? ?? 0)
            : null;
}

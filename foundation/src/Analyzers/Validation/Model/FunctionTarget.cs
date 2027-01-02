using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

/// <summary>What a <c>Validate</c> declares rules for, where it may.</summary>
/// <param name="Type">The type.</param>
/// <param name="IsClassValidator">Whether the <c>Validate</c> is that of a class that implements <c>IValidatorDefinition&lt;T&gt;</c>.</param>
/// <param name="IsForeign">Whether the type is one of another assembly.</param>
internal sealed record FunctionTarget(INamedTypeSymbol Type, bool IsClassValidator, bool IsForeign)
{
    /// <summary>The target of a <c>Validate</c>, or why it can't declare rules.</summary>
    /// <param name="method">The method.</param>
    /// <param name="type">The type its builder is for.</param>
    /// <param name="location">Where a problem is reported.</param>
    /// <param name="compilation">The compilation of the method.</param>
    public static (FunctionTarget? Target, DiagnosticInfo? Problem) Read(IMethodSymbol method, ITypeSymbol type, Location location, Compilation compilation)
    {
        var isClassValidator = IsClassValidatorFor(method, type);
        if (ProblemOfMethod(method, isClassValidator, location) is { } ofMethod) return (null, ofMethod);
        if (ProblemOfKind(type, location) is { } ofKind) return (null, ofKind);

        var target = (INamedTypeSymbol)type;
        var isForeign = !SymbolEqualityComparer.Default.Equals(target.ContainingAssembly, compilation.Assembly);
        return ProblemOfReach(target, isForeign, location, compilation) is { } ofReach ? (null, ofReach) : (new(target, isClassValidator, isForeign), null);
    }

    private static bool IsClassValidatorFor(IMethodSymbol method, ITypeSymbol type) =>
        !method.IsStatic
     && method.Parameters.Length == 1
     && method.ContainingType.AllInterfaces.Any(
            z => ValidationSymbols.Is(z.OriginalDefinition, ValidationSymbols.RuntimeNamespace, "IValidatorDefinition")
             && SymbolEqualityComparer.Default.Equals(z.TypeArguments[0], type)
        );

    // The rule methods are written into the type that contains the function, so it has to be one that can have another part.
    private static DiagnosticInfo? ProblemOfMethod(IMethodSymbol method, bool isClassValidator, Location location)
    {
        if (!isClassValidator && !method.IsStatic)
        {
            return DiagnosticInfo.Create(
                Diagnostics.CallNotUnderstood,
                location,
                "Validate declares rules only as a static method that takes its dependencies as parameters, or as the Validate of a class that implements IValidatorDefinition<T>"
            );
        }

        var container = method.ContainingType;
        var canBeCompleted = !ContainingTypes.NotPartial(container).Any() && !TargetReader.IsGeneric(container) && TargetReader.IsReachable(container);
        return canBeCompleted && ( !isClassValidator || container.TypeKind == TypeKind.Class )
            ? null
            : DiagnosticInfo.Create(Diagnostics.MustBePartial, location, container.Name);
    }

    private static DiagnosticInfo? ProblemOfKind(ITypeSymbol type, Location location)
    {
        var reason = type is not INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct or TypeKind.Interface } ? "which is not a class, a struct, a record or an interface"
            // The event is its producer's: LaunchPad validates nothing of a received one, and its Outcome has no case for the failures.
            : type.AllInterfaces.Any(static z => z is { Name: "IReceivedEvent" } && z.ContainingNamespace.ToDisplayString() == "Rocket.Surgery.LaunchPad.Events") ? "which is the request of a received event, which is not validated; answer Reject in its handler"
            : null;
        return reason is null ? null : DiagnosticInfo.Create(Diagnostics.TargetNotSupported, location, NameOf(type), reason);
    }

    private static DiagnosticInfo? ProblemOfReach(INamedTypeSymbol target, bool isForeign, Location location, Compilation compilation)
    {
        return TargetReader.IsGeneric(target)
            ? DiagnosticInfo.Create(Diagnostics.GenericType, location, NameOf(target))
            : ( isForeign ? compilation.IsSymbolAccessibleWithin(target, compilation.Assembly) : TargetReader.IsReachable(target) )
            ? null
            : DiagnosticInfo.Create(Diagnostics.NotAccessible, location, "'" + target.Name + "' and the types that contain it");
    }

    private static string NameOf(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
}

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Rocket.Surgery.LaunchPad.Validation.Analyzers.Model;

/// <summary>Names a validated type and its validator, and says why a validator can't be written for it.</summary>
internal static class TargetReader
{
    /// <summary>The types a type is declared in, outermost first, and the type itself last.</summary>
    public static List<INamedTypeSymbol> Containers(INamedTypeSymbol type)
    {
        var containers = new List<INamedTypeSymbol>();
        for (var current = type; current is not null; current = current.ContainingType)
        {
            containers.Insert(0, current);
        }

        return containers;
    }

    public static bool IsReachable(INamedTypeSymbol type) =>
        Containers(type).All(static z => z.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal && !z.IsFileLocal);

    /// <summary>Whether a type can be named in the signature of a public member.</summary>
    public static bool IsPublic(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => IsPublic(array.ElementType),
        INamedTypeSymbol named => Containers(named).All(static z => z.DeclaredAccessibility == Accessibility.Public) && named.TypeArguments.All(IsPublic),
        _ => true,
    };

    public static bool IsGeneric(INamedTypeSymbol type) => Containers(type).Any(static z => z.IsGenericType);

    /// <summary>
    ///     The name of a type's validator, without its namespace. Not <c>{Type}Validator</c>: that is what an application calls its class
    ///     validator.
    /// </summary>
    public static string ValidatorName(INamedTypeSymbol type) => string.Join("_", Containers(type).Select(static z => z.Name)) + "GeneratedValidator";

    public static string NamespaceOf(INamedTypeSymbol type) => type.ContainingNamespace is { IsGlobalNamespace: false } ns ? ns.ToDisplayString() : "";

    /// <summary>The model of a type that is public or internal and not generic; the caller reports the others.</summary>
    public static TargetModel Read(INamedTypeSymbol type)
    {
        var @namespace = NamespaceOf(type);
        var name = ValidatorName(type);
        var fullName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        return new(
            @namespace,
            name,
            fullName,
            fullName.Replace("global::", "").Replace('<', '{').Replace('>', '}'),
            ( @namespace.Length == 0 ? name : @namespace + "." + name ) + ".g.cs",
            Containers(type).All(static z => z.DeclaredAccessibility == Accessibility.Public),
            type.IsReferenceType
        );
    }

    /// <summary>
    ///     Whether a type from a referenced assembly is validated asynchronously only: its validator, found by its name, is an
    ///     <c>IValidateAsync</c> and not an <c>IValidate</c>. A type of this compilation is decided when its rules are merged.
    /// </summary>
    public static bool IsKnownAsync(INamedTypeSymbol target, Compilation compilation)
    {
        if (SymbolEqualityComparer.Default.Equals(target.ContainingAssembly, compilation.Assembly)) return false;
        var @namespace = NamespaceOf(target);
        var name = ( @namespace.Length == 0 ? "" : @namespace + "." ) + ValidatorName(target);
        return target.ContainingAssembly.GetTypeByMetadataName(name) is { } validator && !ImplementsSynchronous(validator);
    }

    public static bool ImplementsSynchronous(INamedTypeSymbol validator) =>
        validator.AllInterfaces.Any(static z => ValidationSymbols.Is(z.OriginalDefinition, ValidationSymbols.RuntimeNamespace, "IValidate"));
}

/// <summary>
///     Decides which method checks a rule the way C# does: it binds the call the generator will write and takes the overload the compiler
///     picks, with its code, its message and the names of its parameters, which are the message's placeholders.
/// </summary>
internal static class RuleBinder
{
    public sealed record Bound(string Code, string Message, IReadOnlyList<string> Placeholders, bool IsAsync);

    /// <summary>
    ///     Binds the call of a rule's method, and returns what the compiler picked, or <see langword="null" /> when nothing checks those types.
    /// </summary>
    /// <param name="model">The semantic model of the tree the rule is declared in.</param>
    /// <param name="position">A position in that tree.</param>
    /// <param name="container">The type that declares the method, as generated code names it.</param>
    /// <param name="method">The method's name.</param>
    /// <param name="arguments">An expression of the type of each argument, the value first: <c>default(string)</c>.</param>
    /// <param name="found">Whether a method was found at all: one that doesn't return <see cref="bool" /> is found and not bound.</param>
    public static Bound? Bind(SemanticModel model, int position, string container, string method, IEnumerable<string> arguments, out bool found)
    {
        var call = container + "." + method + "(" + string.Join(", ", arguments) + ")";
        var info = model.GetSpeculativeSymbolInfo(position, SyntaxFactory.ParseExpression(call), SpeculativeBindingOption.BindAsExpression);
        found = info.Symbol is IMethodSymbol;
        if (info.Symbol is not IMethodSymbol bound) return null;
        var returns = bound.ReturnType;
        var isBool = returns.SpecialType == SpecialType.System_Boolean
         || returns is INamedTypeSymbol { Name: "ValueTask" or "Task", TypeArguments: [{ SpecialType: SpecialType.System_Boolean }] };
        if (!isBool) return null;

        var code = method;
        var message = "{Name} is not valid";
        foreach (var candidate in bound.OriginalDefinition.GetAttributes())
        {
            if (ValidationSymbols.Is(candidate.AttributeClass, ValidationSymbols.RulesNamespace, "RuleDefaultsAttribute")
             && candidate.ConstructorArguments is [{ Value: string defaultCode }, { Value: string defaultMessage }])
            {
                code = defaultCode;
                message = defaultMessage;
            }
        }

        var placeholders = new List<string>();
        for (var i = 1; i < bound.Parameters.Length; i++)
        {
            var name = bound.Parameters[i].Name;
            placeholders.Add(char.ToUpperInvariant(name[0]) + name[1..]);
        }

        return new(code, message, placeholders, returns.SpecialType != SpecialType.System_Boolean);
    }
}

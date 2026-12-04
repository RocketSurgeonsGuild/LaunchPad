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

    /// <summary>
    ///     The name of the validator an assembly writes for a type another assembly declares: it carries the assembly's name, because the
    ///     declaring assembly may have a validator of its own in the same namespace.
    /// </summary>
    public static string ValidatorName(INamedTypeSymbol type, IAssemblySymbol assembly) =>
        SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, assembly)
            ? ValidatorName(type)
            : string.Join("_", Containers(type).Select(static z => z.Name)) + "In" + Identifier(assembly.Name) + "GeneratedValidator";

    /// <summary>An assembly's name as part of an identifier.</summary>
    public static string Identifier(string assemblyName)
    {
        var builder = new System.Text.StringBuilder(assemblyName.Length);
        foreach (var character in assemblyName)
        {
            if (char.IsLetterOrDigit(character) || character == '_') builder.Append(character);
        }

        if (builder.Length == 0 || char.IsDigit(builder[0])) builder.Insert(0, '_');
        return builder.ToString();
    }

    public static string NamespaceOf(INamedTypeSymbol type) => type.ContainingNamespace is { IsGlobalNamespace: false } ns ? ns.ToDisplayString() : "";

    /// <summary>The model of a type that is public or internal and not generic; the caller reports the others.</summary>
    public static TargetModel Read(INamedTypeSymbol type, IAssemblySymbol assembly)
    {
        var @namespace = NamespaceOf(type);
        var name = ValidatorName(type, assembly);
        var fullName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        return new(
            @namespace,
            name,
            fullName,
            fullName.Replace("global::", "").Replace('<', '{').Replace('>', '}'),
            ( @namespace.Length == 0 ? name : @namespace + "." + name ) + ".g.cs",
            Containers(type).All(static z => z.DeclaredAccessibility == Accessibility.Public),
            type.IsReferenceType,
            !SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, assembly)
        );
    }

    /// <summary>
    ///     Whether a base class has a validator that holds the rules its members' attributes declare: one this compilation writes, or one
    ///     the assembly that declares it wrote. A type derived from it runs that validator, and doesn't read those attributes again.
    /// </summary>
    public static bool HostsItsRules(INamedTypeSymbol type, Compilation compilation)
    {
        return  IsGeneric(type) 
            ?  false 
            :  !SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, compilation.Assembly)
            ? ReferencedValidators.For(compilation).Link(type).Referenced.Any(static z => z.HasDeclared)
            : IsReachable(type) && InlinedMembers(type, compilation).Any(static z => ValidationSymbols.RelevantAttributesOf(z).Count > 0);
    }

    /// <summary>
    ///     The instance properties and fields whose attributes a type's validator reads: its own, then those of each base class up to the
    ///     first that has a validator of its own for them.
    /// </summary>
    public static IEnumerable<ISymbol> InlinedMembers(INamedTypeSymbol type, Compilation compilation)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var current = type; current is { SpecialType: not SpecialType.System_Object }; current = current.BaseType)
        {
            if (!SymbolEqualityComparer.Default.Equals(current, type) && HostsItsRules(current, compilation)) yield break;
            foreach (var member in ValidationSymbols.DeclaredMembers(current))
            {
                if (seen.Add(member.Name)) yield return member;
            }
        }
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

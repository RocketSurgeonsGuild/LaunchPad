using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

/// <summary>
///     What the generator and the analyzers both ask of a symbol: which attributes are rules, which members a type is validated by, whether a
///     type has rules at all.
/// </summary>
internal static class ValidationSymbols
{
    public const string RuntimeNamespace = "Rocket.Surgery.LaunchPad.Validation";

    /// <summary>The assembly that holds what the generated validators implement and call.</summary>
    public const string RuntimeAssembly = "Rocket.Surgery.LaunchPad.Foundation";

    /// <summary>The joint of Foundation's <c>LaunchPadValidatorsJoint</c> template, which registers the validators through Dovetail.</summary>
    public const string JointName = "Rocket.Surgery.LaunchPad.Foundation.Generated.LaunchPadValidatorsJoint";

    /// <summary>Whether the project left validation on: <c>LaunchPadEnableValidation</c> is not <c>false</c>.</summary>
    public static bool IsEnabled(Microsoft.CodeAnalysis.Diagnostics.AnalyzerConfigOptions options) =>
        !( options.TryGetValue("build_property.LaunchPadEnableValidation", out var value) && string.Equals(value, "false", StringComparison.OrdinalIgnoreCase) );

    /// <summary>Whether the compilation references what a generated validator implements.</summary>
    public static bool HasRuntime(Compilation compilation) => compilation.GetTypeByMetadataName(RuntimeNamespace + ".IValidator`1") is not null;
    public const string RulesNamespace = RuntimeNamespace + ".Rules";
    public const string DataAnnotationsNamespace = "System.ComponentModel.DataAnnotations";

    /// <summary>A text as it is written in C#.</summary>
    public static string Literal(string value) => SymbolDisplay.FormatLiteral(value, true);

    /// <summary>A type as generated code names it, with the <c>?</c> of a nullable reference type.</summary>
    public static readonly SymbolDisplayFormat Annotated =
        SymbolDisplayFormat.FullyQualifiedFormat.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    public static bool IsRuleAttribute(INamedTypeSymbol? attribute) => Inherits(attribute, RulesNamespace, "RuleAttribute");

    public static bool IsDataAnnotation(INamedTypeSymbol? attribute) => Inherits(attribute, DataAnnotationsNamespace, "ValidationAttribute");

    public static bool IsValidateNested(INamedTypeSymbol? attribute) => Is(attribute, RulesNamespace, "ValidateNestedAttribute");

    public static bool IsValidateWith(INamedTypeSymbol? attribute) => Is(attribute?.OriginalDefinition, RulesNamespace, "ValidateWithAttribute");

    public static bool IsSkipValidation(INamedTypeSymbol? attribute) => Is(attribute, RulesNamespace, "SkipValidationAttribute");

    public static bool IsValidate(INamedTypeSymbol? attribute) => Is(attribute, RulesNamespace, "ValidateAttribute");

    /// <summary>Whether the attribute says how the member's own type is validated here.</summary>
    public static bool DecidesNestedValidation(INamedTypeSymbol? attribute) =>
        IsValidateNested(attribute) || IsValidateWith(attribute) || IsSkipValidation(attribute);

    /// <summary>Whether the attribute is one the generator reads.</summary>
    public static bool IsRelevant(INamedTypeSymbol? attribute) =>
        IsRuleAttribute(attribute) || IsDataAnnotation(attribute) || IsValidateNested(attribute) || IsValidateWith(attribute);

    public static bool Is(INamedTypeSymbol? type, string @namespace, string name) =>
        type is not null && type.Name == name && type.ContainingNamespace?.ToDisplayString() == @namespace;

    public static bool Inherits(INamedTypeSymbol? type, string @namespace, string name)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (Is(current, @namespace, name)) return true;
        }

        return false;
    }

    /// <summary>The instance properties and fields a type is validated by, its own first and then those of its base classes.</summary>
    public static IEnumerable<ISymbol> Members(INamedTypeSymbol type)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var current = type; current is { SpecialType: not SpecialType.System_Object }; current = current.BaseType)
        {
            foreach (var member in DeclaredMembers(current))
            {
                if (seen.Add(member.Name)) yield return member;
            }
        }
    }

    /// <summary>The instance properties and fields a type declares itself.</summary>
    public static IEnumerable<ISymbol> DeclaredMembers(INamedTypeSymbol type)
    {
        foreach (var member in type.GetMembers())
        {
            var candidate = member switch
            {
                IPropertySymbol { IsStatic: false, IsIndexer: false, GetMethod: not null, Name: not "EqualityContract" } => true,
                IFieldSymbol { IsStatic: false, IsConst: false, IsImplicitlyDeclared: false } => true,
                _ => false,
            };
            if (candidate) yield return member;
        }
    }

    public static ITypeSymbol TypeOf(ISymbol member) => member switch
    {
        IPropertySymbol property => property.Type,
        IFieldSymbol field => field.Type,
        IParameterSymbol parameter => parameter.Type,
        _ => throw new ArgumentOutOfRangeException(nameof(member)),
    };

    /// <summary>
    ///     The attributes of a member, with those of the primary constructor parameter it comes from: on a record, an attribute with no target
    ///     goes to the parameter.
    /// </summary>
    public static IEnumerable<AttributeData> AttributesOf(ISymbol member)
    {
        foreach (var attribute in member.GetAttributes())
        {
            yield return attribute;
        }

        if (member is not IPropertySymbol property || PrimaryParameter(property) is not { } parameter) yield break;
        foreach (var attribute in parameter.GetAttributes())
        {
            yield return attribute;
        }
    }

    /// <summary>The attributes of a member that the generator reads: none, unless the type that declares the member says <c>[Validate]</c>.</summary>
    public static List<AttributeData> RelevantAttributesOf(ISymbol member) =>
        IsValidated(member.ContainingType) ? [.. AttributesOf(member).Where(static z => IsRelevant(z.AttributeClass))] : [];

    /// <summary>
    ///     Whether a type says <c>[Validate]</c>, or a class it derives from does: only then are the attributes of the members it declares
    ///     rules.
    /// </summary>
    public static bool IsValidated(INamedTypeSymbol? type)
    {
        for (var current = type; current is { SpecialType: not SpecialType.System_Object }; current = current.BaseType)
        {
            if (!current.MayHave("Validate")) continue;
            foreach (var attribute in current.GetAttributes())
            {
                if (IsValidate(attribute.AttributeClass)) return true;
            }
        }

        return false;
    }

    /// <summary>Whether a member carries one of LaunchPad's own rule attributes, which mean nothing but a rule.</summary>
    public static bool HasLaunchPadRule(ISymbol member) =>
        AttributesOf(member).Any(static z => IsRuleAttribute(z.AttributeClass) || IsValidateNested(z.AttributeClass) || IsValidateWith(z.AttributeClass));

    /// <summary>Whether a member says how its own type is validated: <c>[ValidateNested]</c>, <c>[ValidateWith]</c> or <c>[SkipValidation]</c>.</summary>
    public static bool DecidesNestedValidation(ISymbol member) => AttributesOf(member).Any(static z => DecidesNestedValidation(z.AttributeClass));

    public static IParameterSymbol? PrimaryParameter(IPropertySymbol property)
    {
        foreach (var constructor in property.ContainingType.InstanceConstructors)
        {
            if (constructor.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not TypeDeclarationSyntax) continue;
            foreach (var parameter in constructor.Parameters)
            {
                if (parameter.Name == property.Name && SymbolEqualityComparer.Default.Equals(parameter.Type, property.Type)) return parameter;
            }
        }

        return null;
    }

    /// <summary>Whether a type has rules: it says <c>[Validate]</c> and a member of it carries one, or is validated with a validator of its own.</summary>
    public static bool HasRules(ITypeSymbol? type) =>
        type is INamedTypeSymbol { SpecialType: SpecialType.None, TypeKind: TypeKind.Class or TypeKind.Struct } named
     && Members(named).Any(static member => RelevantAttributesOf(member).Count > 0);

    /// <summary>The type without the <c>?</c> of a nullable value type.</summary>
    public static ITypeSymbol Underlying(ITypeSymbol type) =>
        type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var argument] } ? argument : type;

    /// <summary>The type of the items of a collection, or <see langword="null" /> for anything that isn't one (a string is not).</summary>
    public static ITypeSymbol? ItemType(ITypeSymbol type)
    {
        if (type.SpecialType == SpecialType.System_String) return null;
        if (type is IArrayTypeSymbol array) return array.ElementType;
        foreach (var candidate in type is INamedTypeSymbol { TypeKind: TypeKind.Interface } self ? type.AllInterfaces.Insert(0, self) : type.AllInterfaces)
        {
            if (candidate.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T) return candidate.TypeArguments[0];
        }

        return null;
    }

    public static bool CanBeNull(ITypeSymbol type) => type.IsReferenceType || type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
}

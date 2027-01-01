using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

/// <summary>
///     The project settings the generator reads (the LaunchPadPrimitives* MSBuild properties).
/// </summary>
internal sealed record PrimitiveSettings(bool Trim, bool NotEmpty, int MaxLength, string? ExceptionType)
{
    public static PrimitiveSettings Read(AnalyzerConfigOptions options)
    {
        static string? Get(AnalyzerConfigOptions options, string name) =>
            options.TryGetValue("build_property." + name, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

        var exceptionType = Get(options, "LaunchPadPrimitivesExceptionType");
        return new(
            string.Equals(Get(options, "LaunchPadPrimitivesTrim"), "true", StringComparison.OrdinalIgnoreCase),
            string.Equals(Get(options, "LaunchPadPrimitivesNotEmpty"), "true", StringComparison.OrdinalIgnoreCase),
            int.TryParse(Get(options, "LaunchPadPrimitivesMaxLength"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var max) && max > 0 ? max : 4096,
            exceptionType is null ? null : exceptionType.StartsWith("global::", StringComparison.Ordinal) ? exceptionType : "global::" + exceptionType
        );
    }

    /// <summary>
    ///     Applies the settings to a model read without them: <see cref="PrimitiveReader.Read" /> leaves out what only the project's settings
    ///     decide, so the model of a declaration can be read once in the syntax transform and the settings combined in after.
    /// </summary>
    public PrimitiveModel Apply(PrimitiveModel model) =>
        model with
        {
            Strings = model.Strings is { } strings
                ? strings with
                {
                    Trim = strings.Trim || Trim,
                    NotEmpty = strings.NotEmpty ?? ( NotEmpty ? new("EMPTY", null) : null ),
                    MaxLength = strings.MaxLength ?? MaxLength,
                }
                : null,
            ExceptionType = ExceptionType,
        };
}

/// <summary>
///     Reads a domain primitive's declaration and attributes into a <see cref="PrimitiveModel" />.
/// </summary>
/// <remarks>
///     What the kinds are is in <see cref="PrimitiveKinds" /> and <see cref="KindDefaults" />. Each part of the model has a reader:
///     <see cref="PrimitiveValue" />, <see cref="StringRulesReader" />, <see cref="RangeReader" />, <see cref="ValueObjectReader" /> and
///     <see cref="SmartEnumReader" />. One that finds a mistake reports it, and there is no model.
/// </remarks>
internal static class PrimitiveReader
{
    public const string Namespace = "Rocket.Surgery.LaunchPad.Primitives";
    private const string PrimitiveAttribute = "PrimitiveAttribute";
    private const string RuleAttribute = "PrimitiveRuleAttribute";

    /// <summary>
    ///     Whether the attribute is a primitive attribute (derives from PrimitiveAttribute) — the kind of a domain primitive.
    /// </summary>
    public static bool IsPrimitiveAttribute(INamedTypeSymbol? attribute) => DerivesFrom(attribute, PrimitiveAttribute);

    /// <summary>Whether a type may have a primitive attribute, by the names of the attributes that are written on it.</summary>
    public static bool MayBePrimitive(INamedTypeSymbol type) => type.MayHave(static name => PrimitiveKinds.ShapeOf(name) is { });

    /// <summary>
    ///     Whether the attribute is a rule (derives from PrimitiveRuleAttribute).
    /// </summary>
    public static bool IsRuleAttribute(INamedTypeSymbol? attribute) => DerivesFrom(attribute, RuleAttribute);

    private static bool DerivesFrom(INamedTypeSymbol? type, string name)
    {
        for (var current = type?.BaseType; current is not null; current = current.BaseType)
        {
            if (current.Name == name && current.ContainingNamespace?.ToDisplayString() == Namespace) return true;
        }

        return false;
    }

    /// <summary>
    ///     The kind of a primitive attribute: its name without "Attribute" (<c>Email</c>, <c>NumericPrimitive</c>).
    /// </summary>
    public static string KindOf(INamedTypeSymbol attribute) =>
        attribute.Name.EndsWith("Attribute", StringComparison.Ordinal) ? attribute.Name[..^"Attribute".Length] : attribute.Name;

    public static (PrimitiveModel? Model, EquatableArray<DiagnosticInfo> Diagnostics) Read(
        INamedTypeSymbol type,
        TypeDeclarationSyntax declaration,
        AttributeData primitive,
        Compilation compilation,
        CancellationToken cancellationToken
    )
    {
        var diagnostics = ImmutableArray.CreateBuilder<DiagnosticInfo>();
        var location = declaration.Identifier.GetLocation();
        var model = CanComplete(type, declaration, primitive, location, diagnostics, cancellationToken) && PrimitiveKinds.ShapeOf(KindOf(primitive.AttributeClass!)) is { } shape
            ? ReadShape(new(type, primitive, shape, location, compilation, diagnostics), cancellationToken)
            : null;
        return (model, diagnostics.ToImmutable());
    }

    // Whether the generator can write another part of the declaration.
    private static bool CanComplete(
        INamedTypeSymbol type,
        TypeDeclarationSyntax declaration,
        AttributeData primitive,
        Location location,
        ImmutableArray<DiagnosticInfo>.Builder diagnostics,
        CancellationToken cancellationToken
    )
    {
        string[] kinds = [.. type.GetAttributes().Where(static z => IsPrimitiveAttribute(z.AttributeClass)).Select(static z => KindOf(z.AttributeClass!))];
        if (kinds.Length > 1)
        {
            diagnostics.Add(DiagnosticInfo.Create(GeneratorDiagnostics.MoreThanOnePrimitiveAttribute, location, type.Name, string.Join(", ", kinds)));
            return false;
        }

        // The shape is the analyzers' (LPAD2001-LPAD2003, LPAD2019): a type that is not a partial record is left alone.
        if (!declaration.Modifiers.Any(SyntaxKind.PartialKeyword) || !HasShape(type, declaration, primitive, cancellationToken)) return false;

        // The converters are named in attributes on the type, and an attribute can't name a type nested in a generic type (CS0416).
        if (ContainingTypes.Around(type).FirstOrDefault(static z => z.IsGenericType) is not { } containing) return true;
        diagnostics.Add(DiagnosticInfo.Create(GeneratorDiagnostics.InvalidAttributeArgument, location, type.Name, $"a domain primitive can't be nested in a generic type ({containing.Name})"));
        return false;
    }

    // A smart enum is a closed partial class or a partial record struct, never a record class.
    private static bool HasShape(INamedTypeSymbol type, TypeDeclarationSyntax declaration, AttributeData primitive, CancellationToken cancellationToken)
    {
        var isSmartEnum = primitive.AttributeClass is { Name: "SmartEnumAttribute" };
        return declaration is ClassDeclarationSyntax ? isSmartEnum && SmartEnumSyntax.IsClosed(type, cancellationToken) : !isSmartEnum || type.IsValueType;
    }

    private static PrimitiveModel? ReadShape(DeclaredPrimitive declaration, CancellationToken cancellationToken)
    {
        if (PrimitiveValue.Read(declaration) is not { } value || value.GuidVersion(declaration) is not { } guidVersion) return null;

        var members = EquatableArray<MemberInfo>.Empty;
        if (declaration.Shape == PrimitiveShape.ValueObject)
        {
            if (ValueObjectReader.Read(declaration) is not { } read) return null;
            members = read;
        }

        var (enumMembers, enumData) = (EquatableArray<SmartEnumMember>.Empty, EquatableArray<SmartEnumData>.Empty);
        if (declaration.Shape == PrimitiveShape.SmartEnum)
        {
            if (new SmartEnumReader(declaration, value.Type!, cancellationToken).Read() is not { } read) return null;
            (enumMembers, enumData) = read;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var type = declaration.Type;
        return new(
            type.ContainingNamespace is { IsGlobalNamespace: false } ns ? ns.ToDisplayString() : null,
            ContainingTypes.Declarations(type),
            type.Name,
            HintNames.Of(type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), "Primitive"),
            type.IsValueType,
            declaration.Shape,
            declaration.Kind,
            value.Info,
            declaration.Error,
            declaration.Shape == PrimitiveShape.String || IsStrongIdOfText(declaration, value) ? StringRulesReader.Read(declaration) : null,
            Range(declaration, value),
            declaration.Shape == PrimitiveShape.Date ? Dates(declaration) : null,
            declaration.Kind == "Rating" ? declaration.Setting("Scale", 1) : null,
            declaration.Shape == PrimitiveShape.Numeric ? declaration.Setting("Operations", 0) : 0,
            declaration.Shape != PrimitiveShape.StrongId || declaration.Setting("RejectEmpty") is not { Value: false },
            guidVersion,
            declaration.TypesOfRules("NormalizeAttribute"),
            declaration.TypesOfRules("CustomValidatorAttribute"),
            members,
            enumMembers,
            enumData,
            declaration is { Kind: "Money", Attribute.ConstructorArguments: [{ Value: string currency }] } ? currency.Trim().ToUpperInvariant() : null,
            // the project's exception type: PrimitiveSettings.Apply
            null,
            value.Format
        );
    }

    private static bool IsStrongIdOfText(DeclaredPrimitive declaration, PrimitiveValue value) =>
        declaration.Shape == PrimitiveShape.StrongId && value.Info is { IsString: true };

    // The bounds of a [Money] are its amount's, and only its own settings set them. A text has none.
    private static RangeRule? Range(DeclaredPrimitive declaration, PrimitiveValue value) =>
        declaration.Kind == "Money" ? RangeReader.Read(declaration, ValueTypeInfo.From(declaration.Compilation.GetSpecialType(SpecialType.System_Decimal)), null)
        : declaration.Shape is PrimitiveShape.Numeric or PrimitiveShape.Date or PrimitiveShape.StrongId && value.Info is { IsString: false } number
            ? RangeReader.Read(declaration, number, declaration.Rule("PrimitiveRangeAttribute"))
        : null;

    private static DateRules Dates(DeclaredPrimitive declaration) => new(
        declaration.Kind == "BirthDate" || declaration.Setting("PastOnly") is { Value: true },
        declaration.Kind == "ExpirationDate" || declaration.Setting("FutureOnly") is { Value: true },
        declaration.Kind == "BirthDate" ? declaration.Setting("MaxAge", 150) : null,
        declaration.Kind == "BusinessDate" && declaration.Setting("AllowWeekends") is not { Value: true },
        declaration.ErrorOf("TEMPORAL", orOfKind: true)
    );

    /// <summary>
    ///     The value of a domain primitive with one value: from the interface the generator implements (a referenced assembly), or from the
    ///     primitive attribute (a type of this compilation, which the generator completes in this same run). The class of a smart enum's member
    ///     inherits the smart enum's interface, but isn't a domain primitive of its own.
    /// </summary>
    public static ITypeSymbol? PrimitiveValueOf(ITypeSymbol type, Compilation compilation)
    {
        var underlying = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;
        if (underlying is not INamedTypeSymbol named) return null;
        foreach (var candidate in named.AllInterfaces)
        {
            if (candidate is { Name: "IDomainPrimitive", TypeArguments.Length: 2 } && candidate.ContainingNamespace?.ToDisplayString() == Namespace)
                return SymbolEqualityComparer.Default.Equals(candidate.TypeArguments[0], named) ? candidate.TypeArguments[1] : null;
        }

        if (!MayBePrimitive(named) || named.GetAttributes().FirstOrDefault(z => IsPrimitiveAttribute(z.AttributeClass)) is not { AttributeClass: { } attribute } primitive) return null;
        var kind = KindOf(attribute);
        return PrimitiveKinds.ShapeOf(kind) switch
        {
            PrimitiveShape.String => compilation.GetSpecialType(SpecialType.System_String),
            PrimitiveShape.Numeric => attribute.IsGenericType ? attribute.TypeArguments[0] : PrimitiveKinds.NumericKindValue(kind, compilation),
            PrimitiveShape.StrongId or PrimitiveShape.SmartEnum => attribute.TypeArguments[0],
            PrimitiveShape.Date => PrimitiveKinds.DateKindValue(DeclaredPrimitive.Named(primitive, "Kind") is { Value: int k } ? k : 0, compilation),
            PrimitiveShape.ValueObject => null,
            null => null,
            _ => null,
        };
    }

    /// <summary>
    ///     Whether a type is a smart enum, of either form: by its primitive attribute when it is a type of this compilation, or, from a
    ///     referenced assembly (where the attributes aren't compiled), by the <c>TryFromName</c> the generator writes into every smart enum.
    /// </summary>
    public static bool IsSmartEnum(ITypeSymbol type, Compilation compilation) =>
        type is INamedTypeSymbol named
     && PrimitiveValueOf(named, compilation) is not null
     && ( named.GetAttributes().FirstOrDefault(z => IsPrimitiveAttribute(z.AttributeClass)) is { AttributeClass: { } attribute }
            ? KindOf(attribute) == "SmartEnum"
            : named.GetMembers("TryFromName").OfType<IMethodSymbol>().Any(static z => z is { IsStatic: true, DeclaredAccessibility: Accessibility.Public, Parameters: [{ Type.SpecialType: SpecialType.System_String }, { Type.SpecialType: SpecialType.System_Boolean }, { RefKind: RefKind.Out }] }) );

    /// <summary>
    ///     A C# string literal.
    /// </summary>
    public static string Literal(string value) => SymbolDisplay.FormatLiteral(value, true);
}

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

/// <summary>A domain primitive while it is read: its type and its primitive attribute, and what was reported of them. It holds symbols, so no model keeps it.</summary>
internal sealed class DeclaredPrimitive(INamedTypeSymbol type, AttributeData attribute, PrimitiveShape shape, Location location, Compilation compilation, ImmutableArray<DiagnosticInfo>.Builder diagnostics)
{
    public INamedTypeSymbol Type { get; } = type;
    public AttributeData Attribute { get; } = attribute;
    public string Kind { get; } = PrimitiveReader.KindOf(attribute.AttributeClass!);
    public PrimitiveShape Shape { get; } = shape;
    public Location Location { get; } = location;
    public Compilation Compilation { get; } = compilation;

    /// <summary>The code and message the primitive attribute gives its errors.</summary>
    public Check? Error { get; } = ReadError(attribute);

    /// <summary>The rules beside the primitive attribute.</summary>
    public AttributeData[] Rules { get; } = [.. type.GetAttributes().Where(static z => PrimitiveReader.IsRuleAttribute(z.AttributeClass))];

    public TypedConstant? Setting(string name) => Named(Attribute, name);

    public int Setting(string name, int fallback) => Setting(name) is { Value: int value } ? value : fallback;

    public bool HasRule(string name) => Rule(name) is { };

    public AttributeData? Rule(string name) => Array.Find(Rules, z => z.AttributeClass!.Name == name);

    /// <summary>The types the rules of one name have as their type argument: <c>[Normalize&lt;T&gt;]</c>.</summary>
    public EquatableArray<string> TypesOfRules(string name) =>
        Rules.Where(z => z.AttributeClass!.Name == name && z.AttributeClass.IsGenericType)
             .Select(static z => z.AttributeClass!.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
             .ToEquatableArray();

    public void NotValid(string reason) => NotValid(Location, reason);

    public void NotValid(Location at, string reason) => Report(GeneratorDiagnostics.InvalidAttributeArgument, at, reason);

    public void NotSupported(string value, string reason) => Report(GeneratorDiagnostics.UnsupportedValueType, Location, value, reason);

    public void Report(DiagnosticDescriptor descriptor, Location at, params string[] arguments) => diagnostics.Add(DiagnosticInfo.Create(descriptor, at, [Type.Name, .. arguments]));

    /// <summary>The error of a rule: what the rule says of it, else what the primitive attribute does, else a code of its own.</summary>
    public Check ErrorOf(string code, AttributeData? rule = null, bool orOfKind = false) =>
        ( rule is null ? null : ReadError(rule) ) is { } own ? Complete(own, code)
        : orOfKind && Error is { } ofKind ? Complete(ofKind, code)
        : new(code, null);

    private static Check Complete(Check error, string code) => error.Code.Length == 0 ? error with { Code = code } : error;

    public static TypedConstant? Named(AttributeData attribute, string name)
    {
        foreach (var pair in attribute.NamedArguments)
        {
            if (pair.Key == name) return pair.Value;
        }

        return null;
    }

    private static Check? ReadError(AttributeData attribute)
    {
        var code = Named(attribute, "ErrorCode") is { Value: string c } ? c : null;
        var message = Named(attribute, "ErrorMessage") is { Value: string m } ? m : null;
        return code is null && message is null ? null : new(code ?? "", message);
    }
}

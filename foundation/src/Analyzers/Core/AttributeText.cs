using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Rocket.Surgery.LaunchPad.Analyzers.Core;

/// <summary>An attribute as code, from its symbols: that of a member of another assembly, which has no syntax here.</summary>
internal static class AttributeText
{
    /// <summary>The attribute, without its brackets: <c>global::System.ComponentModel.DescriptionAttribute("The serial number")</c>.</summary>
    public static string Of(AttributeData attribute)
    {
        string[] arguments = [.. attribute.ConstructorArguments.Select(Constant), .. attribute.NamedArguments.Select(static z => Identifiers.Escape(z.Key) + " = " + Constant(z.Value))];
        var name = attribute.AttributeClass!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        return arguments.Length == 0 ? name : name + "(" + string.Join(", ", arguments) + ")";
    }

    // Of the type it has: another number could choose another constructor, and an object keeps it.
    private static string Constant(TypedConstant constant)
    {
        var type = constant.Type?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        return constant switch
        {
            { IsNull: true } => type is null ? "null" : "(" + type + ")null!",
            { Kind: TypedConstantKind.Array } => "new " + type + " { " + string.Join(", ", constant.Values.Select(Constant)) + " }",
            { Kind: TypedConstantKind.Type } => "typeof(" + ( (ITypeSymbol)constant.Value! ).ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + ")",
            { Kind: TypedConstantKind.Enum } => constant.Type!.GetMembers().OfType<IFieldSymbol>().FirstOrDefault(field => Equals(field.ConstantValue, constant.Value)) is { } member
                ? type + "." + member.Identifier()
                : "(" + type + ")(" + Convert.ToString(constant.Value, CultureInfo.InvariantCulture) + ")",
            { Type.SpecialType: SpecialType.System_Int32 or SpecialType.System_String or SpecialType.System_Boolean or SpecialType.System_Char } => constant.ToCSharpString(),
            { Value: float.NaN or double.NaN } => type + ".NaN",
            { Value: float.PositiveInfinity or double.PositiveInfinity } => type + ".PositiveInfinity",
            { Value: float.NegativeInfinity or double.NegativeInfinity } => type + ".NegativeInfinity",
            _ => "(" + type + ")(" + constant.ToCSharpString() + ( constant.Value is float ? "F" : "" ) + ")",
        };
    }
}

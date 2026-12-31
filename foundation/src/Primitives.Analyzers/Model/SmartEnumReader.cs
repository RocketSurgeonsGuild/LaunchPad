using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

/// <summary>
///     Reads the members and the data of a smart enum. A member is a <c>public static readonly</c> field of the smart enum's type, or a public
///     get-only static property with an initializer. In a closed class it is made with <c>new Member_(value, data...)</c>, where <c>Member_</c> is
///     the member's own class, named after it, which the generator writes, so it doesn't exist yet; in a record struct with
///     <c>new(value, data...)</c>. The data are the get-only properties and readonly fields the smart enum declares without an initializer, which
///     every member gives after its value.
/// </summary>
internal sealed class SmartEnumReader(DeclaredPrimitive declaration, ITypeSymbol valueType, CancellationToken cancellationToken)
{
    private readonly INamedTypeSymbol _type = declaration.Type;
    private readonly bool _isStruct = declaration.Type.IsValueType;
    private readonly List<SmartEnumMember> _members = [];
    private readonly List<SmartEnumData> _data = [];
    private readonly Dictionary<object, string> _values = [];

    /// <summary>
    ///     The members and the data, or null, with LPAD2103, LPAD2104 or LPAD2105, when a static field or property of the smart enum's type with
    ///     an initializer isn't a member, a member or a datum is named like something the generator writes, a datum's type is less accessible than
    ///     internal, a member isn't made as one is, or two members share a constant value.
    /// </summary>
    public (EquatableArray<SmartEnumMember> Members, EquatableArray<SmartEnumData> Data)? Read()
    {
        var succeeded = true;
        foreach (var symbol in _type.GetMembers())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!symbol.IsImplicitlyDeclared && !ReadSymbol(symbol, symbol.Locations.FirstOrDefault() ?? declaration.Location)) succeeded = false;
        }

        return succeeded ? (_members.ToEquatableArray(), _data.ToEquatableArray()) : null;
    }

    private bool ReadSymbol(ISymbol symbol, Location location)
    {
        switch (SmartEnumSyntax.ReadMemberDeclaration(symbol, _type, cancellationToken))
        {
            case SmartEnumSyntax.MemberDeclaration.NotOfItsType:
                return SmartEnumDataReader.Read(symbol, cancellationToken) is not { } datum || AddData(symbol, datum, location);
            case SmartEnumSyntax.MemberDeclaration.NotAMember:
                declaration.NotValid(location, $"{symbol.Name} isn't a member: a member is a public static readonly field, or a public get-only static property with an initializer");
                return false;
            case SmartEnumSyntax.MemberDeclaration.Member:
                return AddMember(symbol, location);
            case SmartEnumSyntax.MemberDeclaration.Computed:
            default:
                return true;
        }
    }

    private bool AddData(ISymbol symbol, SmartEnumData datum, Location location)
    {
        if (IsGenerated(symbol, location)) return false;
        // The class of every member of a closed smart enum takes the data in its internal constructor (CS0051).
        if (!_isStruct && SmartEnumDataReader.DataType(symbol) is var type && SmartEnumDataReader.LessAccessibleThanInternal(type, _type))
        {
            declaration.NotValid(location, $"the data of a smart enum must be of a type at least internal, as every member's class takes it ({symbol.Name} is {type.ToDisplayString()})");
            return false;
        }

        _data.Add(datum);
        return true;
    }

    private bool AddMember(ISymbol symbol, Location location)
    {
        if (IsGenerated(symbol, location)) return false;
        // The member's class is named after it, with an underscore: Pending = new Pending_(...), or new OrderStatus.Pending_(...).
        var className = _isStruct ? "" : symbol.Name + "_";
        var creation = _isStruct ? NewOfStruct(symbol, location) : NewOfClass(symbol, className, location);
        if (creation is null) return false;
        _members.Add(new(symbol.Name, className));
        return HasValueOfItsOwn(creation.ArgumentList, symbol, location);
    }

    // A member or a datum named like a member the generator writes into the smart enum (Value, Name, All...) would be declared twice: LPAD2103.
    private bool IsGenerated(ISymbol symbol, Location location)
    {
        if (!Emit.Names.IsGeneratedSmartEnumMember(symbol.Name, _type.Name, _isStruct)) return false;
        declaration.NotValid(location, $"{symbol.Name} is a name the generator writes into the smart enum, so neither a member nor its data can have it");
        return true;
    }

    private BaseObjectCreationExpressionSyntax? NewOfClass(ISymbol symbol, string className, Location location)
    {
        if (SmartEnumSyntax.Initializer(symbol, cancellationToken) is ObjectCreationExpressionSyntax creation
         && SmartEnumSyntax.IsMemberClass(creation.Type, className, _type, declaration.Compilation.GetSemanticModel(creation.SyntaxTree), cancellationToken))
        {
            return creation;
        }

        declaration.Report(GeneratorDiagnostics.SmartEnumMemberClass, location, symbol.Name);
        return null;
    }

    // A member is made with new(...) or new Size(...): anything else (an alias, `Alias = Small`) would be a member of its own with another
    // member's value, so its Name, All and FromValue would be wrong. new() with no value is the default, which is none of the members.
    private BaseObjectCreationExpressionSyntax? NewOfStruct(ISymbol symbol, Location location)
    {
        var initializer = SmartEnumSyntax.Initializer(symbol, cancellationToken);
        if (initializer is BaseObjectCreationExpressionSyntax { ArgumentList.Arguments.Count: > 0 } creation && ( creation is not ObjectCreationExpressionSyntax || IsOfType(creation) )) return creation;
        declaration.NotValid(
            location,
            initializer is null or BaseObjectCreationExpressionSyntax
                ? $"{symbol.Name} isn't made with new(value, ...), as a member is"
                : $"{symbol.Name} isn't made with new(value, ...), as a member is: an alias of another member must be a computed property ({symbol.Name} => {initializer})"
        );
        return null;
    }

    private bool IsOfType(ExpressionSyntax creation) =>
        SymbolEqualityComparer.Default.Equals(declaration.Compilation.GetSemanticModel(creation.SyntaxTree).GetTypeInfo(creation, cancellationToken).Type, _type);

    // Whether no other member was made with the same constant (LPAD2105). The value is the argument named value, else the first one without a
    // name; a member made without either isn't compared. Constants are compared as values of the smart enum's value type, so 1 and 1L are the
    // same value of a SmartEnum<long>; one that doesn't convert to it isn't compared.
    private bool HasValueOfItsOwn(ArgumentListSyntax? arguments, ISymbol symbol, Location location)
    {
        var value = arguments?.Arguments.FirstOrDefault(static z => z.NameColon is { Name.Identifier.ValueText: "value" })
                 ?? arguments?.Arguments.FirstOrDefault(static z => z.NameColon is null);
        if (value is null
         || declaration.Compilation.GetSemanticModel(value.SyntaxTree).GetConstantValue(value.Expression, cancellationToken) is not { HasValue: true, Value: { } constant }
         || ConvertConstant(constant, valueType) is not { } key)
        {
            return true;
        }

        if (_values.TryGetValue(key, out var shared))
        {
            declaration.Report(GeneratorDiagnostics.SmartEnumSharedValue, location, shared, symbol.Name);
            return false;
        }

        _values[key] = symbol.Name;
        return true;
    }

    // The CLR types a constant of a smart enum's value can be converted to.
    private static readonly Dictionary<SpecialType, Type> ConstantTypes = new()
    {
        [SpecialType.System_Boolean] = typeof(bool),
        [SpecialType.System_Char] = typeof(char),
        [SpecialType.System_SByte] = typeof(sbyte),
        [SpecialType.System_Byte] = typeof(byte),
        [SpecialType.System_Int16] = typeof(short),
        [SpecialType.System_UInt16] = typeof(ushort),
        [SpecialType.System_Int32] = typeof(int),
        [SpecialType.System_UInt32] = typeof(uint),
        [SpecialType.System_Int64] = typeof(long),
        [SpecialType.System_UInt64] = typeof(ulong),
        [SpecialType.System_Single] = typeof(float),
        [SpecialType.System_Double] = typeof(double),
        [SpecialType.System_Decimal] = typeof(decimal),
        [SpecialType.System_String] = typeof(string),
    };

    // A constant as a value of a smart enum's value type (of its underlying type, for an enum): the constant itself when the value type isn't
    // one Convert knows (Int128, Half, nint), and null when it doesn't convert.
    private static object? ConvertConstant(object constant, ITypeSymbol valueType)
    {
        var special = valueType is INamedTypeSymbol { TypeKind: TypeKind.Enum, EnumUnderlyingType: { } underlying } ? underlying.SpecialType : valueType.SpecialType;
        // A lookup, not a switch: dotnet format fills a switch over SpecialType with throwing arms (IDE0072).
        if (!ConstantTypes.TryGetValue(special, out var target)) return constant;
        // C# converts a char to a number implicitly, Convert.ChangeType doesn't: 'a' and 97 are the same double.
        if (constant is char c && target != typeof(char) && target != typeof(string)) constant = (int)c;
        try
        {
            return Convert.ChangeType(constant, target, CultureInfo.InvariantCulture);
        }
        catch (Exception e) when (e is InvalidCastException or FormatException or OverflowException)
        {
            return null;
        }
    }
}

using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Patterns;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

/// <summary>
///     Reads the rules the attributes of a type's members declare: LaunchPad's rule attributes, and the
///     <c>System.ComponentModel.DataAnnotations</c> attributes the generator compiles.
/// </summary>
/// <remarks>
///     Which method checks a rule is decided by C#: the reader binds the call the generator will write (the method the attribute's
///     <c>[ValidationRule]</c> names, with the member's value and the attribute's arguments) and takes the overload the compiler picks, its
///     code and message, and the names of its parameters for the message's placeholders.
/// </remarks>
internal sealed class RuleReader
{
    private const string Rule = "global::" + ValidationSymbols.RulesNamespace + ".Rule";
    private const string Regex = "global::System.Text.RegularExpressions.Regex";
    private const string Invariant = "global::System.Globalization.CultureInfo.InvariantCulture";

    public static ValidatedTypeResult Read(INamedTypeSymbol type, SemanticModel model, int position)
    {
        var reader = new RuleReader(type, model, position);
        var members = new List<MemberModel>();
        foreach (var member in TargetReader.InlinedMembers(type, model.Compilation))
        {
            var attributes = ValidationSymbols.RelevantAttributesOf(member);
            if (attributes.Count == 0) continue;
            if (reader.ReadMember(member, attributes) is { } read) members.Add(read);
        }

        // A type with no rules of its own may still be validated: by the rules of what it derives from, or of what it copies members from.
        var canBeValidated = !TargetReader.IsGeneric(type) && TargetReader.IsReachable(type);
        if (members.Count == 0)
        {
            var (only, onlyLocations) = canBeValidated ? LinkReader.Read(type, model.Compilation) : (null, EquatableArray<LocationModel>.Empty);
            return new(
                only is { IsEmpty: false } ? new(TargetReader.Read(type, model.Compilation.Assembly), EquatableArray<MemberModel>.Empty, only) : null,
                reader._diagnostics.ToEquatableArray(),
                onlyLocations
            );
        }

        var location = type.Locations.FirstOrDefault();
        if (TargetReader.IsGeneric(type))
        {
            reader.Report(Diagnostics.GenericType, location, type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));
            return new(null, reader._diagnostics.ToEquatableArray(), EquatableArray<LocationModel>.Empty);
        }

        if (!TargetReader.IsReachable(type))
        {
            reader.Report(Diagnostics.NotAccessible, location, "'" + type.Name + "' and the types that contain it");
            return new(null, reader._diagnostics.ToEquatableArray(), EquatableArray<LocationModel>.Empty);
        }

        var (links, locations) = LinkReader.Read(type, model.Compilation);
        return new(
            new(TargetReader.Read(type, model.Compilation.Assembly), members.ToEquatableArray(), links.IsEmpty ? null : links),
            reader._diagnostics.ToEquatableArray(),
            locations
        );
    }

    private readonly INamedTypeSymbol _type;
    private readonly SemanticModel _model;
    private readonly int _position;
    private readonly List<DiagnosticModel> _diagnostics = [];
    internal static readonly string[] first = ["value",];

    private RuleReader(INamedTypeSymbol type, SemanticModel model, int position)
    {
        _type = type;
        _model = model;
        _position = position;
    }

    // What is gathered for one member while its attributes are read.
    private sealed class MemberContext(ISymbol member, ITypeSymbol type)
    {
        public ISymbol Member { get; } = member;
        public ITypeSymbol Type { get; } = type;
        public string TypeName { get; } = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        public List<RuleModel> Rules { get; } = [];
        public List<ReadModel> Reads { get; } = [];
        public List<RegexModel> Regexes { get; } = [];
        public bool ReadsValue { get; set; }
        public NestedModel? Nested { get; set; }
    }

    // An argument of a rule: what the generated call passes, what stands in for it when the call is bound, and how the manifest states it, if it
    // does.
    private readonly record struct Argument(string Expression, string Binding, string Manifest)
    {
        // What a message shows for it, where that isn't what the call passes.
        public string? Shown { get; init; }

        public static Argument Constant(string expression, string? manifest = null) => new(expression, expression, manifest ?? expression);
    }

    private void Report(DiagnosticDescriptor descriptor, Location? location, params string[] arguments) =>
        _diagnostics.Add(DiagnosticModel.Create(descriptor, location, arguments));

    private static Location? LocationOf(AttributeData attribute) => attribute.ApplicationSyntaxReference?.GetSyntax().GetLocation();

    private static string NameOf(AttributeData attribute) =>
        attribute.AttributeClass is { } type ? type.Name.EndsWith("Attribute", StringComparison.Ordinal) ? type.Name[..^9] : type.Name : "?";

    private MemberModel? ReadMember(ISymbol member, List<AttributeData> attributes)
    {
        var accessible = member.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal
         && ( member is not IPropertySymbol { GetMethod: { } getter } || getter.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal );
        if (!accessible)
        {
            Report(Diagnostics.NotAccessible, member.Locations.FirstOrDefault(), "'" + member.Name + "'");
            return null;
        }

        var context = new MemberContext(member, ValidationSymbols.TypeOf(member));
        foreach (var attribute in attributes)
        {
            var type = attribute.AttributeClass!;
            if (ValidationSymbols.IsValidateNested(type) || ValidationSymbols.IsValidateWith(type))
            {
                ReadNested(context, attribute);
            }
            else if (ValidationSymbols.IsRuleAttribute(type))
            {
                ReadRule(context, attribute);
            }
            else
            {
                ReadDataAnnotation(context, attribute);
            }
        }

        return context.Rules.Count == 0 && context.Nested is null
            ? null
            : new(
            member.Name,
            context.Type.ToDisplayString(ValidationSymbols.Annotated),
            context.ReadsValue,
            context.Reads.ToEquatableArray(),
            context.Rules.ToEquatableArray(),
            context.Regexes.ToEquatableArray(),
            context.Nested
        );
    }

    private void ReadNested(MemberContext context, AttributeData attribute)
    {
        var item = ValidationSymbols.ItemType(context.Type);
        var target = ValidationSymbols.Underlying(item ?? context.Type);
        if (target is not INamedTypeSymbol { SpecialType: SpecialType.None, TypeKind: TypeKind.Class or TypeKind.Struct or TypeKind.Interface })
        {
            Report(
                Diagnostics.NestedNotValidatable,
                LocationOf(attribute),
                context.Member.Name,
                "its type, " + target.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat) + ", is not one a validator is written for"
            );
            return;
        }

        var named = (INamedTypeSymbol)target;
        var with = ValidationSymbols.IsValidateWith(attribute.AttributeClass) ? attribute.AttributeClass!.TypeArguments[0] as INamedTypeSymbol : null;
        context.Nested = new(
            named.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            with?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            TargetReader.IsPublic(with ?? named),
            ReferencedValidators.For(_model.Compilation).Reaches(named, with),
            item is not null,
            ValidationSymbols.CanBeNull(context.Type),
            item is not null && ValidationSymbols.CanBeNull(item)
        );
    }

    private void ReadRule(MemberContext context, AttributeData attribute)
    {
        var type = attribute.AttributeClass!;
        if (ValidationSymbols.Is(type, ValidationSymbols.RulesNamespace, "MustAttribute"))
        {
            ReadMust(context, attribute);
            return;
        }

        if (ValidationSymbols.Is(type, ValidationSymbols.RulesNamespace, "MatchesAttribute"))
        {
            if (attribute.ConstructorArguments is not [{ Value: string pattern }]) return;
            var options = Named(attribute, "Options") is { Value: int value } ? value : 0;
            AddRule(context, attribute, Rule, "MatchesInTime", [AddRegex(context, attribute, pattern, pattern, options)]);
            return;
        }

        if (RuleMethod(type) is not var (container, method))
        {
            Report(Diagnostics.InvalidArgument, LocationOf(attribute), NameOf(attribute), context.Member.Name, "the attribute has no [ValidationRule] that names the method that checks it");
            return;
        }

        var arguments = new List<Argument>();
        if (ValidationSymbols.Inherits(type, ValidationSymbols.RulesNamespace, "ComparisonRuleAttribute"))
        {
            if (Named(attribute, "Member") is { Value: string other })
            {
                if (ReadOther(context, attribute, other) is not { } read) return;
                arguments.Add(read);
            }
            else if (attribute.ConstructorArguments is [var constant])
            {
                if (Convert(context, attribute, constant) is not { } converted) return;
                arguments.Add(converted);
            }
            else
            {
                Report(Diagnostics.InvalidArgument, LocationOf(attribute), NameOf(attribute), context.Member.Name, "it needs a value, or the name of another member in Member");
                return;
            }
        }
        else
        {
            var parameters = attribute.AttributeConstructor?.Parameters ?? [];
            for (var i = 0; i < attribute.ConstructorArguments.Length; i++)
            {
                var constant = attribute.ConstructorArguments[i];
                if (i < parameters.Length && parameters[i].Type.SpecialType == SpecialType.System_Object)
                {
                    if (Convert(context, attribute, constant) is not { } converted) return;
                    arguments.Add(converted);
                }
                else
                {
                    arguments.Add(Argument.Constant(constant.ToCSharpString()));
                }
            }
        }

        AddRule(context, attribute, container, method, arguments);
    }

    private void ReadMust(MemberContext context, AttributeData attribute)
    {
        if (attribute.ConstructorArguments is not [{ Value: string name }]) return;
        var candidates = new List<IMethodSymbol>();
        for (var current = _type; current is not null; current = current.BaseType)
        {
            AddPredicates(candidates, current, name);
        }

        var conversions = _model.Compilation;
        var method = candidates.FirstOrDefault(z => z.ReturnType.SpecialType == SpecialType.System_Boolean
         && conversions.ClassifyConversion(context.Type, z.Parameters[0].Type) is { IsImplicit: true });
        if (method is null)
        {
            var reason = candidates.Any(static z => z.ReturnType.Name is "ValueTask" or "Task")
                ? "'" + name + "' is asynchronous, which an attribute can't declare yet: declare the rule with MustAsync in a Validate function"
                : "'" + _type.Name + "' has no method '" + name + "' that takes the member's value and returns bool";
            Report(Diagnostics.InvalidArgument, LocationOf(attribute), NameOf(attribute), context.Member.Name, reason);
            return;
        }

        if (method.DeclaredAccessibility is not ( Accessibility.Public or Accessibility.Internal ))
        {
            Report(Diagnostics.NotAccessible, LocationOf(attribute), "'" + name + "'");
            return;
        }

        string check;
        if (method.IsStatic)
        {
            check = method.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + "." + method.Name + "(value)";
        }
        else
        {
            context.ReadsValue = true;
            check = "instance." + method.Name + "(value)";
        }

        context.Rules.Add(Finish(attribute, new(check, "Must", "{Name} is not valid", "Error", EquatableArray<ArgumentModel>.Empty, "Must(" + name + ")"), []));
    }

    private static void AddPredicates(List<IMethodSymbol> candidates, INamedTypeSymbol type, string name) =>
        candidates.AddRange(type.GetMembers(name).OfType<IMethodSymbol>().Where(static z => z.Parameters.Length == 1));

    private void ReadDataAnnotation(MemberContext context, AttributeData attribute)
    {
        var arguments = attribute.ConstructorArguments;
        switch (attribute.AttributeClass!.Name)
        {
            case "RequiredAttribute":
                var allowEmpty = Named(attribute, "AllowEmptyStrings") is { Value: true };
                AddRule(context, attribute, Rule, context.Type.SpecialType == SpecialType.System_String && !allowEmpty ? "NotEmpty" : "NotNull", []);
                break;
            case "StringLengthAttribute" when arguments is [{ Value: int longest }]:
                if (Named(attribute, "MinimumLength") is { Value: int and > 0 and var shortest })
                {
                    AddRule(context, attribute, Rule, "Length", [Number(shortest), Number(longest)]);
                }
                else
                {
                    AddRule(context, attribute, Rule, "MaxLength", [Number(longest)]);
                }

                break;
            case "MaxLengthAttribute":
                // No length, or -1, is "the most the database allows": nothing to check.
                if (arguments is [{ Value: int and >= 0 and var most }]) AddRule(context, attribute, Rule, "MaxLength", [Number(most)]);
                break;
            case "MinLengthAttribute" when arguments is [{ Value: int least }]:
                AddRule(context, attribute, Rule, "MinLength", [Number(least)]);
                break;
            case "LengthAttribute" when arguments is [{ Value: int from }, { Value: int to }]:
                AddRule(context, attribute, Rule, "Length", [Number(from), Number(to)]);
                break;
            case "RangeAttribute" when arguments is [var low, var high]:
                if (Convert(context, attribute, low) is not { } lower || Convert(context, attribute, high) is not { } upper) break;
                var minimumIsExclusive = Named(attribute, "MinimumIsExclusive") is { Value: true };
                var maximumIsExclusive = Named(attribute, "MaximumIsExclusive") is { Value: true };
                if (minimumIsExclusive == maximumIsExclusive)
                {
                    AddRule(context, attribute, Rule, minimumIsExclusive ? "ExclusiveBetween" : "InclusiveBetween", [lower, upper]);
                }
                else
                {
                    AddRule(context, attribute, Rule, minimumIsExclusive ? "GreaterThan" : "GreaterThanOrEqualTo", [lower]);
                    AddRule(context, attribute, Rule, maximumIsExclusive ? "LessThan" : "LessThanOrEqualTo", [upper]);
                }

                break;
            case "RangeAttribute":
                Unsupported(context, attribute, "a range of a type and two strings is converted through reflection; use [InclusiveBetween], which parses its strings at build time");
                break;
            case "RegularExpressionAttribute" when arguments is [{ Value: string pattern }]:
                // The attribute matches the whole value.
                AddRule(context, attribute, Rule, "MatchesInTime", [AddRegex(context, attribute, pattern, "^(?:" + pattern + ")$", 0)]);
                break;
            case "EmailAddressAttribute":
                AddRule(context, attribute, Rule, "EmailAddress", []);
                break;
            case "UrlAttribute":
                AddRule(context, attribute, Rule, "Url", []);
                break;
            case "CompareAttribute" when arguments is [{ Value: string other }]:
                if (ReadOther(context, attribute, other) is { } read) AddRule(context, attribute, Rule, "Equal", [read]);
                break;
            default:
                Unsupported(context, attribute, "use a LaunchPad rule attribute, or [Must] with a method of the type");
                break;
        }
    }

    private void Unsupported(MemberContext context, AttributeData attribute, string reason) =>
        Report(Diagnostics.UnsupportedDataAnnotation, LocationOf(attribute), NameOf(attribute), context.Member.Name, reason);

    private static Argument Number(int value) => Argument.Constant(value.ToString(CultureInfo.InvariantCulture));

    private static TypedConstant? Named(AttributeData attribute, string name)
    {
        foreach (var argument in attribute.NamedArguments)
        {
            if (argument.Key == name) return argument.Value;
        }

        return null;
    }

    private static (string Container, string Method)? RuleMethod(INamedTypeSymbol attribute)
    {
        for (var current = attribute; current is not null; current = current.BaseType)
        {
            foreach (var candidate in current.GetAttributes())
            {
                if (ValidationSymbols.Is(candidate.AttributeClass, ValidationSymbols.RulesNamespace, "ValidationRuleAttribute")
                 && candidate.ConstructorArguments is [{ Value: INamedTypeSymbol container }, { Value: string method }])
                {
                    return (container.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), method);
                }
            }
        }

        return null;
    }

    // A Regex that matches what the published pattern matches, and the published pattern for the manifest: none where it can't be written.
    private Argument AddRegex(MemberContext context, AttributeData attribute, string written, string pattern, int options)
    {
        var published = PublishedPattern.Read(pattern, (RegexOptions)options);
        // A warning or information is not something a schema states.
        if (published.Problem is { } problem && Named(attribute, "Severity") is not { Value: int and not 0 })
            Report(Diagnostics.PatternNotPublished, LocationOf(attribute), written, context.Member.Name, problem);
        var field = context.Member.Name + "Pattern" + ( context.Regexes.Count == 0 ? "" : context.Regexes.Count.ToString(CultureInfo.InvariantCulture) );
        context.Regexes.Add(
            new(field, SymbolDisplay.FormatLiteral(published.Checked, true), "(global::System.Text.RegularExpressions.RegexOptions)" + ( (int)published.Options ).ToString(CultureInfo.InvariantCulture))
        );
        return new(field, "default(" + Regex + ")", published.Text is { } text ? SymbolDisplay.FormatLiteral(text, true) : "");
    }

    private Argument? ReadOther(MemberContext context, AttributeData attribute, string name)
    {
        if (ValidationSymbols.Members(_type).FirstOrDefault(z => z.Name == name) is not { } other || other.Name == context.Member.Name)
        {
            Report(Diagnostics.InvalidArgument, LocationOf(attribute), NameOf(attribute), context.Member.Name, "'" + _type.Name + "' has no other member '" + name + "' to compare it with");
            return null;
        }

        var type = ValidationSymbols.TypeOf(other);
        var parameter = "other" + other.Name;
        if (context.Reads.All(z => z.Name != other.Name)) context.Reads.Add(new(other.Name, parameter, type.ToDisplayString(ValidationSymbols.Annotated)));
        // A message names the member: its value may be a password.
        return new(parameter, "default(" + type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + ")", other.Name) { Shown = SymbolDisplay.FormatLiteral(other.Name, true) };
    }

    // A constant an attribute takes as an object, as the member's type: a string is parsed, a number is converted.
    private Argument? Convert(MemberContext context, AttributeData attribute, TypedConstant constant)
    {
        var target = ValidationSymbols.Underlying(context.Type);
        var targetName = target.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        if (constant.IsNull || constant.Kind == TypedConstantKind.Array)
        {
            Report(Diagnostics.InvalidArgument, LocationOf(attribute), NameOf(attribute), context.Member.Name, "it is compared with one value, which can't be null");
            return null;
        }

        var literal = constant.ToCSharpString();
        if (constant.Value is string text && target.SpecialType is not ( SpecialType.System_String or SpecialType.System_Object ))
        {
            var parses = target
                        .GetMembers("Parse")
                        .OfType<IMethodSymbol>()
                        .Any(static z => z is { IsStatic: true, Parameters: [{ Type.SpecialType: SpecialType.System_String }, { Type.Name: "IFormatProvider" }] });
            if (!parses)
            {
                Report(
                    Diagnostics.InvalidArgument,
                    LocationOf(attribute),
                    NameOf(attribute),
                    context.Member.Name,
                    literal + " can't be read as a " + target.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat) + ", which has no Parse(string, IFormatProvider)"
                );
                return null;
            }

            _ = text;
            return new(targetName + ".Parse(" + literal + ", " + Invariant + ")", "default(" + targetName + ")", literal);
        }

        if (constant.Kind == TypedConstantKind.Enum && constant.Type is { } enumType)
        {
            var value = System.Convert.ToString(constant.Value, CultureInfo.InvariantCulture);
            return Argument.Constant("(" + enumType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + ")(" + value + ")", literal);
        }

        return IsNumber(target.SpecialType) && constant.Type is { } constantType && IsNumber(constantType.SpecialType)
            ? Argument.Constant("(" + targetName + ")(" + literal + ")", literal)
            : Argument.Constant(literal);
    }

    private static bool IsNumber(SpecialType type) => type is >= SpecialType.System_SByte and <= SpecialType.System_Double;

    private void AddRule(MemberContext context, AttributeData attribute, string container, string method, IReadOnlyList<Argument> arguments)
    {
        var bound = RuleBinder.Bind(
            _model,
            _position,
            container,
            method,
            new[] { "default(" + context.TypeName + ")", }.Concat(arguments.Select(static z => z.Binding)),
            out var found
        );
        if (bound is null)
        {
            var reason = found
                ? method + " is not a method that returns bool"
                : "no " + container.Replace("global::", "") + "." + method + " takes that type"
                + ( arguments.Count == 0 ? "" : " with " + string.Join(", ", arguments.Select(static z => z.Manifest)) );
            Report(
                Diagnostics.RuleDoesNotApply,
                LocationOf(attribute),
                NameOf(attribute),
                context.Member.Name,
                context.Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                reason
            );
            return;
        }

        var code = bound.Code;
        var message = bound.Message;
        var placeholders = new List<ArgumentModel>();
        for (var i = 0; i < arguments.Count && i < bound.Placeholders.Count; i++)
        {
            // A pattern is not something a message shows.
            if (arguments[i].Binding == "default(" + Regex + ")") continue;
            placeholders.Add(new(bound.Placeholders[i], arguments[i].Shown ?? arguments[i].Expression));
        }

        var check = container + "." + method + "(" + string.Join(", ", first.Concat(arguments.Select(static z => z.Expression))) + ")";
        var stated = arguments.Select(static z => z.Manifest).Where(static z => z.Length > 0).ToArray();
        var manifest = stated.Length == 0 ? code : code + "(" + string.Join(", ", stated) + ")";
        context.Rules.Add(Finish(attribute, new(check, code, message, "Error", placeholders.ToEquatableArray(), manifest), placeholders));
    }

    // The code, message and severity the attribute gives the rule in place of its own.
    private static RuleModel Finish(AttributeData attribute, RuleModel rule, IReadOnlyList<ArgumentModel> placeholders)
    {
        if (Named(attribute, "Code") is { Value: string code }) rule = rule with { Code = code, };
        if (Named(attribute, "Message") is { Value: string message }) rule = rule with { Message = message, };
        if (Named(attribute, "Severity") is { Value: int severity })
        {
            rule = rule with { Severity = severity switch { 1 => "Warning", 2 => "Info", _ => "Error", }, };
        }

        // A warning doesn't reject the value: the manifest says so, and a schema leaves the rule out.
        if (rule.Severity != "Error") rule = rule with { Manifest = "when " + rule.Manifest, };

        // A DataAnnotations message numbers its placeholders: the member's name, then the attribute's arguments.
        if (Named(attribute, "ErrorMessage") is { Value: string errorMessage })
        {
            errorMessage = errorMessage.Replace("{0}", "{Name}");
            for (var i = 0; i < placeholders.Count; i++)
            {
                errorMessage = errorMessage.Replace("{" + ( i + 1 ).ToString(CultureInfo.InvariantCulture) + "}", "{" + placeholders[i].Name + "}");
            }

            rule = rule with { Message = errorMessage, };
        }

        return rule;
    }
}

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Patterns;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

/// <summary>
///     Reads a function validator (<c>static void Validate(IValidationBuilder&lt;T&gt; v, ...)</c>) or the <c>Validate</c> of a class validator
///     (an <c>IValidatorDefinition&lt;T&gt;</c>), and writes the rule methods it stands for.
/// </summary>
/// <remarks>
///     <para>
///         The body is a list of calls on the builder. Each chain is about one member (or the whole value), and becomes part of that member's
///         rule method. The method is written into the type that contains the function, so what the lambdas name resolves as it does where
///         they are written: each lambda is copied as a local function, with its own parameters, and called with the value being validated.
///     </para>
///     <para>
///         The names the generated method uses start with two underscores, so they can't meet the names a lambda uses.
///     </para>
/// </remarks>
internal sealed class FunctionReader
{
    private const string Runtime = "global::" + ValidationSymbols.RuntimeNamespace;
    private const string Sink = "__sink";

    public static ContributorResult? Read(MethodDeclarationSyntax syntax, SemanticModel model, CancellationToken cancellationToken)
    {
        // The declaration of IValidatorDefinition<T>.Validate itself, or an abstract one, declares no rules.
        if (syntax.Body is null && syntax.ExpressionBody is null) return null;
        if (TargetType(model.GetDeclaredSymbol(syntax, cancellationToken)) is null) return null;

        var completed = GeneratedParts.Complete(syntax, model, cancellationToken);
        if (completed.GetDeclaredSymbol(syntax, cancellationToken) is not { } method || TargetType(method) is not { } targetType) return null;

        var reader = new FunctionReader(syntax, completed, method);
        var result = reader.Read(targetType);
        return new(
            result,
            reader._diagnostics.ToEquatableArray(),
            syntax.SyntaxTree.FilePath + ":" + syntax.SpanStart.ToString("D10", CultureInfo.InvariantCulture),
            reader._includeLocations.ToEquatableArray()
        );
    }

    // The type a method declares rules for, or null when it isn't a function validator.
    private static ITypeSymbol? TargetType(IMethodSymbol? method) =>
        method is { Name: "Validate", ReturnsVoid: true, Parameters: [{ Type: INamedTypeSymbol { TypeArguments: [var target] } builder }, ..] }
     && ValidationSymbols.Is(builder.OriginalDefinition, ValidationSymbols.RuntimeNamespace, "IValidationBuilder")
            ? target
            : null;

    private readonly MethodDeclarationSyntax _syntax;
    private readonly SemanticModel _model;
    private readonly IMethodSymbol _method;
    private readonly List<DiagnosticModel> _diagnostics = [];
    private readonly List<MemberBuilder> _members = [];
    private readonly List<string> _fields = [];
    private readonly List<InheritLinkModel> _includes = [];
    private readonly List<LocationModel> _includeLocations = [];
    private INamedTypeSymbol? _target;
    private string _prefix = "";
    private string _file = "";
    private int _locals;

    private FunctionReader(MethodDeclarationSyntax syntax, SemanticModel model, IMethodSymbol method)
    {
        _syntax = syntax;
        _model = model;
        _method = method;
    }

    // The rule method of one member, as it is written.
    private sealed class MemberBuilder(string member, string type, string method)
    {
        public string Member { get; } = member;
        public string Type { get; } = type;
        public string Method { get; } = method;
        public StringBuilder Body { get; } = new();
        public StringBuilder Finds { get; } = new();
        public List<string> Manifest { get; } = [];
        public bool IsAsync { get; set; }
        public bool ReadsValue { get; set; }
        public NestedModel? Nested { get; set; }
        public int Functions { get; set; }
    }

    // A condition a group of rules is under: v.When(x => ..., v => { ... }).
    private sealed record Condition(ExpressionSyntax Expression, bool Negate, string Instance);

    // Where a statement is read: the builder's name, the value its lambdas are about, and, inside EnsureEach, the method being written and what finds
    // the collections of an item for a form.
    private sealed record Scope(string Builder, string Instance, ITypeSymbol Model, IReadOnlyList<Condition> Conditions, MemberBuilder? Into, string Indent, StringBuilder? Finds = null);

    // One rule of a chain, before the chain is written.
    private sealed class RuleBuilder
    {
        public string Check { get; set; } = "";
        public bool IsAsync { get; set; }
        public string Code { get; set; } = "";
        public string Message { get; set; } = "";
        public string Severity { get; set; } = "Error";
        public List<(string Name, string Expression)> Placeholders { get; } = [];
        public List<string> Conditions { get; } = [];
        public string Manifest { get; set; } = "";
        public (ExpressionSyntax Expression, string Pattern, string Problem)? NotPublished { get; set; }
    }

    private void Report(DiagnosticDescriptor descriptor, SyntaxNode? node, params string[] arguments) =>
        _diagnostics.Add(DiagnosticModel.Create(descriptor, node?.GetLocation(), arguments));

    private void NotUnderstood(SyntaxNode node, string reason) => Report(Diagnostics.CallNotUnderstood, node, reason);

    private ContributorModel? Read(ITypeSymbol targetType)
    {
        var container = _method.ContainingType;
        var isClass = !_method.IsStatic
         && _method.Parameters.Length == 1
         && container.AllInterfaces.Any(
                z => ValidationSymbols.Is(z.OriginalDefinition, ValidationSymbols.RuntimeNamespace, "IValidatorDefinition")
                 && SymbolEqualityComparer.Default.Equals(z.TypeArguments[0], targetType)
            );
        var location = _syntax.Identifier;
        if (!isClass && !_method.IsStatic)
        {
            _diagnostics.Add(
                DiagnosticModel.Create(
                    Diagnostics.CallNotUnderstood,
                    location.GetLocation(),
                    "Validate declares rules only as a static method that takes its dependencies as parameters, or as the Validate of a class that implements IValidatorDefinition<T>"
                )
            );
            return null;
        }

        var containers = TargetReader.Containers(container);
        var partial = containers.All(
            static z => z.DeclaringSyntaxReferences.Any(static r => r.GetSyntax() is TypeDeclarationSyntax t && t.Modifiers.Any(SyntaxKind.PartialKeyword))
        );
        if (!partial || TargetReader.IsGeneric(container) || !TargetReader.IsReachable(container) || ( isClass && container.TypeKind != TypeKind.Class ))
        {
            _diagnostics.Add(DiagnosticModel.Create(Diagnostics.MustBePartial, location.GetLocation(), container.Name));
            return null;
        }

        var targetName = targetType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
        if (targetType is not INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct or TypeKind.Interface } target)
        {
            _diagnostics.Add(
                DiagnosticModel.Create(Diagnostics.TargetNotSupported, location.GetLocation(), targetName, "which is not a class, a struct, a record or an interface")
            );
            return null;
        }

        // LaunchPad's own validator of every received request runs the event's, whatever else is registered.
        if (target.AllInterfaces.Any(static z => z is { Name: "IReceivedEvent" } && z.ContainingNamespace.ToDisplayString() == "Rocket.Surgery.LaunchPad.Events"))
        {
            _diagnostics.Add(
                DiagnosticModel.Create(Diagnostics.TargetNotSupported, location.GetLocation(), targetName, "which is the request of a received event; declare them for the event itself")
            );
            return null;
        }

        _target = target;
        var foreign = !SymbolEqualityComparer.Default.Equals(target.ContainingAssembly, _model.Compilation.Assembly);
        if (TargetReader.IsGeneric(target))
        {
            _diagnostics.Add(DiagnosticModel.Create(Diagnostics.GenericType, location.GetLocation(), targetName));
            return null;
        }

        if (foreign ? !_model.Compilation.IsSymbolAccessibleWithin(target, _model.Compilation.Assembly) : !TargetReader.IsReachable(target))
        {
            _diagnostics.Add(DiagnosticModel.Create(Diagnostics.NotAccessible, location.GetLocation(), "'" + target.Name + "' and the types that contain it"));
            return null;
        }

        // Two Validate functions of one container for the same type, or for types of the same name in two namespaces: the methods of the second one
        // are numbered. The file is named after the type, which another function for a type of the same name doesn't change.
        var targetIdentifier = TargetReader.Identifier(target);
        var siblings = container
                      .GetMembers("Validate")
                      .OfType<IMethodSymbol>()
                      .Where(z => z.Parameters is [{ Type: INamedTypeSymbol { TypeArguments: [INamedTypeSymbol validated] } builder }, ..]
                               && SymbolEqualityComparer.Default.Equals(builder.OriginalDefinition, _method.Parameters[0].Type.OriginalDefinition)
                               && TargetReader.Identifier(validated) == targetIdentifier)
                      .ToList();
        var ordinal = siblings.FindIndex(z => SymbolEqualityComparer.Default.Equals(z, _method));
        _file = HintNames.Of(
            container.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            "Validate" + targetIdentifier,
            siblings.Where(z => SymbolEqualityComparer.Default.Equals(Validated(z), target)).TakeWhile(z => !SymbolEqualityComparer.Default.Equals(z, _method)).Count() + 1,
            target.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
        );
        _prefix = "Validate" + targetIdentifier + ( ordinal > 0 ? "_" + ( ordinal + 1 ).ToString(CultureInfo.InvariantCulture) : "" );

        var scope = new Scope(_method.Parameters[0].Name, "__instance", target, [], null, "");
        if (_syntax.ExpressionBody is { } expressionBody)
        {
            ReadStatement(expressionBody.Expression, scope);
        }
        else if (_syntax.Body is { } body)
        {
            ReadStatements(body.Statements, scope);
        }

        if (_members.Count == 0 && _includes.Count == 0) return null;

        // A request of this compilation is looked at where it is declared, with every rule it has: one that derives from the abstract
        // request or the interface this function is for as well.
        if (foreign && !target.IsAbstract && ValidatedResponses.Unanswered(target, location.GetLocation()) is { } unanswered) _diagnostics.Add(unanswered);

        var tree = _syntax.SyntaxTree;
        var namespaces = _syntax.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Reverse().ToList();
        var @namespace = TargetReader.NamespaceOf(container);
        return new(
            TargetReader.Read(target, _model.Compilation.Assembly),
            container.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            isClass,
            containers.All(static z => z.DeclaredAccessibility == Accessibility.Public),
            _file,
            ( (CompilationUnitSyntax)tree.GetRoot() ).Usings.Where(static z => z.GlobalKeyword.IsKind(SyntaxKind.None)).Select(static z => z.ToString()).ToEquatableArray(),
            @namespace,
            namespaces.SelectMany(static z => z.Usings).Select(static z => z.ToString()).ToEquatableArray(),
            containers.Select(Declaration).ToEquatableArray(),
            _method
               .Parameters.Skip(1)
               .Select(
                    static z => new DependencyModel(
                        z.Type.ToDisplayString(ValidationSymbols.Annotated),
                        Identifiers.Escape(z.Name),
                        z.Type is { Name: "CancellationToken", ContainingNamespace: { Name: "Threading", ContainingNamespace.Name: "System" } },
                        TargetReader.IsPublic(z.Type)
                    )
                )
               .ToEquatableArray(),
            _members
               .Select(
                    static z => new ContributedMemberModel(z.Member, z.Type, z.Method, z.IsAsync, z.ReadsValue, z.Body.ToString(), z.Manifest.ToEquatableArray(), z.Nested, z.Finds.ToString())
                )
               .ToEquatableArray(),
            _fields.ToEquatableArray(),
            foreign ? LinkReader.ReadForeign(target, _model.Compilation) : null,
            _includes.ToEquatableArray()
        );
    }

    private static string Declaration(INamedTypeSymbol type)
    {
        var keyword = type switch
        {
            { IsRecord: true, TypeKind: TypeKind.Struct } => "record struct",
            { IsRecord: true } => "record",
            { TypeKind: TypeKind.Struct } => "struct",
            { TypeKind: TypeKind.Interface } => "interface",
            _ => "class",
        };
        return "partial " + keyword + " " + type.Identifier();
    }

    private void ReadStatements(IEnumerable<StatementSyntax> statements, Scope scope)
    {
        foreach (var statement in statements)
        {
            if (statement is ExpressionStatementSyntax expression)
            {
                ReadStatement(expression.Expression, scope);
            }
            else
            {
                Report(Diagnostics.StatementNotAllowed, statement, scope.Builder);
            }
        }
    }

    private void ReadStatement(ExpressionSyntax expression, Scope scope)
    {
        var calls = new List<InvocationExpressionSyntax>();
        var current = expression;
        while (current is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access, } invocation)
        {
            calls.Insert(0, invocation);
            current = access.Expression;
        }

        if (calls.Count == 0 || current is not IdentifierNameSyntax root || root.Identifier.ValueText != scope.Builder)
        {
            Report(Diagnostics.StatementNotAllowed, expression, scope.Builder);
            return;
        }

        var first = calls[0];
        var name = NameOf(first);
        var arguments = first.ArgumentList.Arguments;
        switch (name)
        {
            case "Ensure" when arguments.Count == 1:
                if (ReadSelector(arguments[0].Expression) is var (member, type)) ReadChain(member, type, [.. calls.Skip(1)], scope, false);
                break;
            case "EnsureEach" when arguments.Count == 1:
                if (ReadSelector(arguments[0].Expression) is var (items, itemsType)) ReadChain(items, itemsType, [.. calls.Skip(1)], scope, true);
                break;
            case "EnsureEach" when arguments.Count == 2 && calls.Count == 1:
                ReadEach(arguments[0].Expression, arguments[1].Expression, scope);
                break;
            case "When" or "Unless" when arguments.Count == 2 && calls.Count == 1:
                if (arguments[1].Expression is not LambdaExpressionSyntax group || ParameterNames(group) is not [var groupBuilder])
                {
                    NotUnderstood(arguments[1].Expression, "The rules of " + name + " are declared in a lambda that takes the builder");
                    break;
                }

                var conditions = scope.Conditions.Append(new(arguments[0].Expression, name == "Unless", scope.Instance)).ToList();
                ReadBody(group, scope with { Builder = groupBuilder, Conditions = conditions, });
                break;
            case "Include" when calls.Count == 1 && arguments.Count == 0:
                ReadInclude(first, scope);
                break;
            default:
                NotUnderstood(first, "'" + name + "' is not something the builder declares rules with here");
                break;
        }
    }

    // v.Include<TOther>(): the rules of TOther's members, for the members the type shares with it.
    private void ReadInclude(InvocationExpressionSyntax call, Scope scope)
    {
        if (scope.Into is not null || scope.Conditions.Count > 0 || _target is null)
        {
            NotUnderstood(call, "Include is declared on the builder of the type itself, and not under a condition");
            return;
        }

        if (_model.GetSymbolInfo(call).Symbol is not IMethodSymbol { TypeArguments: [INamedTypeSymbol other] }
         || other.TypeKind is not ( TypeKind.Class or TypeKind.Struct or TypeKind.Interface ))
        {
            NotUnderstood(call, "Include takes the type whose rules to apply: a class, a struct, a record or an interface");
            return;
        }

        _includes.Add(LinkReader.ReadInclude(_target, other, _model.Compilation));
        _includeLocations.Add(LocationModel.Create(call.GetLocation()));
    }

    private void ReadBody(LambdaExpressionSyntax lambda, Scope scope)
    {
        if (lambda.Body is BlockSyntax block)
        {
            ReadStatements(block.Statements, scope);
        }
        else if (lambda.Body is ExpressionSyntax expression)
        {
            ReadStatement(expression, scope);
        }
    }

    private static string NameOf(InvocationExpressionSyntax invocation) => ( (MemberAccessExpressionSyntax)invocation.Expression ).Name.Identifier.ValueText;

    private static List<string>? ParameterNames(LambdaExpressionSyntax lambda) => lambda switch
    {
        SimpleLambdaExpressionSyntax simple => [simple.Parameter.Identifier.ValueText],
        ParenthesizedLambdaExpressionSyntax parenthesized => [.. parenthesized.ParameterList.Parameters.Select(static z => z.Identifier.ValueText)],
        _ => null,
    };

    // x => x.Member, or x => x for the whole value.
    private (string Member, ITypeSymbol Type)? ReadSelector(ExpressionSyntax expression)
    {
        if (expression is LambdaExpressionSyntax { Body: ExpressionSyntax body, } lambda && ParameterNames(lambda) is [var parameter])
        {
            if (body is IdentifierNameSyntax self && self.Identifier.ValueText == parameter && _model.GetTypeInfo(self).Type is { } whole) return ("", whole);
            if (body is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax of, } access && of.Identifier.ValueText == parameter)
            {
                switch (_model.GetSymbolInfo(access).Symbol)
                {
                    case IPropertySymbol property:
                        return (property.Name, property.Type);
                    case IFieldSymbol field:
                        return (field.Name, field.Type);
                    default:
                        break;
                }
            }
        }

        NotUnderstood(expression, "A rule is about one member, chosen with x => x.Member, or about the whole value, with x => x");
        return null;
    }

    // The type a Validate function declares rules for: the T of its IValidationBuilder<T>.
    private static ITypeSymbol Validated(IMethodSymbol function) => ( (INamedTypeSymbol)function.Parameters[0].Type ).TypeArguments[0];

    private MemberBuilder MemberFor(string member, ITypeSymbol type)
    {
        if (_members.FirstOrDefault(z => z.Member == member) is { } existing) return existing;
        var builder = new MemberBuilder(member, type.ToDisplayString(ValidationSymbols.Annotated), member.Length == 0 ? _prefix : _prefix + "_" + TargetReader.Part(member));
        if (member.Length == 0) builder.ReadsValue = true;
        _members.Add(builder);
        return builder;
    }

    // A lambda becomes a local function of the rule method, called with the arguments; anything else (a method, a delegate) is called as it is.
    private string Invoke(MemberBuilder into, List<string> functions, ExpressionSyntax expression, params string[] arguments)
    {
        if (arguments.Any(static z => z.StartsWith("__instance", StringComparison.Ordinal))) into.ReadsValue = true;
        var list = string.Join(", ", arguments);
        if (expression is not LambdaExpressionSyntax lambda || _model.GetSymbolInfo(lambda).Symbol is not IMethodSymbol symbol)
        {
            var text = expression.ToString();
            return ( expression is IdentifierNameSyntax or MemberAccessExpressionSyntax or GenericNameSyntax ? text : "(" + text + ")" ) + "(" + list + ")";
        }

        var name = "__rule" + into.Functions.ToString(CultureInfo.InvariantCulture);
        into.Functions++;
        var names = ParameterNames(lambda) ?? [];
        var parameters = new List<string>();
        for (var i = 0; i < symbol.Parameters.Length; i++)
        {
            var parameter = i < names.Count && names[i] != "_" ? Identifiers.Escape(names[i]) : "__discard" + i.ToString(CultureInfo.InvariantCulture);
            parameters.Add(symbol.Parameters[i].Type.ToDisplayString(ValidationSymbols.Annotated) + " " + parameter);
        }

        var body = lambda.Body is BlockSyntax block ? "\n" + block : " => " + lambda.Body + ";";
        functions.Add(
            ( lambda.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword) ? "async " : "" )
          + symbol.ReturnType.ToDisplayString(ValidationSymbols.Annotated)
          + " "
          + name
          + "("
          + string.Join(", ", parameters)
          + ")"
          + body
        );
        return name + "(" + list + ")";
    }

    private void ReadEach(ExpressionSyntax selector, ExpressionSyntax rules, Scope scope)
    {
        if (ReadSelector(selector) is not var (member, type)) return;
        if (ValidationSymbols.ItemType(type) is not { } item || rules is not LambdaExpressionSyntax lambda || ParameterNames(lambda) is not [var itemBuilder])
        {
            NotUnderstood(rules, "EnsureEach takes a collection, and the rules of an item in a lambda that takes the item's builder");
            return;
        }

        var into = scope.Into ?? MemberFor(member, type);
        var value = ValueOf(member, scope);
        var n = Local();
        var indent = scope.Indent;
        var present = "__present" + n;
        WriteLoopStart(into, indent, value, member, n);
        Line(into, indent + "        if (__item" + n + " is { } " + present + ")");
        Line(into, indent + "        {");
        var finds = new StringBuilder();
        ReadBody(lambda, new(itemBuilder, present, item, scope.Conditions, into, indent + "            ", finds));
        Line(into, indent + "        }");
        WriteLoopEnd(into, indent, n);
        var inItem = finds.Length == 0 ? "" : "if (__item is { } " + present + ") { " + finds + "} ";
        if (scope.Into is null)
        {
            into.Finds.Append(inItem);
        }
        else
        {
            FindItems(scope, member, inItem);
        }
    }

    // The collection of an item, for a form that has an input for each of its items.
    private static void FindItems(Scope scope, string member, string inItem)
    {
        if (member.Length == 0) return;
        var items = "fields.Add(" + Literal(member) + ", " + scope.Instance + "." + Identifiers.Escape(member);
        scope.Finds!.Append(inItem.Length == 0 ? items + "); " : items + ", static (__item, fields) => { " + inItem + "}); ");
    }

    private string Local()
    {
        _locals++;
        return _locals.ToString(CultureInfo.InvariantCulture);
    }

    private static string ValueOf(string member, Scope scope) =>
        scope.Into is null ? member.Length == 0 ? "__instance" : "__value" : member.Length == 0 ? scope.Instance : scope.Instance + "." + Identifiers.Escape(member);

    private static void Line(MemberBuilder into, string text) => into.Body.Append(text).Append('\n');

    private static void WriteLoopStart(MemberBuilder into, string indent, string value, string member, string n)
    {
        Line(into, indent + "if (" + value + " is { } __items" + n + ")");
        Line(into, indent + "{");
        Line(into, indent + "    var __path" + n + " = " + Sink + ".Enter(" + Literal(member) + ");");
        Line(into, indent + "    var __index" + n + " = 0;");
        Line(into, indent + "    foreach (var __item" + n + " in __items" + n + ")");
        Line(into, indent + "    {");
        Line(into, indent + "        if (" + Sink + ".IsDone) break;");
        Line(into, indent + "        var __itemPath" + n + " = " + Sink + ".Enter(__index" + n + ");");
    }

    private static void WriteLoopEnd(MemberBuilder into, string indent, string n)
    {
        Line(into, indent + "        " + Sink + ".Leave(__itemPath" + n + ");");
        Line(into, indent + "        __index" + n + "++;");
        Line(into, indent + "    }");
        Line(into, indent + "");
        Line(into, indent + "    " + Sink + ".Leave(__path" + n + ");");
        Line(into, indent + "}");
        Line(into, "");
    }

    private static string Literal(string value) => SymbolDisplay.FormatLiteral(value, true);

    private void ReadChain(string member, ITypeSymbol memberType, List<InvocationExpressionSyntax> calls, Scope scope, bool each)
    {
        // The compiler has already said so: EnsureEach takes a collection.
        if (each && ValidationSymbols.ItemType(memberType) is null) return;

        var into = scope.Into ?? MemberFor(member, memberType);
        var functions = new List<string>();
        var rules = new List<RuleBuilder>();
        var displayName = member;
        var stop = false;
        var n = each ? Local() : "";
        var value = each ? "__item" + n : ValueOf(member, scope);

        foreach (var call in calls)
        {
            var name = NameOf(call);
            var arguments = call.ArgumentList.Arguments;
            if (_model.GetSymbolInfo(call).Symbol is not IMethodSymbol symbol)
            {
                NotUnderstood(call, "'" + name + "' doesn't resolve to a rule");
                continue;
            }

            if (ValidationSymbols.Is(symbol.ContainingType.OriginalDefinition, ValidationSymbols.RuntimeNamespace, "IMemberRules"))
            {
                switch (name)
                {
                    case "Must" or "MustAsync" when arguments.Count == 1 && symbol.Parameters[0].Type is INamedTypeSymbol predicate:
                        var isAsync = name == "MustAsync";
                        var takesModel = predicate.TypeArguments.Length == ( isAsync ? 4 : 3 );
                        var passed = new List<string>();
                        if (takesModel) passed.Add(scope.Instance);
                        passed.Add(value);
                        if (isAsync) passed.Add("__cancellationToken");
                        var invoked = Invoke(into, functions, arguments[0].Expression, [.. passed]);
                        rules.Add(
                            new()
                            {
                                Check = isAsync ? "await " + invoked + ".ConfigureAwait(false)" : invoked,
                                IsAsync = isAsync,
                                Code = "Must",
                                Message = "{Name} is not valid",
                                Manifest = name,
                            }
                        );
                        if (isAsync) into.IsAsync = true;
                        break;
                    case "When" or "Unless" when arguments.Count == 1:
                        var condition = ( name == "Unless" ? "!" : "" ) + Invoke(into, functions, arguments[0].Expression, scope.Instance);
                        foreach (var rule in rules)
                        {
                            rule.Conditions.Add(condition);
                        }

                        if (into.Nested is not null && scope.Into is null) NotUnderstood(call, "A member validated with ValidateNested can't be under a condition yet");
                        break;
                    case "WithMessage" or "WithCode" when arguments.Count == 1:
                        if (Constant(arguments[0].Expression, name) is not { } text) break;
                        if (rules.Count == 0)
                        {
                            NotUnderstood(call, name + " changes the rule before it, and there is none");
                            break;
                        }

                        if (name == "WithMessage")
                        {
                            rules[^1].Message = text;
                        }
                        else
                        {
                            rules[^1].Code = text;
                        }

                        break;
                    case "WithSeverity" when arguments.Count == 1:
                        if (_model.GetConstantValue(arguments[0].Expression) is not { HasValue: true, Value: int severity })
                        {
                            Report(Diagnostics.ConstantRequired, arguments[0].Expression, name);
                            break;
                        }

                        if (rules.Count == 0)
                        {
                            NotUnderstood(call, name + " changes the rule before it, and there is none");
                            break;
                        }

                        rules[^1].Severity = severity == 1 ? "Warning" : severity == 2 ? "Info" : "Error";
                        break;
                    case "WithName" when arguments.Count == 1:
                        if (Constant(arguments[0].Expression, name) is { } display) displayName = display;
                        break;
                    case "StopOnFailure":
                        stop = true;
                        break;
                    case "ValidateNested" or "ValidateWith":
                        ReadNested(call, symbol, member, memberType, into, scope, each);
                        break;
                    default:
                        NotUnderstood(call, "'" + name + "' is not read by the generator");
                        break;
                }

                continue;
            }

            var definition = symbol.ReducedFrom ?? symbol;
            if (RuleMethod(definition) is not var (container, method))
            {
                NotUnderstood(call, "'" + name + "' is not a rule: the extension method that declares one carries a [ValidationRule]");
                continue;
            }

            ReadRule(call, symbol, container, method, into, functions, rules, scope, value);
        }

        if (each && scope.Into is not null) FindItems(scope, member, "");

        // The manifest says what a rule is about and whether it always holds: a schema states only the rules that do.
        var forEach = each || scope.Into is not null;
        foreach (var rule in rules)
        {
            // A rule about a member of an item is not about the item: nothing that describes the collection can state it.
            var sometimes = rule.Conditions.Count > 0 || scope.Conditions.Count > 0 || rule.Severity != "Error" || ( scope.Into is not null && member.Length > 0 );
            if (!sometimes && rule.NotPublished is var (expression, pattern, problem))
                Report(Diagnostics.PatternNotPublished, expression, pattern, member.Length > 0 ? member : into.Method, problem);
            into.Manifest.Add(( forEach ? "each " : "" ) + ( sometimes ? "when " : "" ) + rule.Manifest);
        }

        Write(into, scope, member, displayName, each ? "" : member, value, functions, rules, stop, each, n, each ? ValueOf(member, scope) : "");
    }

    private string? Constant(ExpressionSyntax expression, string method)
    {
        if (_model.GetConstantValue(expression) is { HasValue: true, Value: string text }) return text;
        Report(Diagnostics.ConstantRequired, expression, method);
        return null;
    }

    private static (string Container, string Method)? RuleMethod(IMethodSymbol extension)
    {
        foreach (var attribute in extension.GetAttributes())
        {
            if (ValidationSymbols.Is(attribute.AttributeClass, ValidationSymbols.RulesNamespace, "ValidationRuleAttribute")
             && attribute.ConstructorArguments is [{ Value: INamedTypeSymbol container }, { Value: string method }])
            {
                return (container.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), method);
            }
        }

        return null;
    }

    private void ReadNested(InvocationExpressionSyntax call, IMethodSymbol symbol, string member, ITypeSymbol memberType, MemberBuilder into, Scope scope, bool each)
    {
        if (scope.Into is not null || each || member.Length == 0)
        {
            NotUnderstood(call, "ValidateNested is declared on a member of the type itself, with Ensure(x => x.Member): it validates a collection item by item");
            return;
        }

        var item = ValidationSymbols.ItemType(memberType);
        if (ValidationSymbols.Underlying(item ?? memberType) is not INamedTypeSymbol { SpecialType: SpecialType.None, TypeKind: TypeKind.Class or TypeKind.Struct or TypeKind.Interface } target)
        {
            Report(Diagnostics.NestedNotValidatable, call, member, "its type is not one a validator is written for");
            return;
        }

        var with = symbol.Name == "ValidateWith" ? symbol.TypeArguments[0] as INamedTypeSymbol : null;
        into.Nested = new(
            target.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            with?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            TargetReader.IsPublic(with ?? target),
            ReferencedValidators.For(_model.Compilation).Reaches(target, with),
            item is not null,
            ValidationSymbols.CanBeNull(memberType),
            item is not null && ValidationSymbols.CanBeNull(item)
        );
    }

    // A constant by its value, as an attribute has it, however it is written: 0x10, 1_000 or the name of a const. One of an enumeration, whose
    // value says less than its name, and anything else as it is written.
    // The path of x => x.Password or x => x.Owner.Name, and null for a function that makes a value of its own.
    private static string? OtherMember(ExpressionSyntax function)
    {
        if (function is not LambdaExpressionSyntax { Body: ExpressionSyntax body } lambda || ParameterNames(lambda) is not [var parameter]) return null;
        var names = new Stack<string>();
        while (body is MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression } access)
        {
            names.Push(access.Name.Identifier.ValueText);
            body = access.Expression;
        }

        return names.Count > 0 && body is IdentifierNameSyntax { Identifier.ValueText: var root } && root == parameter ? string.Join(".", names) : null;
    }

    private string Stated(ExpressionSyntax expression) =>
        _model.GetConstantValue(expression) is { HasValue: true, Value: { } value } && _model.GetTypeInfo(expression).Type?.TypeKind is not TypeKind.Enum
         && SymbolDisplay.FormatPrimitive(value, quoteStrings: true, useHexadecimalNumbers: false) is { } constant
            ? constant
            : expression.ToString();

    private void ReadRule(
        InvocationExpressionSyntax call,
        IMethodSymbol symbol,
        string container,
        string method,
        MemberBuilder into,
        List<string> functions,
        List<RuleBuilder> rules,
        Scope scope,
        string value
    )
    {
        var arguments = call.ArgumentList.Arguments;
        var valueType = symbol.ReceiverType is INamedTypeSymbol { TypeArguments: [_, var receiver] }
            ? receiver.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
            : "object";
        var expressions = new List<string>();
        var bindings = new List<string> { "default(" + valueType + ")", };
        var shown = new List<bool>();
        var named = new Dictionary<int, string>();
        var manifest = new List<string>();
        (ExpressionSyntax Expression, string Pattern, string Problem)? notPublished = null;

        // A pattern written as a string is held as a Regex by the type the rules are written into: one that matches what the published pattern
        // matches. A Regex the application passes is its own, and no schema states it.
        var isPattern = method == "MatchesInTime"
         && container == "global::" + ValidationSymbols.RulesNamespace + ".Rule"
         && symbol.Parameters is [{ Type.SpecialType: SpecialType.System_String }, ..];
        if (isPattern)
        {
            if (Constant(arguments[0].Expression, "Matches") is not { } pattern) return;
            var options = 0;
            if (arguments.Count > 1)
            {
                if (_model.GetConstantValue(arguments[1].Expression) is not { HasValue: true, Value: int given })
                {
                    Report(Diagnostics.ConstantRequired, arguments[1].Expression, "Matches");
                    return;
                }

                options = given;
            }

            var published = PublishedPattern.Read(pattern, (RegexOptions)options);
            if (published.Problem is { } problem) notPublished = (arguments[0].Expression, pattern, problem);
            var field = into.Method + "Pattern" + _fields.Count.ToString(CultureInfo.InvariantCulture);
            _fields.Add(
                "private static readonly global::System.Text.RegularExpressions.Regex "
              + field
              + " = new("
              + Literal(published.Checked)
              + ", (global::System.Text.RegularExpressions.RegexOptions)"
              + ( (int)published.Options ).ToString(CultureInfo.InvariantCulture)
              + " | global::System.Text.RegularExpressions.RegexOptions.CultureInvariant, global::System.TimeSpan.FromSeconds(2));"
            );
            expressions.Add(field);
            bindings.Add("default(global::System.Text.RegularExpressions.Regex)");
            shown.Add(false);
            if (published.Text is { } text) manifest.Add(Literal(text));
        }
        else
        {
            for (var i = 0; i < arguments.Count && i < symbol.Parameters.Length; i++)
            {
                var parameter = symbol.Parameters[i].Type;
                var expression = arguments[i].Expression;
                if (parameter is INamedTypeSymbol { TypeKind: TypeKind.Delegate, DelegateInvokeMethod.ReturnType: var returned })
                {
                    expressions.Add(Invoke(into, functions, expression, scope.Instance));
                    // A message names the member it is compared with: its value may be a password.
                    if (OtherMember(expression) is { } other) named[expressions.Count - 1] = Literal(other);
                    bindings.Add("default(" + returned.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + ")");
                }
                else
                {
                    expressions.Add(expression.ToString());
                    bindings.Add("default(" + parameter.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + ")");
                }

                shown.Add(parameter is not INamedTypeSymbol { Name: "Regex" });
                manifest.Add(Stated(expression));
            }
        }

        var bound = RuleBinder.Bind(_model, _syntax.SpanStart, container, method, bindings, out _);
        if (bound is null)
        {
            NotUnderstood(call, "no " + container.Replace("global::", "") + "." + method + " checks a value of that type with those arguments");
            return;
        }

        var check = container + "." + method + "(" + string.Join(", ", new[] { value, }.Concat(expressions)) + ")";
        var rule = new RuleBuilder
        {
            Check = bound.IsAsync ? "await " + check + ".ConfigureAwait(false)" : check,
            IsAsync = bound.IsAsync,
            Code = bound.Code,
            Message = bound.Message,
            NotPublished = notPublished,
        };
        for (var i = 0; i < expressions.Count && i < bound.Placeholders.Count; i++)
        {
            if (shown[i]) rule.Placeholders.Add((bound.Placeholders[i], named.TryGetValue(i, out var other) ? other : expressions[i]));
        }

        if (bound.IsAsync) into.IsAsync = true;
        rule.Manifest = manifest.Count == 0 ? bound.Code : bound.Code + "(" + string.Join(", ", manifest) + ")";
        rules.Add(rule);
    }

    private static string Arguments(RuleBuilder rule) =>
        string.Concat(rule.Placeholders.Select(static z => ", " + Runtime + ".ValidationSink.Argument(" + Literal(z.Name) + ", " + z.Expression + ")"));

    private void Write(
        MemberBuilder into,
        Scope scope,
        string member,
        string displayName,
        string path,
        string value,
        List<string> functions,
        List<RuleBuilder> rules,
        bool stop,
        bool each,
        string n,
        string collection
    )
    {
        if (rules.Count == 0) return;

        // The conditions of the groups the chain is in: each is a local function of this chain.
        var grouped = scope.Conditions.Select(z => ( z.Negate ? "!" : "" ) + Invoke(into, functions, z.Expression, z.Instance)).ToList();
        var indent = scope.Indent;
        if (each)
        {
            WriteLoopStart(into, indent, collection, member, n);
            indent += "        ";
        }

        Line(into, indent + "{");
        if (stop) Line(into, indent + "    var __start = " + Sink + ".Count;");
        foreach (var function in functions)
        {
            var lines = function.Split('\n');
            Line(into, indent + "    " + lines[0]);
            for (var i = 1; i < lines.Length; i++)
            {
                Line(into, lines[i].TrimEnd('\r'));
            }
        }

        foreach (var rule in rules)
        {
            var conditions = new List<string>();
            if (stop) conditions.Add(Sink + ".Count == __start");
            conditions.AddRange(grouped);
            conditions.AddRange(rule.Conditions);
            conditions.Add(rule.IsAsync ? "!( " + rule.Check + " )" : "!" + rule.Check);
            var arguments = Arguments(rule);
            Line(into, indent + "    if (" + string.Join(" && ", conditions) + ")");
            Line(into, indent + "    {");
            Line(
                into,
                indent
              + "        "
              + Sink
              + ".Add("
              + Literal(path)
              + ", "
              + Literal(rule.Code)
              + ", "
              + Literal(rule.Message)
              + ", "
              + Runtime
              + ".ValidationSeverity."
              + rule.Severity
              + ", "
              + Runtime
              + ".ValidationSink.Argument(\"Name\", "
              + Literal(displayName)
              + "), "
              + Runtime
              + ".ValidationSink.Argument(\"Value\", "
              + value
              + ")"
              + arguments
              + ");"
            );
            Line(into, indent + "    }");
        }

        Line(into, indent + "}");
        if (each)
        {
            WriteLoopEnd(into, scope.Indent, n);
        }
        else
        {
            Line(into, "");
        }
    }
}

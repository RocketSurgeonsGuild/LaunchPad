using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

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
///     <para>
///         What the function may declare rules for is <see cref="FunctionTarget" />. The statements are read here, the calls of a chain by
///         <see cref="ChainReader" /> and the arguments of a rule by <see cref="RuleArguments" />; <see cref="ChainWriter" /> writes the chain.
///     </para>
/// </remarks>
internal sealed class FunctionReader
{
    public static ContributorResult? Read(MethodDeclarationSyntax syntax, SemanticModel model, CancellationToken cancellationToken)
    {
        // The declaration of IValidatorDefinition<T>.Validate itself, or an abstract one, declares no rules.
        if (syntax.Body is null && syntax.ExpressionBody is null) return null;
        if (TargetType(model.GetDeclaredSymbol(syntax, cancellationToken)) is null) return null;

        var completed = GeneratedParts.Complete(syntax, model, cancellationToken);
        if (completed.GetDeclaredSymbol(syntax, cancellationToken) is not { } method || TargetType(method) is not { } targetType) return null;

        var (target, problem) = FunctionTarget.Read(method, targetType, syntax.Identifier.GetLocation(), completed.Compilation);
        var place = syntax.SyntaxTree.FilePath + ":" + syntax.SpanStart.ToString("D10", CultureInfo.InvariantCulture);
        if (target is null) return new(null, new[] { problem! }.ToEquatableArray(), place, EquatableArray<LocationInfo>.Empty);

        var reader = new FunctionReader(new(completed, syntax.SpanStart), target, RuleMethodName(method, target.Type));
        reader.ReadFunction(syntax, method.Parameters[0].Name);
        return new(reader.Model(syntax, method), reader._context.Diagnostics.ToEquatableArray(), place, reader._includeLocations.ToEquatableArray());
    }

    // The type a method declares rules for, or null when it isn't a function validator.
    private static ITypeSymbol? TargetType(IMethodSymbol? method) =>
        method is { Name: "Validate", ReturnsVoid: true, Parameters: [{ Type: INamedTypeSymbol { TypeArguments: [var target] } builder }, ..] }
     && ValidationSymbols.Is(builder.OriginalDefinition, ValidationSymbols.RuntimeNamespace, "IValidationBuilder")
            ? target
            : null;

    private readonly FunctionContext _context;
    private readonly FunctionTarget _target;
    private readonly string _prefix;
    private readonly List<RuleMethodBuilder> _members = [];
    private readonly List<InheritLinkModel> _includes = [];
    private readonly List<LocationInfo> _includeLocations = [];

    private FunctionReader(FunctionContext context, FunctionTarget target, string prefix)
    {
        _context = context;
        _target = target;
        _prefix = prefix;
    }

    private void ReadFunction(MethodDeclarationSyntax syntax, string builder)
    {
        var scope = new RuleScope(builder, "__instance", [], null, "");
        if (syntax.ExpressionBody is { } expressionBody)
        {
            ReadStatement(expressionBody.Expression, scope);
        }
        else if (syntax.Body is { } body)
        {
            ReadStatements(body.Statements, scope);
        }
    }

    private ContributorModel? Model(MethodDeclarationSyntax syntax, IMethodSymbol method)
    {
        if (_members.Count == 0 && _includes.Count == 0) return null;

        // A request of this compilation is looked at where it is declared, with every rule it has: one that derives from the abstract
        // request or the interface this function is for as well.
        if (_target is { IsForeign: true, Type.IsAbstract: false } && ValidatedResponses.Unanswered(_target.Type, syntax.Identifier.GetLocation()) is { } unanswered)
            _context.Diagnostics.Add(unanswered);

        var container = method.ContainingType;
        var compilation = _context.Model.Compilation;
        return new(
            TargetReader.Read(_target.Type, compilation.Assembly),
            container.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            _target.IsClassValidator,
            ContainingTypes.SelfAndAround(container).All(static z => z.DeclaredAccessibility == Accessibility.Public),
            FileName(method, _target.Type),
            ( (CompilationUnitSyntax)syntax.SyntaxTree.GetRoot() ).Usings.Where(static z => z.GlobalKeyword.IsKind(SyntaxKind.None)).Select(static z => z.ToString()).ToEquatableArray(),
            TargetReader.NamespaceOf(container),
            syntax.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Reverse().SelectMany(static z => z.Usings).Select(static z => z.ToString()).ToEquatableArray(),
            ContainingTypes.Declarations(container).Items.Add(ContainingTypes.Declaration(container)),
            method.Parameters.Skip(1).Select(Dependency).ToEquatableArray(),
            _members
               .Select(
                    static z => new ContributedMemberModel(z.Member, z.Type, z.Method, z.IsAsync, z.ReadsValue, z.Body.ToString(), z.Manifest.ToEquatableArray(), z.Nested, z.Finds.ToString())
                )
               .ToEquatableArray(),
            _context.Fields.ToEquatableArray(),
            _target.IsForeign ? LinkReader.ReadForeign(_target.Type, compilation) : null,
            _includes.ToEquatableArray()
        );
    }

    private static DependencyModel Dependency(IParameterSymbol parameter) => new(
        parameter.Type.ToDisplayString(ValidationSymbols.Annotated),
        Identifiers.Escape(parameter.Name),
        parameter.Type is { Name: "CancellationToken", ContainingNamespace: { Name: "Threading", ContainingNamespace.Name: "System" } },
        TargetReader.IsPublic(parameter.Type)
    );

    // Two Validate functions of one container for the same type, or for types of the same name in two namespaces: the methods of the second one
    // are numbered.
    private static string RuleMethodName(IMethodSymbol method, INamedTypeSymbol target)
    {
        var ordinal = Siblings(method, target).FindIndex(z => SymbolEqualityComparer.Default.Equals(z, method));
        return "Validate" + TargetReader.Identifier(target) + ( ordinal > 0 ? "_" + ( ordinal + 1 ).ToString(CultureInfo.InvariantCulture) : "" );
    }

    // The file is named after the type, which another function for a type of the same name doesn't change.
    private static string FileName(IMethodSymbol method, INamedTypeSymbol target) => HintNames.Of(
        method.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
        "Validate" + TargetReader.Identifier(target),
        Siblings(method, target)
           .Where(z => SymbolEqualityComparer.Default.Equals(Validated(z), target))
           .TakeWhile(z => !SymbolEqualityComparer.Default.Equals(z, method))
           .Count()
      + 1,
        target.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
    );

    // The Validate functions of the container whose types have the target's name, this one among them.
    private static List<IMethodSymbol> Siblings(IMethodSymbol method, INamedTypeSymbol target) => [
        .. method
          .ContainingType.GetMembers("Validate")
          .OfType<IMethodSymbol>()
          .Where(
               z => z.Parameters is [{ Type: INamedTypeSymbol { TypeArguments: [INamedTypeSymbol validated] } builder }, ..]
                && SymbolEqualityComparer.Default.Equals(builder.OriginalDefinition, method.Parameters[0].Type.OriginalDefinition)
                && TargetReader.Identifier(validated) == TargetReader.Identifier(target)
           ),
    ];

    // The type a Validate function declares rules for: the T of its IValidationBuilder<T>.
    private static ITypeSymbol Validated(IMethodSymbol function) => ( (INamedTypeSymbol)function.Parameters[0].Type ).TypeArguments[0];

    private void ReadStatements(IEnumerable<StatementSyntax> statements, RuleScope scope)
    {
        foreach (var statement in statements)
        {
            if (statement is ExpressionStatementSyntax expression)
            {
                ReadStatement(expression.Expression, scope);
            }
            else
            {
                _context.Report(Diagnostics.StatementNotAllowed, statement, scope.Builder);
            }
        }
    }

    // A chain of calls on the builder. The first says what the others are about.
    private void ReadStatement(ExpressionSyntax expression, RuleScope scope)
    {
        var calls = new List<InvocationExpressionSyntax>();
        var current = expression;
        while (current is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } invocation)
        {
            calls.Insert(0, invocation);
            current = access.Expression;
        }

        if (calls.Count == 0 || current is not IdentifierNameSyntax root || root.Identifier.ValueText != scope.Builder)
        {
            _context.Report(Diagnostics.StatementNotAllowed, expression, scope.Builder);
            return;
        }

        var first = calls[0];
        var name = FunctionContext.NameOf(first);
        var arguments = first.ArgumentList.Arguments;
        switch (name)
        {
            case "Ensure" or "EnsureEach" when arguments.Count == 1:
                ReadChain(arguments[0].Expression, calls.Skip(1), scope, name == "EnsureEach");
                break;
            case "EnsureEach" when arguments.Count == 2 && calls.Count == 1:
                ReadEach(arguments[0].Expression, arguments[1].Expression, scope);
                break;
            case "When" or "Unless" when arguments.Count == 2 && calls.Count == 1:
                ReadGroup(name, arguments[0].Expression, arguments[1].Expression, scope);
                break;
            case "Include" when calls.Count == 1 && arguments.Count == 0:
                ReadInclude(first, scope);
                break;
            default:
                _context.NotUnderstood(first, "'" + name + "' is not something the builder declares rules with here");
                break;
        }
    }

    private void ReadChain(ExpressionSyntax selector, IEnumerable<InvocationExpressionSyntax> calls, RuleScope scope, bool each)
    {
        if (ReadSelector(selector) is not var (member, type)) return;

        // The compiler has already said so: EnsureEach takes a collection.
        if (each && ValidationSymbols.ItemType(type) is null) return;

        var into = scope.Into ?? MemberFor(member, type);
        var number = each ? _context.NextLocal() : "";
        var value = scope.ValueOf(member);
        var chain = each ? new RuleChain(member, value, number, "__item" + number) : new(member, null, "", value);
        new ChainReader(_context, scope, into, type, chain).Read(calls);
        if (each) scope.FindItems(member, "");
        var writer = new ChainWriter(_context, scope, into, chain);
        writer.WriteManifest();
        writer.WriteChecks();
    }

    // v.When(x => ..., v => { ... }): the condition is each rule's, and is written with it.
    private void ReadGroup(string name, ExpressionSyntax condition, ExpressionSyntax rules, RuleScope scope)
    {
        if (rules is not LambdaExpressionSyntax group || FunctionContext.ParameterNames(group) is not [var builder])
        {
            _context.NotUnderstood(rules, "The rules of " + name + " are declared in a lambda that takes the builder");
            return;
        }

        ReadBody(group, scope with { Builder = builder, Conditions = [.. scope.Conditions, new(condition, name == "Unless", scope.Instance)] });
    }

    // v.Include<TOther>(): the rules of TOther's members, for the members the type shares with it.
    private void ReadInclude(InvocationExpressionSyntax call, RuleScope scope)
    {
        if (scope.Into is { } || scope.Conditions.Count > 0)
        {
            _context.NotUnderstood(call, "Include is declared on the builder of the type itself, and not under a condition");
            return;
        }

        if (_context.Model.GetSymbolInfo(call).Symbol is not IMethodSymbol { TypeArguments: [INamedTypeSymbol other] }
         || other.TypeKind is not ( TypeKind.Class or TypeKind.Struct or TypeKind.Interface ))
        {
            _context.NotUnderstood(call, "Include takes the type whose rules to apply: a class, a struct, a record or an interface");
            return;
        }

        _includes.Add(LinkReader.ReadInclude(_target.Type, other, _context.Model.Compilation));
        _includeLocations.Add(LocationInfo.OrNone(call.GetLocation()));
    }

    // v.EnsureEach(x => x.Items, item => { ... }): the rules of an item's members.
    private void ReadEach(ExpressionSyntax selector, ExpressionSyntax rules, RuleScope scope)
    {
        if (ReadSelector(selector) is not var (member, type)) return;
        if (ValidationSymbols.ItemType(type) is null || rules is not LambdaExpressionSyntax lambda || FunctionContext.ParameterNames(lambda) is not [var builder])
        {
            _context.NotUnderstood(rules, "EnsureEach takes a collection, and the rules of an item in a lambda that takes the item's builder");
            return;
        }

        var into = scope.Into ?? MemberFor(member, type);
        var number = _context.NextLocal();
        var present = "__present" + number;
        into.StartLoop(scope.Indent, scope.ValueOf(member), member, number);
        into.Line(scope.Indent + "        if (__item" + number + " is { } " + present + ")");
        into.Line(scope.Indent + "        {");
        var finds = new StringBuilder();
        ReadBody(lambda, new(builder, present, scope.Conditions, into, scope.Indent + "            ", finds));
        into.Line(scope.Indent + "        }");
        into.EndLoop(scope.Indent, number);

        var inItem = finds.Length == 0 ? "" : "if (__item is { } " + present + ") { " + finds + "} ";
        if (scope.Into is null)
        {
            into.Finds.Append(inItem);
        }
        else
        {
            scope.FindItems(member, inItem);
        }
    }

    private void ReadBody(LambdaExpressionSyntax lambda, RuleScope scope)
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

    // x => x.Member, or x => x for the whole value.
    private (string Member, ITypeSymbol Type)? ReadSelector(ExpressionSyntax expression)
    {
        if (expression is LambdaExpressionSyntax { Body: ExpressionSyntax body } lambda && FunctionContext.ParameterNames(lambda) is [var parameter])
        {
            if (body is IdentifierNameSyntax self && self.Identifier.ValueText == parameter && _context.Model.GetTypeInfo(self).Type is { } whole) return ("", whole);
            if (body is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax of } access && of.Identifier.ValueText == parameter)
            {
                switch (_context.Model.GetSymbolInfo(access).Symbol)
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

        _context.NotUnderstood(expression, "A rule is about one member, chosen with x => x.Member, or about the whole value, with x => x");
        return null;
    }

    private RuleMethodBuilder MemberFor(string member, ITypeSymbol type)
    {
        if (_members.FirstOrDefault(z => z.Member == member) is { } existing) return existing;
        var builder = new RuleMethodBuilder(member, type.ToDisplayString(ValidationSymbols.Annotated), member.Length == 0 ? _prefix : _prefix + "_" + TargetReader.Part(member));
        _members.Add(builder);
        return builder;
    }
}

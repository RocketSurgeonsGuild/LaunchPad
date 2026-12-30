using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Rocket.Surgery.LaunchPad.Analyzers.Eventing.EntityFramework;

/// <summary>
///     Says whether Entity Framework Core's tools can do without a design-time factory. They can when the application registers the DbContext and
///     the factory says nothing about it that the registration doesn't. Whatever can't be read counts as something the factory is needed for.
/// </summary>
internal static class DesignTimeFactoryRemoval
{
    /// <summary>The factory can go.</summary>
    public const string SameDatabase = "SameDatabase";

    /// <summary>The factory can go, but names a database that isn't, or can't be seen to be, the application's.</summary>
    public const string ApplicationDatabase = "ApplicationDatabase";

    // The parameters of a provider's Use method that say which database.
    private static readonly string[] DatabaseParameters = ["connectionString", "connection", "dataSource", "databaseName"];

    /// <summary><see cref="SameDatabase" />, <see cref="ApplicationDatabase" />, or null when the factory has to stay.</summary>
    public static string? Read(INamedTypeSymbol factory, INamedTypeSymbol context, Compilation compilation, CancellationToken cancellationToken)
    {
        if (factory.DeclaringSyntaxReferences is not [var reference]
         || reference.GetSyntax(cancellationToken) is not ClassDeclarationSyntax { Members: [MethodDeclarationSyntax { ParameterList.Parameters: [var arguments] } method] } declaration
         || declaration.ParameterList is { }
         || factory is not { BaseType.SpecialType: SpecialType.System_Object, Interfaces.Length: 1, ContainingType: null }
         || !method.Identifier.Text.EndsWith(DesignTimeFactoryReader.CreateDbContext, StringComparison.Ordinal))
        {
            return null;
        }

        var model = Registrations.Model(compilation, method);
        if (!OnlyMakesTheContext(method, arguments, context, model, cancellationToken)
         || Settings(method, model, cancellationToken) is not { } settings
         || Registrations.Find(context, compilation, cancellationToken) is not { } registration)
        {
            return null;
        }

        // What can't be read in the registration isn't a match for anything in the factory.
        List<Setting> registered = [];
        foreach (var options in registration.Syntax.ArgumentList.Arguments.Select(a => a.Expression).OfType<AnonymousFunctionExpressionSyntax>())
        {
            // Which of the settings a lambda that can end early makes isn't certain.
            if (options.DescendantNodes().Any(n => n is ReturnStatementSyntax && Registrations.IsSometimes(n, options))) continue;
            registered.AddRange(options.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>().Where(i => !Registrations.IsSometimes(i, options)).Select(i => Read(i, registration.Model, cancellationToken)).Where(s => s is { IsReadable: true }).Select(s => s!.Value));
        }

        if (settings.Any(s => registered.All(r => r.Key != s.Key))) return null;
        string?[] databases = [.. settings.Where(s => s.NamesDatabase).Select(s => s.Database)];
        string?[] applicationDatabases = [.. registered.Where(s => s.NamesDatabase).Select(s => s.Database)];
        return !databases.Contains(null) && databases.SequenceEqual(applicationDatabases) ? SameDatabase : ApplicationDatabase;
    }

    // The body reads what it needs, sets the options and makes the DbContext with them, and nothing else.
    private static bool OnlyMakesTheContext(MethodDeclarationSyntax method, ParameterSyntax arguments, INamedTypeSymbol context, SemanticModel model, CancellationToken cancellationToken)
    {
        var parameter = model.GetDeclaredSymbol(arguments, cancellationToken);
        var created = 0;
        foreach (var node in method.DescendantNodes())
        {
            switch (node)
            {
                case StatementSyntax and not ( BlockSyntax or ReturnStatementSyntax or LocalDeclarationStatementSyntax or ExpressionStatementSyntax or UsingStatementSyntax ):
                case AssignmentExpressionSyntax:
                case ExpressionStatementSyntax { Expression: not InvocationExpressionSyntax }:
                case IdentifierNameSyntax name when SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(name, cancellationToken).Symbol, parameter):
                    return false;
                case ExpressionStatementSyntax { Expression: InvocationExpressionSyntax statement } when Read(statement, model, cancellationToken) is null:
                    return false;
                case InvocationExpressionSyntax invocation when model.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol called || UsesTheContext(called, invocation, context, model, cancellationToken):
                    return false;
                case BaseObjectCreationExpressionSyntax creation when SymbolEqualityComparer.Default.Equals(model.GetTypeInfo(creation, cancellationToken).Type, context):
                    if (creation is not { ArgumentList.Arguments.Count: 1, Initializer: null }) return false;
                    created++;
                    break;
                case BaseObjectCreationExpressionSyntax creation when IsOptionsBuilder(model.GetTypeInfo(creation, cancellationToken).Type) && creation is not { ArgumentList: null or { Arguments.Count: 0 }, Initializer: null }:
                    return false;
                default:
                    break;
            }
        }

        return created == 1;
    }

    // Such as context.Database.SetCommandTimeout(60).
    private static bool UsesTheContext(IMethodSymbol called, InvocationExpressionSyntax invocation, INamedTypeSymbol context, SemanticModel model, CancellationToken cancellationToken) =>
        SymbolEqualityComparer.Default.Equals(called.ReturnType, context)
     || invocation.DescendantNodes().OfType<IdentifierNameSyntax>().Any(n => model.GetSymbolInfo(n, cancellationToken).Symbol is ILocalSymbol local && SymbolEqualityComparer.Default.Equals(local.Type, context));

    private static List<Setting>? Settings(MethodDeclarationSyntax method, SemanticModel model, CancellationToken cancellationToken)
    {
        List<Setting> settings = [];
        foreach (var invocation in method.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            if (Read(invocation, model, cancellationToken) is not { } setting) continue;
            if (!setting.IsReadable) return null;
            settings.Add(setting);
        }

        return settings;
    }

    // A call on an options builder, of the DbContext or of a provider, or one that is given it; null for any other call.
    private static Setting? Read(InvocationExpressionSyntax syntax, SemanticModel model, CancellationToken cancellationToken)
    {
        if (model.GetOperation(syntax, cancellationToken) is not IInvocationOperation call) return null;
        if (!IsOptionsBuilder(call.Instance?.Type) && !call.Arguments.Any(a => IsOptionsBuilder(Value(a).Type))) return null;

        var method = call.TargetMethod.OriginalDefinition;
        var arguments = new List<string>();
        var (readable, namesDatabase, database) = (true, false, (string?)null);
        foreach (var argument in call.Arguments)
        {
            if (argument is not { ArgumentKind: not ArgumentKind.DefaultValue, Parameter: { } parameter } || IsOptionsBuilder(Value(argument).Type)) continue;
            if (argument.ArgumentKind is not ArgumentKind.Explicit)
            {
                readable = false;
            }
            else if (DatabaseParameters.Contains(parameter.Name))
            {
                namesDatabase = true;
                database = Value(argument).ConstantValue is { HasValue: true, Value: string constant } ? constant : null;
            }
            else if (Value(argument).ConstantValue is { HasValue: true, Value: var value })
            {
                arguments.Add($"{parameter.Name}: {value ?? "null"}");
            }
            else if (argument.Syntax is ArgumentSyntax { Expression: not AnonymousFunctionExpressionSyntax and var expression })
            {
                // A local variable or a parameter can be anything. The calls in a lambda are settings of their own.
                readable &= !expression.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(n => model.GetSymbolInfo(n, cancellationToken).Symbol is ILocalSymbol or IParameterSymbol);
                arguments.Add($"{parameter.Name}: {expression.NormalizeWhitespace()}");
            }
        }

        // DbContextOptionsBuilder and DbContextOptionsBuilder<TContext> have the same methods.
        return new($"{method.ContainingType.ContainingNamespace.ToDisplayString()}.{method.ContainingType.Name}.{method.Name}({string.Join(", ", arguments.OrderBy(a => a, StringComparer.Ordinal))})", readable, namesDatabase, database);
    }

    private static IOperation Value(IArgumentOperation argument)
    {
        var value = argument.Value;
        while (value is IConversionOperation { IsImplicit: true } conversion) value = conversion.Operand;
        return value;
    }

    // DbContextOptionsBuilder<TContext>, NpgsqlDbContextOptionsBuilder and the like.
    private static bool IsOptionsBuilder(ITypeSymbol? type)
    {
        for (; type is { }; type = type.BaseType)
        {
            if (type.Name.EndsWith("DbContextOptionsBuilder", StringComparison.Ordinal)) return true;
        }

        return false;
    }

    private readonly record struct Setting(string Key, bool IsReadable, bool NamesDatabase, string? Database);
}

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Code;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Authorization;
using static Rocket.Surgery.LaunchPad.Analyzers.Api.Core.ApiSyntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.GraphQL;

/// <summary>
///     Generates HotChocolate mutation fields for every <c>*Mutations</c> operation host: one resolver per operation taking a single <c>request</c>
///     argument, sent through the mediator, plus <c>Add{Host}(this IRequestExecutorBuilder)</c>, which registers the host and names its nested input and
///     response types explicitly (<c>CreateRocketRequest</c>, <c>CreateRocketResponse</c>), so LaunchPad's nested <c>X.Request</c> types don't
///     all become <c>Request</c>.
/// </summary>
/// <remarks>
///     Queries aren't generated: they usually return <c>IQueryable</c> for paging, filtering and projections, which a mediator response can't.
/// </remarks>
[Generator]
public sealed class GraphQLMutationGenerator : IIncrementalGenerator
{
    private const string Ct = "cancellationToken";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var readings = HostPipeline.Readings(context, HostKind.GraphQLMutation);
        // HotChocolate has the directives since 16.
        var hasDirectives = context.CompilationProvider.Select(static (compilation, _) => compilation.GetTypeByMetadataName($"{Directives}.RequiresScopesAttribute") is { });
        var hasFailures = context.CompilationProvider.Select(static (compilation, _) => compilation.GetTypeByMetadataName(ValidationErrorName) is { });
        context.RegisterSourceOutput(
            HostPipeline.Hosts(readings).Combine(hasDirectives.Combine(hasFailures)),
            static (output, models) => Emit(output, models.Left, models.Right.Left, models.Right.Right)
        );
        context.RegisterSourceOutput(readings, static (output, hosts) => Report(output, hosts));
    }

    private const string ValidationErrorName = "Rocket.Surgery.LaunchPad.Foundation.ValidationError";
    private const string Directives = "HotChocolate.Types.Composite";
    private const string Generated = "global::Rocket.Surgery.LaunchPad.Api.Generated.GraphQL";

    private static void Emit(SourceProductionContext output, EquatableArray<HostModel> hosts, bool hasDirectives, bool hasFailures)
    {
        // The helpers use the transport's library, so only a project with a host of this kind gets them.
        if (!hosts.IsEmpty)
        {
            output.AddSource(
                "Rocket.Surgery.LaunchPad.Api.Generated.GraphQLHelpers.g.cs",
                GraphQLHelpers.Replace("__FAILURES__", hasFailures ? FailuresCase : "").Replace("__FAILURE__", hasFailures ? FailureHelper : "")
            );
        }

        var fields = Fields(hosts);
        for (var i = 0; i < hosts.Length; i++)
        {
            var host = hosts[i];
            if (!host.HasMediator) continue;
            var operations = fields.Where(field => field.Host == i && field.Problem is null).Select(field => host.Operations[field.Operation]).ToList();
            output.AddSource(HintNames.Of(host.FullyQualifiedName, "GraphQL"), Write(host, operations, hasDirectives));
        }
    }

    private static void Report(SourceProductionContext output, EquatableArray<HostReading> hosts)
    {
        var problems = Fields(hosts.Select(static reading => reading.Host).ToEquatableArray()).Where(static field => field.Problem is { }).ToLookup(static field => field.Host);
        for (var i = 0; i < hosts.Length; i++)
        {
            HostDiagnostics.Report(output, hosts[i]);
            foreach (var (_, operation, problem, arguments) in problems[i]) output.ReportDiagnostic(DiagnosticInfo.Create(problem!, hosts[i].OperationLocations[operation], arguments).ToDiagnostic());
        }
    }

    // The operations of the hosts, by their index and their host's: each is a field of Mutation, or has a problem that keeps it out of the schema.
    private static List<(int Host, int Operation, DiagnosticDescriptor? Problem, string[] Arguments)> Fields(EquatableArray<HostModel> hosts)
    {
        var result = new List<(int, int, DiagnosticDescriptor?, string[])>();
        // Every mutation host extends the one Mutation type, so a field name is taken once across all of them.
        var taken = new Dictionary<string, HostModel>(StringComparer.Ordinal);
        for (var i = 0; i < hosts.Length; i++)
        {
            var host = hosts[i];
            if (!host.HasMediator) continue;
            for (var o = 0; o < host.Operations.Length; o++)
            {
                var operation = host.Operations[o];
                if (operation.Kind == RequestKind.Stream)
                {
                    result.Add((i, o, ApiDiagnostics.StreamOnGraphQL, [operation.Name, host.Name]));
                }
                else if (operation.GraphQLIsQuery)
                {
                    result.Add((i, o, ApiDiagnostics.WrongGraphQLHostKind, [operation.Name, "query", host.Name, "mutation"]));
                }
                else if (taken.TryGetValue(operation.GraphQLField, out var other))
                {
                    result.Add((i, o, ApiDiagnostics.DuplicateGraphQLField, [operation.GraphQLField, other == host ? host.Name : $"{other.Name} and {host.Name}"]));
                }
                else
                {
                    taken.Add(operation.GraphQLField, host);
                    result.Add((i, o, null, []));
                }
            }
        }

        return result;
    }

    private static string Write(HostModel host, List<OperationModel> operations, bool hasDirectives)
    {
        var version = typeof(GraphQLMutationGenerator).Assembly.GetName().Version;
        var mutations = Class(
                            host.Name,
                            Modifiers(Accessibility(host.Accessibility), SyntaxKind.PartialKeyword),
                            operations.Select(o => Resolver(host, o, hasDirectives))
                        )
                       .AddAttributeLists(GeneratedCode("Rocket.Surgery.LaunchPad.Api.GraphQL", version));
        if (!host.DeclaresGraphQLType) mutations = mutations.AddAttributeLists(Attribute("global::HotChocolate.Types.ExtendObjectType", Arg(Literal("Mutation"))));

        var builder = Type("global::HotChocolate.Execution.Configuration.IRequestExecutorBuilder");
        var registrations = new List<CodeStatement>
        {
            ThrowIfNull("builder"),
            Statement(Invoke(GenericMember(Name("global::Microsoft.Extensions.DependencyInjection.SchemaRequestExecutorBuilderExtensions"), "AddTypeExtension", Id(host.Name)), Id("builder"))),
        };
        // Nested inputs (CreateRocket.Request) are named with their container; HotChocolate names the others itself (…Input).
        foreach (var (wire, name) in operations.Where(o => o.WireNeedsGraphQLName).Select(o => (o.WireType, o.WireGraphQLName)).Distinct())
        {
            registrations.Add(Statement(Named("AddInputObjectType", wire, name)));
        }

        foreach (var (type, name) in operations.Where(o => o.ResponseGraphQLName is { } && o.ResponseIsMessage)
                                               .Select(o => (o.ResponseTypeNotNull!, o.ResponseGraphQLName!))
                                               .Distinct())
        {
            registrations.Add(Statement(Named("AddObjectType", type, name)));
        }

        registrations.Add(Return(Id("builder")));
        var add = Method(
                               Modifiers(SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword),
                               builder,
                               $"Add{host.Name}",
                               Parameters(This(builder, "builder")),
                               registrations
                           )
                          .Summary($"Adds the mutations of <see cref=\"{Identifiers.Escape(host.Name)}\" /> and names their input and response types.");
        var extensions = Class($"{host.Name}RequestExecutorBuilderExtensions", Modifiers(Accessibility(host.Accessibility), SyntaxKind.StaticKeyword), [add])
           .AddAttributeLists(GeneratedCode("Rocket.Surgery.LaunchPad.Api.GraphQL", version));
        return Render(host.Namespace, [mutations, extensions]).AllowObsolete(host);
    }

    // builder.AddInputObjectType<T>(d => d.Name("Name")), or AddObjectType.
    private static CodeExpression Named(string method, string type, string name) =>
        Invoke(
            GenericMember(Name("global::Microsoft.Extensions.DependencyInjection.SchemaRequestExecutorBuilderExtensions"), method, Type(type)),
            Id("builder"),
            Lambda("descriptor", Invoke(Member(Id("descriptor"), "Name"), Literal(name)))
        );

    private static CodeMethod Resolver(HostModel host, OperationModel operation, bool hasDirectives)
    {
        var send = ServerDispatch.Send(operation, Ct);
        var body = new List<CodeStatement>
        {
            ThrowIfNull("request"),
            // The sender comes from the request's services, so the field's parameters are the request and nothing else.
            Var(ServerDispatch.SenderParameter, GetRequiredService(Type(ServerDispatch.SenderType), Member(Id("context"), "Services"))),
            Var("__request", operation.InputType is { } ? Invoke(Member(Id("request"), "Create")) : Id("request")),
        };
        CodeType returnType;
        if (operation.Union is { })
        {
            // A union: the value case is the field's value (true when void); each error case is a GraphQL error with its code, and its case
            // name in extensions.case. A nullable union makes the field nullable.
            body.Add(Var("__response", Await(send)));
            body.AddRange(
                ServerEmit.UnionResult(
                    operation,
                    value => [Return(value ?? True)],
                    (error, value) =>
                    [
                        Throw(
                            Invoke(
                                Member($"{Generated}.ApiGraphQLErrors", "Error"),
                                new CodeExpression[] { Literal(error.Name), Literal(error.GraphQLCode) }.Concat(ServerEmit.ErrorMembers(error, value))
                            )
                        ),
                    ],
                    operation.ResponseNullable ? () => [Return(Null)] : null
                )
            );
            returnType = operation.Kind == RequestKind.Void
                ? Type("bool")
                : Type(operation.Union.Nullable && !operation.ResponseType!.EndsWith("?", StringComparison.Ordinal) ? operation.ResponseType + "?" : operation.ResponseType!);
        }
        else if (operation.Kind == RequestKind.Void)
        {
            // GraphQL has no void: a void mutation answers true.
            body.Add(Statement(Await(send)));
            body.Add(Return(True));
            returnType = Type("bool");
        }
        else
        {
            body.Add(Return(Await(send)));
            returnType = Type(operation.ResponseType!);
        }

        var attributes = new List<CodeAttribute> { Attribute("global::HotChocolate.GraphQLName", Arg(Literal(operation.GraphQLField))) };
        if (operation.Summary is { } summary) attributes.Add(Attribute("global::HotChocolate.GraphQLDescription", Arg(Literal(operation.Description is { } d ? summary + "\n\n" + d : summary))));
        if (operation.IsDeprecated) attributes.Add(Attribute("global::HotChocolate.GraphQLDeprecated", Arg(Literal(operation.DeprecationReason))));
        foreach (var policy in operation.Policies) attributes.Add(Attribute("global::HotChocolate.Authorization.Authorize", Arg("Policy", Literal(policy))));
        if (!operation.Roles.IsEmpty) attributes.Add(Attribute("global::HotChocolate.Authorization.Authorize", Arg("Roles", NewArray(Type("string"), operation.Roles.Select(r => (CodeExpression)Literal(r))))));
        if (operation.AllowAnonymous) attributes.Add(Attribute("global::HotChocolate.Authorization.AllowAnonymous"));
        if (hasDirectives) attributes.AddRange(Published(operation));

        return Method(
                            Modifiers(SyntaxKind.PublicKeyword, SyntaxKind.AsyncKeyword),
                            Task(returnType),
                            operation.Name,
                            Parameters(
                                Parameter(Type(operation.WireType), "request"),
                                Parameter(Type("global::HotChocolate.Resolvers.IResolverContext"), "context"),
                                Parameter(Type(CancellationTokenType), Ct)
                            ),
                            body
                        )
                       .WithAttributeLists(attributes);
        // No doc comment: HotChocolate would describe the field with it when the operation has no summary of its own.
    }

    // What the request's access rules ask, for the clients and gateways that read the schema: @requiresScopes with a list for each set of scopes
    // that is enough, or @authenticated where the rules name none. HotChocolate asks neither, and the mediator all of the rules.
    private static IEnumerable<CodeAttribute> Published(OperationModel operation)
    {
        if (!operation.HasAccessRules) return [];
        var published = ScopeAlternatives.Of(operation.AccessRules).Alternatives;
        return published.IsEmpty
            ? [Attribute($"global::{Directives}.Authenticated")]
            : published.Select(scopes => Attribute($"global::{Directives}.RequiresScopes", [.. scopes.Select(scope => Arg(Literal(scope)))]));
    }

    private const string GraphQLHelpers = """
// <auto-generated/>
#nullable enable
#pragma warning disable
namespace Rocket.Surgery.LaunchPad.Api.Generated.GraphQL
{
    /// <summary>
    ///     Answers an error case of a union response: a GraphQL error whose <c>extensions.code</c> is the case's code (<c>NOT_FOUND</c>), with
    ///     the case name in <c>extensions.case</c> and the case's members as extensions (<c>name, value</c> pairs).
    /// </summary>
    [global::Microsoft.CodeAnalysis.EmbeddedAttribute]
    internal static class ApiGraphQLErrors
    {
        public static global::HotChocolate.GraphQLException Error(string caseName, string code, params object?[] members)
        {
            var error = global::HotChocolate.ErrorBuilder.New().SetMessage(caseName).SetCode(code).SetExtension("case", caseName);
            for (var i = 0; i + 1 < members.Length; i += 2)
            {
                // A case with problem data (Rocket.Surgery.LaunchPad.Foundation.IProblemDetailsData) passes it under reserved keys: its detail
                // is the message and its properties are extensions.
                switch ((string)members[i]!)
                {
                    case "$detail":
                        if (members[i + 1] is string { Length: > 0 } detail) error.SetMessage(detail);
                        break;
                    case "$properties":
                        foreach (var property in members[i + 1] as global::System.Collections.Generic.IEnumerable<global::System.Collections.Generic.KeyValuePair<string, object?>> ?? [])
                        {
                            error.SetExtension(property.Key, property.Value);
                        }

                        break;
                    case var key when key.StartsWith("$", global::System.StringComparison.Ordinal):
                        if (members[i + 1] is { } value) error.SetExtension(key.Substring(1), value);
                        break;
                    default: error.SetExtension((string)members[i]!, Extension(members[i + 1])); break;
                }
            }

            return new global::HotChocolate.GraphQLException(error.Build());
        }

        // The errors of a validation problem, by the path of their member: HotChocolate writes a dictionary of objects, and any other dictionary
        // or object as its type name.
        private static object? Extension(object? value)
        {
            var extension = new global::System.Collections.Generic.Dictionary<string, object?>(global::System.StringComparer.Ordinal);
            switch (value)
            {
                case global::System.Collections.Generic.IEnumerable<global::System.Collections.Generic.KeyValuePair<string, string[]>> messages:
                    foreach (var message in messages) extension[message.Key] = message.Value;
                    return extension;
__FAILURES__                default: return value;
            }
        }
__FAILURE__    }
}
""";

    // Only where the project has Foundation, whose cases they are.
    private const string FailuresCase = """
                case global::System.Collections.Generic.IEnumerable<global::System.Collections.Generic.KeyValuePair<string, global::Rocket.Surgery.LaunchPad.Foundation.ValidationError[]>> errors:
                    foreach (var error in errors) extension[error.Key] = global::System.Array.ConvertAll(error.Value, Failure);
                    return extension;

""";

    private const string FailureHelper = """

        private static object? Failure(global::Rocket.Surgery.LaunchPad.Foundation.ValidationError error)
        {
            var arguments = new global::System.Collections.Generic.Dictionary<string, object?>(global::System.StringComparer.Ordinal);
            foreach (var argument in error.Arguments) arguments[argument.Key] = argument.Value;
            return new global::System.Collections.Generic.Dictionary<string, object?>(global::System.StringComparer.Ordinal)
            {
                ["code"] = error.Code,
                ["message"] = error.Message,
                ["arguments"] = arguments,
            };
        }

""";
}

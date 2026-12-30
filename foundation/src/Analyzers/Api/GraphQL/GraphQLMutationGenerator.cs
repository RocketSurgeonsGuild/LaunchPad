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
        var hosts = HostPipeline.Hosts(context, HostKind.GraphQLMutation);
        // HotChocolate has the directives since 16.
        var hasDirectives = context.CompilationProvider.Select(static (compilation, _) => compilation.GetTypeByMetadataName($"{Directives}.RequiresScopesAttribute") is { });
        context.RegisterSourceOutput(hosts.Combine(hasDirectives), static (output, models) => Emit(output, models.Left, models.Right));
    }

    private const string Directives = "HotChocolate.Types.Composite";
    private const string Generated = "global::Rocket.Surgery.LaunchPad.Api.Generated.GraphQL";

    private static void Emit(SourceProductionContext output, EquatableArray<HostModel> hosts, bool hasDirectives)
    {
        // The helpers use the transport's library, so only a project with a host of this kind gets them.
        if (!hosts.IsEmpty) output.AddSource("Rocket.Surgery.LaunchPad.Api.Generated.GraphQLHelpers.g.cs", GraphQLHelpers);
        var fields = new Dictionary<string, HostModel>(StringComparer.Ordinal);
        var hintNames = new HintNames();
        foreach (var host in hosts)
        {
            foreach (var diagnostic in host.Diagnostics) output.ReportDiagnostic(diagnostic.ToDiagnostic());
            if (host.Profile is not { } profile) continue;

            var operations = new List<(OperationModel Operation, string Service)>();
            foreach (var operation in host.Operations)
            {
                if (operation.Kind == RequestKind.Stream)
                {
                    output.ReportDiagnostic(DiagnosticInfo.Create(ApiDiagnostics.StreamOnGraphQL, operation.Location, operation.Name, host.Name).ToDiagnostic());
                    continue;
                }

                if (operation.GraphQLIsQuery)
                {
                    output.ReportDiagnostic(DiagnosticInfo.Create(ApiDiagnostics.WrongGraphQLHostKind, operation.Location, operation.Name, "query", host.Name, "mutation").ToDiagnostic());
                    continue;
                }

                // Every mutation host extends the one Mutation type, so a field name is taken once across all of them.
                if (fields.TryGetValue(operation.GraphQLField, out var other))
                {
                    output.ReportDiagnostic(DiagnosticInfo.Create(ApiDiagnostics.DuplicateGraphQLField, operation.Location, operation.GraphQLField, other == host ? host.Name : $"{other.Name} and {host.Name}").ToDiagnostic());
                    continue;
                }

                if (ServerDispatch.ServiceType(profile, operation) is not { } service)
                {
                    output.ReportDiagnostic(
                        DiagnosticInfo.Create(ApiDiagnostics.FeatureSkipped, operation.Location, operation.Name, host.Name, $"the {profile.Name} profile cannot dispatch {ServerEmit.KindName(operation.Kind)} operations")
                                      .ToDiagnostic()
                    );
                    continue;
                }

                fields[operation.GraphQLField] = host;
                operations.Add((operation, service));
            }

            output.AddSource(hintNames.Add(host.FullyQualifiedName, ".GraphQL.g.cs"), Write(host, profile, operations, hasDirectives));
        }
    }

    private static string Write(HostModel host, ProfileModel profile, List<(OperationModel Operation, string Service)> operations, bool hasDirectives)
    {
        var version = typeof(GraphQLMutationGenerator).Assembly.GetName().Version;
        var mutations = Class(
                            host.Name,
                            Modifiers(Accessibility(host.Accessibility), SyntaxKind.PartialKeyword),
                            operations.Select(o => Resolver(host, profile, o.Operation, o.Service, hasDirectives))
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
        foreach (var (wire, name) in operations.Where(o => o.Operation.WireNeedsGraphQLName).Select(o => (o.Operation.WireType, o.Operation.WireGraphQLName)).Distinct())
        {
            registrations.Add(Statement(Named("AddInputObjectType", wire, name)));
        }

        foreach (var (type, name) in operations.Where(o => o.Operation.ResponseGraphQLName is { } && o.Operation.ResponseIsMessage)
                                               .Select(o => (o.Operation.ResponseTypeNotNull!, o.Operation.ResponseGraphQLName!))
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
                          .Summary($"Adds the mutations of <see cref=\"{host.Name}\" /> and names their input and response types.");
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

    private static CodeMethod Resolver(HostModel host, ProfileModel profile, OperationModel operation, string service, bool hasDirectives)
    {
        var (Call, Awaited) = ServerDispatch.Send(profile, operation, Id("__request"), Id(Ct));
        var body = new List<CodeStatement>
        {
            ThrowIfNull("request"),
            // The sender comes from the request's services, not a parameter: some are internal to the project.
            Var(ServerDispatch.SenderParameter, GetRequiredService(Type(service), Member(Id("context"), "Services"))),
            Var("__request", operation.InputType is { } ? Invoke(Member(Id("request"), "Create")) : Id("request")),
        };
        CodeType returnType;
        if (operation.Union is { })
        {
            // A union: the value case is the field's value (true when void); each error case is a GraphQL error with its code, and its case
            // name in extensions.case. A nullable union makes the field nullable.
            body.Add(Var("__response", Await(Call)));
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
            body.Add(Statement(Await(Call)));
            body.Add(Return(True));
            returnType = Type("bool");
        }
        else
        {
            body.Add(Return(Await(Call)));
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

        // The errors of a validation problem, by property name: HotChocolate writes a dictionary of objects, and any other dictionary as its
        // type name.
        private static object? Extension(object? value)
        {
            if (value is not global::System.Collections.Generic.IEnumerable<global::System.Collections.Generic.KeyValuePair<string, string[]>> errors) return value;
            var extension = new global::System.Collections.Generic.Dictionary<string, object?>(global::System.StringComparer.Ordinal);
            foreach (var error in errors) extension[error.Key] = error.Value;
            return extension;
        }
    }
}
""";
}

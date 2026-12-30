using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;
using Rocket.Surgery.LaunchPad.Mediators;

namespace Rocket.Surgery.LaunchPad.Analyzers.Idempotency;

/// <summary>
///     Idempotency keys (docs/adr/0016-idempotency-is-a-mediator-behavior.md): for each mediator request answered once that has an
///     <c>[IdempotencyKey]</c> member, writes the <c>IIdempotentRequest</c> the idempotency behavior reads its key through and stores its
///     response with, and registers it.
/// </summary>
/// <remarks>
///     <para>
///         Foundation's <c>LaunchPadIdempotencyBehavior</c> template, in each Keryx host, is generic: it can't read a member it doesn't know
///         or make the case of a union it doesn't know. It resolves an <c>IIdempotentRequest&lt;TRequest, TResponse&gt;</c>, which this
///         generator writes where the request is declared and registers in <c>AddLaunchPadIdempotentRequests</c>, the extension Foundation's
///         <c>LaunchPadIdempotentRequestsJoint</c> template calls. The registrations are written only where that joint is.
///     </para>
///     <para>
///         A response is stored as the name of its case and the case's value, written through the application's JSON options, so it is read
///         back without reflection. A <c>Problem</c> case is stored as the standard problem it is; a problem of another kind is not stored.
///         Neither is a refusal, a case that answers 401 or 403: a caller who signs in or is given the right sends the request again with the same key.
///     </para>
///     <para>
///         A misused key is answered through the response's cases: a key sent again with a different request (compared by a hash of the
///         request's JSON without the key member) with <c>UnprocessableEntity</c>, and a key whose first request is still running with
///         <c>Conflict</c>. The generator writes what makes each case, or the <c>Problem</c> case where the union has none.
///     </para>
///     <para>An <c>[IdempotencyKey]</c> member that isn't a string is LPAD1049; a response that can't carry both answers is LPAD1051.</para>
/// </remarks>
[Generator]
public sealed class IdempotentRequestGenerator : IIncrementalGenerator
{
    private const string RegistrationNamespace = "Rocket.Surgery.LaunchPad.Foundation.Generated";
    private const string RegistrationJoint = RegistrationNamespace + ".LaunchPadIdempotentRequestsJoint";
    private const string DescriptorInterface = "global::Rocket.Surgery.LaunchPad.Foundation.IIdempotentRequest";
    private const string Response = "global::Rocket.Surgery.LaunchPad.Foundation.IdempotentResponse";
    private const string Options = "global::System.Text.Json.JsonSerializerOptions";
    private const string Entry = "global::Rocket.Surgery.LaunchPad.Foundation.IdempotencyEntry";
    private const string ProblemName = "Rocket.Surgery.LaunchPad.Foundation.Problem";
    private const string UnprocessableEntityName = "Rocket.Surgery.LaunchPad.Foundation.UnprocessableEntity";
    private const string ConflictName = "Rocket.Surgery.LaunchPad.Foundation.Conflict";
    private const string JsonPropertyNameName = "System.Text.Json.Serialization.JsonPropertyNameAttribute";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var requests = context
                      .SyntaxProvider.CreateSyntaxProvider(
                           static (node, _) => node is TypeDeclarationSyntax { BaseList: { } },
                           static (syntaxContext, _) => Read(syntaxContext)
                       )
                      .Where(static model => model is { })
                      .Select(static (model, _) => model!)
                      .WithTrackingName("IdempotentRequests");

        context.RegisterSourceOutput(
            requests,
            static (output, model) =>
            {
                if (model.Diagnostic is { } diagnostic) output.ReportDiagnostic(diagnostic.ToDiagnostic());
            }
        );

        // The registrations, where the template's joint that calls them is: a template is the project's own source, so this generator sees it.
        var hasRegistrationJoint = context.CompilationProvider.Select(static (compilation, _) => compilation.Assembly.GetTypeByMetadataName(RegistrationJoint) is { });
        var registrations = requests
                           .Collect()
                           .Combine(hasRegistrationJoint)
                           .Select(
                                static (pair, _) => pair.Right
                                    ? pair.Left.Select(model => model.Request).OfType<IdempotentRequestModel>().OrderBy(model => model.Request, StringComparer.Ordinal).ToEquatableArray()
                                    : (EquatableArray<IdempotentRequestModel>?)null
                            )
                           .WithTrackingName("IdempotentRequestRegistrations");
        context.RegisterSourceOutput(registrations, static (output, models) => Emit(output, models));
    }

    private static ReadModel? Read(GeneratorSyntaxContext context)
    {
        var declaration = (TypeDeclarationSyntax)context.Node;
        return context.SemanticModel.GetDeclaredSymbol(declaration) is not INamedTypeSymbol request
            ? null
            : request.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() != declaration
            ? null
            : request.IsAbstract || request.IsGenericType
            ? null
            : KeyMember(request) is not { } key
            ? null
            : key.Type.SpecialType != SpecialType.System_String
            ? new(
                null,
                DiagnosticInfo.Create(ApiDiagnostics.IdempotencyKeyNotString, LocationInfo.From(key.Locations.FirstOrDefault()), request.Name, key.Name, key.Type.ToDisplayString())
            )
            : ResponseOf(request) is not { } response
            ? null
            : MisuseCases(response) is not var (reused, inUse)
            ? new(
                null,
                DiagnosticInfo.Create(ApiDiagnostics.IdempotentRequestWithoutCases, LocationInfo.From(request), request.ToDisplayString(), response.ToDisplayString())
            )
            : new(
                new(request.FullyQualified(), response.FullyQualified(), request.ToDisplayString(), key.Name, JsonName(key), CanBeNull(response), Cases(response), reused, inUse),
                null
            );
    }

    // The cases a misused key is answered with: UnprocessableEntity for a key reused with a different request and Conflict for one still in
    // use, each made as that case or, where the union has none, as its Problem case. Null when the response can't carry both (LPAD1051).
    private static (string Reused, string InUse)? MisuseCases(ITypeSymbol response)
    {
        var underlying = response is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var inner] } ? inner : response;
        var type = underlying.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
        if (!UnionResults.TryRead(type, out var union, out var cases, out _)) return null;
        var problem = cases.Any(c => c.Is(ProblemName));
        var reused = cases.Any(c => c.Is(UnprocessableEntityName)) ? "global::" + UnprocessableEntityName : problem ? "global::" + ProblemName : null;
        var inUse = cases.Any(c => c.Is(ConflictName)) ? "global::" + ConflictName : problem ? "global::" + ProblemName : null;
        if (reused is null || inUse is null) return null;
        var made = union.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualified();
        return ($"new {made}(({reused})problem)", $"new {made}(({inUse})problem)");
    }

    // The key member's name in the request's JSON, which the hash leaves out: its [JsonPropertyName], or its name as the application's naming
    // policy writes it.
    private static string JsonName(IPropertySymbol key)
    {
        foreach (var attribute in key.GetAttributes())
        {
            if (attribute.AttributeClass.Is(JsonPropertyNameName) && attribute.ConstructorArguments is [{ Value: string name }])
            {
                return SymbolDisplay.FormatLiteral(name, true);
            }
        }

        var literal = SymbolDisplay.FormatLiteral(key.Name, true);
        return $"options.PropertyNamingPolicy?.ConvertName({literal}) ?? {literal}";
    }

    // The first public property of the request, its base types included, that carries [IdempotencyKey].
    private static IPropertySymbol? KeyMember(INamedTypeSymbol request)
    {
        for (var type = request; type is { }; type = type.BaseType)
        {
            foreach (var member in type.GetMembers())
            {
                if (member is IPropertySymbol { IsStatic: false, DeclaredAccessibility: Accessibility.Public, GetMethod: { } } property
                 && property.GetAttributes().Any(a => a.AttributeClass.Is(KnownNames.IdempotencyKeyAttribute)))
                {
                    return property;
                }
            }
        }

        return null;
    }

    // The response of a request that is answered once with a value. A stream or a request with no response has nothing to replay.
    private static ITypeSymbol? ResponseOf(INamedTypeSymbol request)
    {
        foreach (var implemented in request.AllInterfaces)
        {
            foreach (var kind in MediatorLibraries.Keryx.Requests)
            {
                if (!implemented.Is(kind.MetadataName) || implemented.TypeArguments.Length <= kind.ResponseTypeArgumentIndex) continue;
                if (kind.Shape is not MediatorRequestShape.Unary) return null;
                var response = implemented.TypeArguments[kind.ResponseTypeArgumentIndex];
                return UnionResults.IsUnit(response) ? null : response;
            }
        }

        return null;
    }

    private static bool CanBeNull(ITypeSymbol response) =>
        response.IsReferenceType || response.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;

    // What each stored case is: its concrete type, the case of the response it is made as, and how the response's value is read.
    private static ResponseModel Cases(ITypeSymbol response)
    {
        var underlying = response is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var inner] } ? inner : response;
        var type = underlying.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
        if (!UnionResults.TryRead(type, out var union, out var cases, out var valueInterface))
        {
            return new(type.FullyQualified(), false, null, new[] { new CaseModel(Name(type), type.FullyQualified(), type.FullyQualified(), false) }.ToEquatableArray());
        }

        var stored = new List<(ITypeSymbol Concrete, ITypeSymbol Declared, int Depth)>();
        var unit = false;
        foreach (var declared in cases)
        {
            if (UnionResults.IsUnit(declared))
            {
                unit = true;
                continue;
            }

            foreach (var concrete in UnionResults.Expand(declared))
            {
                if (concrete.IsAbstract || stored.Any(s => SymbolEqualityComparer.Default.Equals(s.Concrete, concrete))) continue;
                stored.Add((concrete, declared, Depth(concrete)));
            }
        }

        // A value whose name looks like a refusal is what the handler did, so its key is kept. A standard error case is never a value.
        var value = UnionResults.ValueCase(cases);
        var kept = UnionResults.IsProblemData(value) ? null : value;
        // The most derived first, so a case is never matched by one it derives from.
        var models = stored.OrderByDescending(s => s.Depth)
                           .Select(
                                s => new CaseModel(
                                    Name(s.Concrete),
                                    s.Concrete.FullyQualified(),
                                    s.Declared.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualified(),
                                    false,
                                    !SymbolEqualityComparer.Default.Equals(s.Concrete, kept) && UnionResults.Status(s.Concrete) is { Status: 401 or 403 }
                                )
                            )
                           .ToList();
        if (unit) models.Add(new(MediatorLibraries.UnitType, "global::" + MediatorLibraries.UnitType, "global::" + MediatorLibraries.UnitType, true));
        return new(union.FullyQualified(), true, valueInterface, models.ToEquatableArray());
    }

    private static string Name(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace("global::", "");

    private static int Depth(ITypeSymbol type)
    {
        var depth = 0;
        for (var current = type.BaseType; current is { }; current = current.BaseType) depth++;
        return depth;
    }

    // AddLaunchPadIdempotentRequests, which Foundation's LaunchPadIdempotentRequestsJoint template calls: [Embedded] like the joint, so an
    // assembly never sees the copy a referenced assembly wrote for itself.
    private static void Emit(SourceProductionContext output, EquatableArray<IdempotentRequestModel>? models)
    {
        if (models is not { } requests) return;

        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("#nullable enable");
        sb.Append("namespace ").Append(RegistrationNamespace).AppendLine(";");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine("///     Registers what the idempotency behavior reads the key of each request of this assembly with an <c>[IdempotencyKey]</c> member");
        sb.AppendLine("///     through, and stores its response with.");
        sb.AppendLine("/// </summary>");
        sb.Append("[global::System.CodeDom.Compiler.GeneratedCode(\"")
          .Append(AssemblyInfo.Project.AssemblyName)
          .Append("\", \"")
          .Append(AssemblyInfo.Attributes.FileVersion)
          .AppendLine("\"), global::Microsoft.CodeAnalysis.EmbeddedAttribute, global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.AppendLine("internal static class LaunchPadIdempotentRequests");
        sb.AppendLine("{");
        sb.AppendLine("    /// <summary>Registers each request's <c>IIdempotentRequest</c>, unless one is registered already.</summary>");
        sb.AppendLine("    /// <param name=\"services\">The services.</param>");
        sb.AppendLine("    /// <returns>The services.</returns>");
        sb.AppendLine("    internal static global::Microsoft.Extensions.DependencyInjection.IServiceCollection AddLaunchPadIdempotentRequests(this global::Microsoft.Extensions.DependencyInjection.IServiceCollection services)");
        sb.AppendLine("    {");
        for (var index = 0; index < requests.Length; index++)
        {
            sb.Append("        global::Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<")
              .Append(DescriptorInterface)
              .Append('<')
              .Append(requests[index].Request)
              .Append(", ")
              .Append(requests[index].Response)
              .Append(">, Request")
              .Append(index)
              .AppendLine(">(services);");
        }

        sb.AppendLine("        return services;");
        sb.AppendLine("    }");
        for (var index = 0; index < requests.Length; index++)
        {
            sb.AppendLine();
            EmitRequest(sb, index, requests[index]);
        }

        sb.AppendLine("}");
        output.AddSource("LaunchPadIdempotentRequests.g.cs", sb.ToString());
    }

    private static void EmitRequest(StringBuilder sb, int index, IdempotentRequestModel model)
    {
        var cases = model.Cases;
        sb.Append("    private sealed class Request").Append(index).Append(" : ").Append(DescriptorInterface).Append('<').Append(model.Request).Append(", ").Append(model.Response).AppendLine(">");
        sb.AppendLine("    {");
        sb.Append("        public string Operation => \"").Append(model.Operation).AppendLine("\";");
        sb.AppendLine();
        sb.Append("        public string? GetKey(").Append(model.Request).Append(" request) => request.").Append(model.KeyMember).AppendLine(";");
        sb.AppendLine();
        sb.Append("        public string Hash(").Append(model.Request).Append(" request, ").Append(Options).AppendLine(" options) =>");
        sb.Append("            ").Append(Entry).Append(".HashOf(request, ").Append(model.KeyJsonName).AppendLine(", options);");
        sb.AppendLine();
        sb.Append("        public ").Append(model.Response).AppendLine(" KeyReused(global::Rocket.Surgery.LaunchPad.Foundation.UnprocessableEntity problem) =>");
        sb.Append("            ").Append(model.KeyReused).AppendLine(";");
        sb.AppendLine();
        sb.Append("        public ").Append(model.Response).AppendLine(" KeyInUse(global::Rocket.Surgery.LaunchPad.Foundation.Conflict problem) =>");
        sb.Append("            ").Append(model.KeyInUse).AppendLine(";");
        sb.AppendLine();
        sb.Append("        public byte[]? Write(").Append(model.Response).Append(" response, ").Append(Options).AppendLine(" options)");
        sb.AppendLine("        {");
        sb.AppendLine(
            model.CanBeNull
                ? $"            if (response is not {{ }} value) return {Response}.Write(\"null\");"
                : "            var value = response;"
        );
        if (!cases.IsUnion)
        {
            sb.Append("            return ").Append(Response).Append(".Write(\"").Append(cases.Cases[0].Name).AppendLine("\", value, options);");
        }
        else
        {
            var read = cases.ValueInterface is { } valueInterface ? $"(({valueInterface})value).Value" : "value.Value";
            sb.Append("            return ").Append(read).AppendLine(" switch");
            sb.AppendLine("            {");
            foreach (var unionCase in cases.Cases)
            {
                if (unionCase.IsRefusal)
                {
                    // An arm of its own, and in its place: a case it derives from would store it.
                    sb.Append("                ").Append(unionCase.Type).AppendLine(" => null,");
                    continue;
                }

                sb.Append("                ")
                  .Append(unionCase.Type)
                  .Append(unionCase.IsUnit ? " => " : " found => ")
                  .Append(Response)
                  .Append(".Write(\"")
                  .Append(unionCase.Name)
                  .Append(unionCase.IsUnit ? "\")," : "\", found, options),")
                  .AppendLine();
            }

            // A case the generator doesn't know, a problem of another kind: nothing is stored.
            sb.AppendLine("                _ => null,");
            sb.AppendLine("            };");
        }

        sb.AppendLine("        }");
        sb.AppendLine();
        sb.Append("        public bool TryRead(global::System.ReadOnlyMemory<byte> entry, ")
          .Append(Options)
          .Append(" options, [global::System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out ")
          .Append(model.Response)
          .AppendLine(" response)");
        sb.AppendLine("        {");
        sb.Append("            var stored = ").Append(Response).AppendLine(".Open(entry);");
        sb.AppendLine("            switch (stored.Case)");
        sb.AppendLine("            {");
        if (model.CanBeNull)
        {
            sb.AppendLine("                case \"null\":");
            sb.AppendLine("                    response = default!;");
            sb.AppendLine("                    return true;");
        }

        // A refusal that was stored before LaunchPad stopped storing them isn't read either: the request runs.
        foreach (var unionCase in cases.Cases.Where(it => !it.IsRefusal))
        {
            var value = unionCase.IsUnit ? $"default({unionCase.Type})" : $"stored.Read<{unionCase.Type}>(options)";
            sb.Append("                case \"").Append(unionCase.Name).AppendLine("\":");
            sb.Append("                    response = ")
              .Append(cases.IsUnion ? $"new {cases.Type}(({unionCase.Case}){value})" : value)
              .AppendLine(";");
            sb.AppendLine("                    return true;");
        }

        sb.AppendLine("                default:");
        sb.AppendLine("                    response = default!;");
        sb.AppendLine("                    return false;");
        sb.AppendLine("            }");
        sb.AppendLine("        }");
        sb.AppendLine("    }");
    }

    private sealed record ReadModel(IdempotentRequestModel? Request, DiagnosticInfo? Diagnostic);

    /// <summary>An idempotent request: what its <c>IIdempotentRequest</c> implementation is written from.</summary>
    /// <param name="Request">The request, fully qualified.</param>
    /// <param name="Response">The response the request is answered with, fully qualified, as the request declares it.</param>
    /// <param name="Operation">The operation's name, which its keys are stored under.</param>
    /// <param name="KeyMember">The <c>[IdempotencyKey]</c> member.</param>
    /// <param name="KeyJsonName">The expression of the key member's name in the request's JSON, which the hash leaves out.</param>
    /// <param name="CanBeNull">The response can be null.</param>
    /// <param name="Cases">What is stored.</param>
    /// <param name="KeyReused">The expression that makes the response to a key reused with a different request, from <c>problem</c>.</param>
    /// <param name="KeyInUse">The expression that makes the response to a key whose first request is still running, from <c>problem</c>.</param>
    private sealed record IdempotentRequestModel(
        string Request,
        string Response,
        string Operation,
        string KeyMember,
        string KeyJsonName,
        bool CanBeNull,
        ResponseModel Cases,
        string KeyReused,
        string KeyInUse
    );

    /// <summary>The response of an idempotent request, and the cases its answer can be stored as.</summary>
    /// <param name="Type">The union, or the response's type when it isn't one.</param>
    /// <param name="IsUnion">Whether the response is a union.</param>
    /// <param name="ValueInterface">The <c>IUnion</c> to read the union's <c>Value</c> through, when it isn't public.</param>
    /// <param name="Cases">The cases, the most derived first.</param>
    private sealed record ResponseModel(string Type, bool IsUnion, string? ValueInterface, EquatableArray<CaseModel> Cases);

    /// <summary>A case of the response.</summary>
    /// <param name="Name">The name the case is stored under: its type's full name.</param>
    /// <param name="Type">The case's concrete type.</param>
    /// <param name="Case">The case of the union it is made as (<c>Problem</c> for a standard problem it stands for).</param>
    /// <param name="IsUnit">The mediator's unit type, which is stored without a value.</param>
    /// <param name="IsRefusal">Whether the case refuses the caller (401 or 403), which is never stored.</param>
    private sealed record CaseModel(string Name, string Type, string Case, bool IsUnit, bool IsRefusal = false);
}

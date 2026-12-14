using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.Patch;

/// <summary>
///     Writes the patch helper of each patch operation: <c>HandlePatch</c>, for a partial class that implements a partial
///     <c>GetRequest</c> for a request that tracks the changes to another operation's request (<c>IPropertyTracking&lt;TRequest&gt;</c>).
/// </summary>
/// <remarks>
///     <para>
///         Keryx finds a handler by the <c>Handle</c> method the application writes, and one generator can't see what another writes, so the
///         application writes the handler and calls the helper from it:
///         <c>private ValueTask&lt;TResponse&gt; Handle(TPatch request, CancellationToken cancellationToken) =&gt; HandlePatch(request, cancellationToken);</c>.
///         It implements <c>GetRequest(TPatch, CancellationToken)</c> to load the current request; this generator declares that partial method
///         and writes <c>HandlePatch</c>, which applies the patch to the current request and sends the result through the mediator, so its
///         behaviors (validation among them) run like for any other request.
///     </para>
///     <para>
///         The helper has <c>GetRequest</c>'s parameters and task type (<c>Task</c> or <c>ValueTask</c>), and answers the full request's
///         response. The sender is the constructor parameter, field or property that is a Keryx <c>ISender</c> (an <c>IMediator</c> is one).
///     </para>
/// </remarks>
[Generator]
public sealed class PatchHandlerGenerator : IIncrementalGenerator
{
    internal const string PropertyTracking = "Rocket.Surgery.LaunchPad.Foundation.IPropertyTracking`1";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var candidates = context.SyntaxProvider
                                .CreateSyntaxProvider(
                                     static (node, _) => node is ClassDeclarationSyntax declaration
                                      && declaration.Modifiers.Any(m => m.Text == "partial")
                                      && declaration.Members.Any(IsGetRequest),
                                     static (syntax, cancellationToken) =>
                                         syntax.SemanticModel.GetDeclaredSymbol(syntax.Node, cancellationToken) is INamedTypeSymbol type
                                             ? type.MetadataName()
                                             : null
                                 )
                                .Where(static name => name is { })
                                .Select(static (name, _) => name!)
                                .Collect()
                                .Select(static (names, _) => names.Distinct().OrderBy(n => n, StringComparer.Ordinal).ToEquatableArray())
                                .WithTrackingName("PatchHandlerCandidates");

        var handlers = candidates
                      .Combine(context.CompilationProvider)
                      .Select(
                           static (pair, cancellationToken) =>
                           {
                               var (names, compilation) = pair;
                               if (names.IsEmpty
                                || ProfileResolver.Resolve(compilation).Profile is not { } profile
                                || compilation.GetTypeByMetadataName(PropertyTracking) is not { } propertyTracking)
                               {
                                   return PatchHandlers.Empty;
                               }

                               var types = names.Select(name => compilation.GetTypeByMetadataName(name)).OfType<INamedTypeSymbol>().ToArray();
                               return new(types.SelectMany(type => Read(type, profile, propertyTracking, cancellationToken)).ToEquatableArray());
                           }
                       )
                      .WithTrackingName("PatchHandlers");

        context.RegisterSourceOutput(handlers, static (output, models) => Emit(output, models));
    }

    private static IEnumerable<PatchHandlerModel> Read(
        INamedTypeSymbol type,
        ProfileModel profile,
        INamedTypeSymbol propertyTracking,
        CancellationToken cancellationToken
    )
    {
        foreach (var getRequest in type.GetMembers(GetRequestMethod).OfType<IMethodSymbol>())
        {
            cancellationToken.ThrowIfCancellationRequested();
            // The application's half of the partial method; one it declared in full is its own business.
            if (getRequest.PartialDefinitionPart is { } || !getRequest.DeclaringSyntaxReferences.Any(r => r.GetSyntax(cancellationToken) is MethodDeclarationSyntax m && IsGetRequest(m))) continue;
            if (getRequest.Parameters is not [{ Type: INamedTypeSymbol patch }, ..]) continue;
            var tracking = FindInterface(patch, propertyTracking);
            if (tracking?.TypeArguments[0] is not INamedTypeSymbol request) continue;

            var location = LocationInfo.From(type);
            var diagnostics = new List<DiagnosticInfo>();
            var nonPartial = FirstNonPartial(type);
            if (nonPartial is { })
            {
                diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.PatchHandlerNotPartial, location, type.Name, nonPartial.Name));
            }

            // The response the patched request is sent for: the full request's, read from its request interface.
            var response = Response(profile, request);
            if (response is null)
            {
                diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.PatchHandlerNotSupported, location, type.Name, patch.Name, request.ToDisplayString(), profile.Name));
            }

            var sender = getRequest.IsStatic ? null : FindSender(type, IsSender(profile.SenderType.Replace("global::", "")));
            if (sender is null)
            {
                diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.PatchHandlerWithoutSender, location, type.Name, patch.Name, profile.SenderType.Replace("global::", "")));
            }

            var asyncShape = AsyncShape(getRequest.ReturnType, request);
            if (asyncShape is null)
            {
                diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.PatchHandlerNotAsync, location, type.Name, getRequest.ReturnType.ToDisplayString(), request.ToDisplayString()));
            }

            var entityTag = EntityTag(patch, request, out var unmatched);
            if (unmatched is { })
            {
                diagnostics.Add(
                    DiagnosticInfo.Create(ApiDiagnostics.PatchEntityTagWithoutTarget, LocationInfo.From(unmatched) ?? location, patch.Name, unmatched.Name, request.ToDisplayString(), unmatched.Type.ToDisplayString())
                );
            }

            var parameters = getRequest.Parameters
                                       .Select(p => new PatchParameter(p.Type.FullyQualifiedNullable(), p.Name, p.Type.Is("System.Threading.CancellationToken")))
                                       .ToEquatableArray();

            yield return new(
                type.ContainingNamespace is { IsGlobalNamespace: false } ns ? ns.ToDisplayString() : null,
                Declarations(type),
                type.MetadataName(),
                Accessibility(getRequest.DeclaredAccessibility),
                getRequest.ReturnType.FullyQualifiedNullable(),
                asyncShape ?? "",
                patch.FullyQualified(),
                request.FullyQualified(),
                response?.FullyQualifiedNullable() ?? "",
                parameters,
                sender ?? "",
                profile.SendMethod,
                entityTag,
                diagnostics.ToEquatableArray()
            );
        }
    }

    // The [IfMatch] member of the patch request and the one of the full request it is copied to, after the patch is applied and before the
    // full request is sent, so the full request's handler checks the entity tag for PATCH as it does for PUT. A null replaces what GetRequest
    // loaded: a patch without an entity tag is unconditional, so only a full request whose member may be null takes one from a patch whose
    // member may be null. Otherwise PATCH could change what PUT requires an entity tag to change.
    private static PatchEntityTag? EntityTag(INamedTypeSymbol patch, INamedTypeSymbol request, out IPropertySymbol? unmatched)
    {
        unmatched = null;
        if (IfMatchMember(patch) is not { } source) return null;

        var target = IfMatchMember(request);
        // The member is set with `with` on a record or a struct, and assigned on a class, so a class needs a setter that isn't init only.
        var copies = request.IsRecord || request.IsValueType;
        if (target is not { SetMethod: { } setter }
         || !( copies || !setter.IsInitOnly )
         || setter.DeclaredAccessibility is not ( Microsoft.CodeAnalysis.Accessibility.Public or Microsoft.CodeAnalysis.Accessibility.Internal or Microsoft.CodeAnalysis.Accessibility.ProtectedOrInternal )
         || !Assignable(source.Type, target.Type)
         || MayBeNull(source.Type) && !MayBeNull(target.Type))
        {
            unmatched = source;
            return null;
        }

        return new(source.Name, target.Name, copies);
    }

    // The same type, whatever the nullability of a reference; a value type may become nullable, never the other way.
    private static bool Assignable(ITypeSymbol source, ITypeSymbol target) =>
        source.IsValueType || target.IsValueType
            ? SymbolEqualityComparer.Default.Equals(source, target) || SymbolEqualityComparer.Default.Equals(UnderlyingNullable(target), source)
            : SymbolEqualityComparer.Default.Equals(source.WithNullableAnnotation(NullableAnnotation.NotAnnotated), target.WithNullableAnnotation(NullableAnnotation.NotAnnotated));

    // Whether a member may be null: a nullable value type, or a reference type that is annotated or whose nullability is unknown.
    private static bool MayBeNull(ITypeSymbol type) =>
        UnderlyingNullable(type) is { } || !type.IsValueType && type.NullableAnnotation != NullableAnnotation.NotAnnotated;

    private static ITypeSymbol? UnderlyingNullable(ITypeSymbol type) =>
        type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var underlying] } ? underlying : null;

    // The first instance property of a type, its base types included, that carries [IfMatch].
    private static IPropertySymbol? IfMatchMember(INamedTypeSymbol type)
    {
        for (var current = type; current is { }; current = current.BaseType)
        {
            foreach (var member in current.GetMembers().OfType<IPropertySymbol>())
            {
                if (!member.IsStatic && member.GetAttributes().Any(a => a.AttributeClass.Is(KnownNames.IfMatchAttribute))) return member;
            }
        }

        return null;
    }

    private const string GetRequestMethod = "GetRequest";
    private const string HandlePatchMethod = "HandlePatch";

    private static bool IsGetRequest(MemberDeclarationSyntax member) =>
        member is MethodDeclarationSyntax { Identifier.Text: GetRequestMethod } method && method.Modifiers.Any(m => m.Text == "partial");

    // The response of a unary request: the type argument of the request interface it implements.
    private static ITypeSymbol? Response(ProfileModel profile, INamedTypeSymbol request)
    {
        foreach (var kind in profile.Kinds)
        {
            if (kind.Kind == RequestKind.Stream) continue;
            foreach (var implemented in request.AllInterfaces)
            {
                if (implemented.Is(kind.RequestInterface) && implemented.TypeArguments.Length > kind.ResponseTypeArgumentIndex)
                {
                    return implemented.TypeArguments[kind.ResponseTypeArgumentIndex];
                }
            }
        }

        return null;
    }

    // A lookup, not a switch over the enum: every member a method can declare, and private for the rest.
    private static readonly Dictionary<Accessibility, string> AccessibilityKeywords = new()
    {
        [Microsoft.CodeAnalysis.Accessibility.Public] = "public ",
        [Microsoft.CodeAnalysis.Accessibility.Internal] = "internal ",
        [Microsoft.CodeAnalysis.Accessibility.Protected] = "protected ",
        [Microsoft.CodeAnalysis.Accessibility.ProtectedOrInternal] = "protected internal ",
        [Microsoft.CodeAnalysis.Accessibility.ProtectedAndInternal] = "private protected ",
    };

    private static string Accessibility(Accessibility accessibility) =>
        AccessibilityKeywords.TryGetValue(accessibility, out var keyword) ? keyword : "private ";

    // Task<TRequest> or ValueTask<TRequest>; the generated method awaits the load and the send.
    private static string? AsyncShape(ITypeSymbol returnType, INamedTypeSymbol request) =>
        returnType is INamedTypeSymbol { TypeArguments: [var loaded] } named && SymbolEqualityComparer.Default.Equals(loaded, request)
            ? named.Is("System.Threading.Tasks.Task`1")
                ? "global::System.Threading.Tasks.Task"
                : named.Is("System.Threading.Tasks.ValueTask`1")
                    ? "global::System.Threading.Tasks.ValueTask"
                    : null
            : null;

    private static Func<ITypeSymbol, bool> IsSender(string senderType) =>
        candidate => candidate.Is(senderType) || candidate.AllInterfaces.Any(i => i.Is(senderType));

    private static string? FindSender(INamedTypeSymbol type, Func<ITypeSymbol, bool> isSender)
    {
        // A primary constructor's parameters are in scope in every part of the class.
        var primary = type.InstanceConstructors.FirstOrDefault(
            c => c.DeclaringSyntaxReferences.Any(r => r.GetSyntax() is TypeDeclarationSyntax)
        );
        if (primary?.Parameters.FirstOrDefault(p => isSender(p.Type)) is { } parameter) return parameter.Name;

        var member = type.GetMembers()
                         .FirstOrDefault(
                              m => m switch
                              {
                                  IFieldSymbol { IsImplicitlyDeclared: false, IsStatic: false } f => isSender(f.Type),
                                  IPropertySymbol { IsStatic: false, GetMethod: { } } p => isSender(p.Type),
                                  _ => false,
                              }
                          );
        return member?.Name;
    }

    private static INamedTypeSymbol? FindInterface(INamedTypeSymbol type, INamedTypeSymbol definition)
    {
        foreach (var candidate in type.AllInterfaces)
        {
            if (SymbolEqualityComparer.Default.Equals(candidate.OriginalDefinition, definition))
            {
                return candidate;
            }
        }

        return null;
    }

    // The type or a type that contains it, innermost first, that isn't partial.
    private static INamedTypeSymbol? FirstNonPartial(INamedTypeSymbol type)
    {
        for (var current = type; current is { }; current = current.ContainingType)
        {
            if (!IsPartial(current))
            {
                return current;
            }
        }

        return null;
    }

    // The declarations of the types that contain the type, outermost first, ending with the type itself.
    private static EquatableArray<string> Declarations(INamedTypeSymbol type)
    {
        var declarations = new List<string>();
        for (var current = type; current is { }; current = current.ContainingType)
        {
            declarations.Add(Declaration(current));
        }

        declarations.Reverse();
        return declarations.ToEquatableArray();
    }

    private static bool IsPartial(INamedTypeSymbol type) =>
        type.DeclaringSyntaxReferences.Any(r => r.GetSyntax() is TypeDeclarationSyntax declaration && declaration.Modifiers.Any(m => m.Text == "partial"));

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
        var typeParameters = type.TypeParameters.Length > 0 ? "<" + string.Join(", ", type.TypeParameters.Select(t => t.Name)) + ">" : "";
        return ( type.IsStatic ? "static " : "" ) + "partial " + keyword + " " + type.Name + typeParameters;
    }

    private static void Emit(SourceProductionContext output, PatchHandlers handlers)
    {
        foreach (var handler in handlers.Handlers)
        {
            foreach (var diagnostic in handler.Diagnostics) output.ReportDiagnostic(diagnostic.ToDiagnostic());
            if (!handler.Diagnostics.IsEmpty) continue;
            output.AddSource(handler.MetadataName.Replace('+', '.').Replace('`', '_') + "." + Hint(handler.Patch) + ".Patch.g.cs", Write(handler));
        }
    }

    private static string Hint(string fullyQualified) =>
        new([.. fullyQualified.Replace("global::", "").Select(c => char.IsLetterOrDigit(c) || c == '.' ? c : '_')]);

    private static string Write(PatchHandlerModel handler)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("#nullable enable");
        sb.AppendLine("#pragma warning disable CS1591");
        if (handler.Namespace is { } ns) sb.Append("namespace ").Append(ns).AppendLine(";");
        sb.AppendLine();

        var depth = 0;
        foreach (var container in handler.Containers)
        {
            sb.Append(' ', depth * 4).AppendLine(container);
            sb.Append(' ', depth * 4).AppendLine("{");
            depth++;
        }

        var indent = new string(' ', depth * 4);

        var cancellationToken = handler.Parameters.FirstOrDefault(p => p.IsCancellationToken)?.Name;
        var patch = handler.Parameters.First().Name;
        var tokenArgument = cancellationToken is { } ? ", " + cancellationToken : "";
        var parameters = string.Join(", ", handler.Parameters.Select(p => p.Type + " " + p.Name));
        var arguments = string.Join(", ", handler.Parameters.Select(p => p.Name));

        sb.Append(indent).AppendLine("/// <summary>");
        sb.Append(indent).Append("///     Loads the current <see cref=\"").Append(handler.Request.Replace("global::", "")).Append("\" /> the patch is applied to.").AppendLine();
        sb.Append(indent).AppendLine("/// </summary>");
        sb.Append(indent)
          .Append(handler.Accessibility)
          .Append("partial ")
          .Append(handler.GetRequestReturnType)
          .Append(" GetRequest(")
          .Append(parameters)
          .AppendLine(");");
        sb.AppendLine();

        sb.Append(indent).AppendLine("/// <summary>");
        sb.Append(indent).AppendLine("///     Applies the patch to the current request and sends the result through the mediator, which validates it. Call it from the");
        sb.Append(indent).AppendLine("///     patch request's handler.");
        sb.Append(indent).AppendLine("/// </summary>");
        sb.Append(indent).Append("[global::System.CodeDom.Compiler.GeneratedCode(\"Rocket.Surgery.LaunchPad.Api.Patch\", \"")
          .Append(typeof(PatchHandlerGenerator).Assembly.GetName().Version)
          .AppendLine("\")]");
        sb.Append(indent)
          .Append("private async ")
          .Append(handler.AsyncShape)
          .Append('<')
          .Append(handler.Response)
          .Append("> ")
          .Append(HandlePatchMethod)
          .Append('(')
          .Append(parameters)
          .AppendLine(")");
        sb.Append(indent).AppendLine("{");
        sb.Append(indent).Append("    var current = await GetRequest(").Append(arguments).AppendLine(").ConfigureAwait(false);");
        var sent = patch + ".ApplyChanges(current)";
        if (handler.EntityTag is { } entityTag)
        {
            var value = patch + "." + entityTag.PatchMember;
            sb.Append(indent).AppendLine("    // The patch's entity tag, so the patched request's handler checks it; a null one asks for no check.");
            if (entityTag.With)
            {
                sb.Append(indent).Append("    var patched = ").Append(sent).Append(" with { ").Append(entityTag.RequestMember).Append(" = ").Append(value).AppendLine(" };");
            }
            else
            {
                sb.Append(indent).Append("    var patched = ").Append(sent).AppendLine(";");
                sb.Append(indent).Append("    patched.").Append(entityTag.RequestMember).Append(" = ").Append(value).AppendLine(";");
            }

            sent = "patched";
        }

        sb.Append(indent)
          .Append("    return await ")
          .Append(handler.Sender)
          .Append('.')
          .Append(handler.SendMethod)
          .Append('(')
          .Append(sent)
          .Append(tokenArgument)
          .AppendLine(").ConfigureAwait(false);");
        sb.Append(indent).AppendLine("}");

        for (depth--; depth >= 0; depth--)
        {
            sb.Append(' ', depth * 4).AppendLine("}");
        }

        return sb.ToString();
    }
}

internal sealed record PatchParameter(string Type, string Name, bool IsCancellationToken);

/// <summary>The <c>[IfMatch]</c> member of a patch request, and the member of the full request <c>HandlePatch</c> copies it to.</summary>
internal sealed record PatchEntityTag(string PatchMember, string RequestMember, bool With);

/// <summary>The patch helpers to write.</summary>
internal sealed record PatchHandlers(EquatableArray<PatchHandlerModel> Handlers)
{
    public static PatchHandlers Empty { get; } = new(EquatableArray<PatchHandlerModel>.Empty);
}

internal sealed record PatchHandlerModel(
    string? Namespace,
    EquatableArray<string> Containers,
    string MetadataName,
    string Accessibility,
    string GetRequestReturnType,
    string AsyncShape,
    string Patch,
    string Request,
    string Response,
    EquatableArray<PatchParameter> Parameters,
    string Sender,
    string SendMethod,
    PatchEntityTag? EntityTag,
    EquatableArray<DiagnosticInfo> Diagnostics
);

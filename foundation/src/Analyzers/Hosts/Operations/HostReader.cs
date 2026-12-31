using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;
using Rocket.Surgery.LaunchPad.Analyzers.Members;
using Rocket.Surgery.LaunchPad.Mediators;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>
///     Reads an operation host and every operation it lists into equatable models. All semantic work happens here, against the current
///     compilation, so the emit step only ever sees records. Each concern of an operation has a reader of its own: who may call it
///     (<see cref="AuthorizationReader" />), where it is served (<see cref="AddressReader" />), how its request is bound (<see cref="BindingReader" />)
///     and what it answers (<see cref="ResponseReader" />); what only one transport needs is in its <see cref="Transport{THost,TOperation}" />.
/// </summary>
internal static class HostReader
{
    public static HostReading<THost> Read<THost, TOperation>(HostContext context, Transport<THost, TOperation> transport, bool hasMediator, CancellationToken cancellationToken)
        where THost : HostModel<TOperation>, IEquatable<THost>
        where TOperation : OperationModel, IEquatable<TOperation>
    {
        var host = context.Host;
        if (!hasMediator) context.Report(ApiDiagnostics.NoMediator, LocationInfo.From(host), host.Name, "the project does not reference " + KeryxMediator.Name);

        // A host whose own authorization would be ignored, or that would be served at another address, serves nothing, as an error alone can be
        // turned off. Nor does a nested host (LPAD1010): its server would be a class of its own, without the attributes of the one that was written.
        var authorizes = AuthorizationReader.CanRead(context);
        var isServed = transport.CanReadAddress(context) && authorizes && host.ContainingType is null;
        var operations = new List<(TOperation Operation, LocationInfo Location)>();
        if (isServed && hasMediator)
        {
            foreach (var entry in context.Entries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (entry.AttributeClass!.TypeArguments[0] is not INamedTypeSymbol request) continue;
                var operation = new OperationContext(context, request, entry, LocationInfo.From(entry) ?? LocationInfo.None);
                if (Read(operation, transport) is { } read && transport.Operation(read) is { } model) operations.Add((model, operation.Location));
            }

            transport.CheckOperations(context, operations);
        }

        var shared = new HostModel(
            host.ContainingNamespace is { IsGlobalNamespace: false } ns ? ns.ToDisplayString() : null,
            host.Name,
            host.FullyQualified(),
            host.DeclaredAccessibility == Accessibility.Public ? "public" : "internal",
            hasMediator
        );
        return new(
            transport.Host(context, shared, operations.Select(o => o.Operation).ToEquatableArray()),
            context.Diagnostics.ToEquatableArray(),
            LocationInfo.From(host) ?? LocationInfo.None,
            operations.Select(o => o.Location).ToEquatableArray()
        );
    }

    // An operation, or null, with a diagnostic, for one that is left out of the server. The order is that of the diagnostics.
    private static OperationRead? Read<THost, TOperation>(OperationContext operation, Transport<THost, TOperation> transport)
        where THost : HostModel<TOperation>, IEquatable<THost>
        where TOperation : OperationModel, IEquatable<TOperation>
    {
        var request = operation.Request;
        if (Requests.Of(request) is not var (kind, returned))
        {
            operation.Report(ApiDiagnostics.ResponseNotFound, request.ToDisplayString(), KeryxMediator.Name);
            return null;
        }

        if (AuthorizationReader.Read(operation) is not { } authorization || !transport.CanReadAddress(operation)) return null;
        if (ResponseReader.Read(operation, kind, returned) is not { } response || !TryReadInput(operation, out var input)) return null;

        var wireType = input ?? request;
        var members = TypeMember.Of(wireType);
        var address = transport.Address(operation, members);
        var binding = BindingReader.Read(operation, wireType, members, address);
        if (!TryReadFilling(operation, input, address?.HasBody ?? true, out var inputFilling, out var filling) || binding is null || ResponseReader.Target(operation, response) is not { } target) return null;
        transport.CheckTypes(operation, wireType, response);
        return ResponseReader.Headers(operation, response) is not { } headers
            ? null
            : new(operation, Shared(operation, authorization, input, response, target, inputFilling, filling), wireType, authorization, address, binding, response, target, headers);
    }

    private static OperationModel Shared(OperationContext operation, OperationAuthorization authorization, INamedTypeSymbol? input, ResponseTypes response, ResponseTarget target, RequestFilling? inputFilling, RequestFilling? filling)
    {
        var (request, args, onRequest, documentation) = (operation.Request, operation.Settings, operation.OnRequest, operation.Host.Documentation);
        var obsolete = ObsoleteTypes.Find(request);
        ITypeSymbol[] named = [.. new[] { request, input, response.Value, response.Returned, target.Request }.Concat(response.ErrorCases).OfType<ITypeSymbol>()];
        return new(
            operation.Name,
            request.FullyQualified(),
            request.ToDisplayString(),
            input?.FullyQualified(),
            response.Kind,
            response.Value?.FullyQualifiedNullable(),
            response.NotNull?.FullyQualifiedNullable(),
            response.IsNullable,
            response.IsNullableValueType,
            response.Union,
            authorization.Policies,
            authorization.Roles,
            authorization.AllowAnonymous,
            authorization.AccessRules,
            args.Text("Summary") ?? onRequest.Text("Summary") ?? Documentation.Read(request, "summary", documentation),
            args.Text("Description") ?? onRequest.Text("Description") ?? Documentation.Read(request, "remarks", documentation),
            obsolete is { },
            obsolete?.ConstructorArguments.FirstOrDefault().Value as string,
            inputFilling,
            filling,
            named.Any(ObsoleteTypes.Names),
            named.SelectMany(ExperimentalTypes.Of).Distinct().ToEquatableArray()
        );
    }

    // What a call carries as one value is filled after it was read. Without a body the server makes the value itself, of nothing the caller sent for
    // these members. What an input makes is the request however it was read; only the input's own types are the caller's to fill.
    private static bool TryReadFilling(OperationContext operation, INamedTypeSymbol? input, bool isRead, out RequestFilling? inputFilling, out RequestFilling? filling)
    {
        inputFilling = null;
        var succeeded = FillingReader.TryRead(operation, operation.Request, isRead || input is { }, out filling);
        if (input is { }) succeeded &= FillingReader.TryRead(operation, input, isRead, out inputFilling);
        if (isRead) succeeded &= FillingReader.HasOnlyOwnMembers(operation, input ?? operation.Request);
        // An input that is generated has a value for each member of its request.
        if (isRead && succeeded && input is { } && TrackingInterfaces.OptionalTrackingTarget(input) is { }) succeeded = FillingReader.HasOnlyOwnMembers(operation, operation.Request);
        return succeeded;
    }

    // An input type that the transport carries instead of the request, converted with Create(), which it declares itself or has generated for it:
    // LaunchPad's IOptionalTracking<TRequest> inputs get theirs from another generator, whose output this one can't see.
    private static bool TryReadInput(OperationContext operation, out INamedTypeSymbol? input)
    {
        var request = operation.Request;
        input = operation.Settings.TypeOf("Input") as INamedTypeSymbol;
        if (input is null) return true;
        var isGenerated = input.AllInterfaces.Any(i => i is { Name: "IOptionalTracking", Arity: 1 } && SymbolEqualityComparer.Default.Equals(i.TypeArguments[0], request));
        if (isGenerated || input.GetMembers("Create").OfType<IMethodSymbol>().Any(m => m is { IsStatic: false, Parameters.Length: 0, DeclaredAccessibility: Accessibility.Public } && SymbolEqualityComparer.Default.Equals(m.ReturnType, request)))
        {
            return true;
        }

        operation.Report(ApiDiagnostics.InputWithoutCreate, input.ToDisplayString(), request.ToDisplayString());
        return false;
    }
}

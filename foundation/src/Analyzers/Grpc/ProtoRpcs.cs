using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;
using Rocket.Surgery.LaunchPad.Mediators;

namespace Rocket.Surgery.LaunchPad.Analyzers.Grpc;

/// <summary>
///     Matches the operations of a proto-first gRPC host to the rpcs of the service base Grpc.Tools generated from the <c>.proto</c>: by name
///     (the operation's name, or its <c>[Operation&lt;T&gt;(Name)]</c>), then by shape.
/// </summary>
internal static class ProtoRpcs
{
    private const string AsyncStreamReader = "Grpc.Core.IAsyncStreamReader`1";
    private const string ServerStreamWriter = "Grpc.Core.IServerStreamWriter`1";

    /// <summary>The rpc an operation implements, or null, with LPAD1040 or LPAD1042, when there is none it fits.</summary>
    public static RpcModel? Match(OperationContext operation, MediatorRequestShape kind)
    {
        var name = operation.Settings.Text("Name") ?? operation.OnRequest.Text("Name") ?? operation.Name;
        var host = operation.Host.Host;
        var serviceBase = HostInference.ProtoServiceBase(host)!;
        if (FindRpc(serviceBase, name) is not { } method)
        {
            operation.Report(ApiDiagnostics.RpcNotFound, host.Name, name, serviceBase.ToDisplayString());
            return null;
        }

        var (shape, request, response) = Shape(method);
        var fits = shape switch
        {
            "unary" => kind is MediatorRequestShape.Unary or MediatorRequestShape.Void,
            "server streaming" => kind == MediatorRequestShape.Stream,
            _ => false,
        };
        if (!fits || request is null || response is null)
        {
            operation.Report(ApiDiagnostics.RpcKindMismatch, operation.Request.ToDisplayString(), ServerEmit.KindName(kind), name, serviceBase.ToDisplayString(), shape);
            return null;
        }

        return new(method.Name, request.FullyQualified(), response.FullyQualified(), shape == "server streaming");
    }

    private static IMethodSymbol? FindRpc(INamedTypeSymbol serviceBase, string name)
    {
        foreach (var member in serviceBase.GetMembers(name))
        {
            if (member is IMethodSymbol { IsVirtual: true, IsStatic: false, Parameters.Length: 2 or 3 } method && method.Parameters[^1].Type.Is(KnownNames.ServerCallContext))
            {
                return method;
            }
        }

        return null;
    }

    // Grpc.Tools' four shapes: unary (TRequest, context) → Task<TResponse>; server streaming (TRequest, IServerStreamWriter<TResponse>, context)
    // → Task; client and bidirectional streaming read an IAsyncStreamReader<TRequest>, which an operation can't take.
    private static (string Shape, ITypeSymbol? Request, ITypeSymbol? Response) Shape(IMethodSymbol method)
    {
        var first = method.Parameters[0].Type;
        if (first.Is(AsyncStreamReader)) return (method.Parameters.Length == 2 ? "client streaming" : "bidirectional streaming", null, null);
        if (method.Parameters.Length == 3)
        {
            return method.Parameters[1].Type is INamedTypeSymbol writer && writer.Is(ServerStreamWriter)
                ? ("server streaming", first, writer.TypeArguments[0])
                : ("not an rpc", null, null);
        }

        return method.ReturnType is INamedTypeSymbol { IsGenericType: true, TypeArguments.Length: 1 } task
            ? ("unary", first, task.TypeArguments[0])
            : ("not an rpc", null, null);
    }
}

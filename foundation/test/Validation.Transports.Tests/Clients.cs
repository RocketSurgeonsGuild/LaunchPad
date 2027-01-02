using System.Text.Json.Nodes;

using Grpc.Core;
using Grpc.Net.Client;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using ProtoBuf.Grpc;
using ProtoBuf.Grpc.Client;

using Validation.Transports.Tests.Protos;

namespace Validation.Transports.Tests;

/// <summary>Sends the cargo requests over each transport.</summary>
internal static class Clients
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    internal static string? Text(JsonNode? node) => node?.ToJsonString();

    internal static string? Failures(RpcException exception) =>
        exception.Trailers.GetValueBytes("validation-failures-bin") is { } failures ? Text(JsonNode.Parse(failures)) : null;

    internal static int Handlers(WebApplication app) => app.Services.GetRequiredService<Handled>().Count;

    internal static async Task<JsonObject> Query(WebApplication app, string field)
    {
        using var response = await app.GetTestClient().PostAsJsonAsync(new Uri("graphql", UriKind.Relative), new { query = $"mutation {{ {field} }}" }, Cancellation);
        return ( await response.Content.ReadFromJsonAsync<JsonObject>(Cancellation) )!;
    }

    internal static async Task<RpcException> Rejected(WebApplication app, string service, string operation, string name, string? key = null) =>
        ( await Call(app, service, operation, name, 1, key) ).Exception ?? throw new InvalidOperationException("The call succeeded.");

    // The trailers of the call, which those of an exception are among.
    internal static async Task<(Metadata Trailers, RpcException? Exception)> Call(WebApplication app, string service, string operation, string name, int crew, string? key = null)
    {
        using var channel = GrpcChannel.ForAddress(app.GetTestServer().BaseAddress, new() { HttpHandler = app.GetTestServer().CreateHandler() });
        try
        {
            return (service == "code" ? await CodeFirst() : await ProtoFirst(), null);
        }
        catch (RpcException exception)
        {
            return (exception.Trailers, exception);
        }

        async Task<Metadata> CodeFirst()
        {
            var client = channel.CreateGrpcService<ICargoServiceContract>();
            var context = new CallContext(new CallOptions(cancellationToken: Cancellation), CallContextFlags.CaptureMetadata);
            switch (operation)
            {
                case "load":
                    await client.LoadCargo(new(name, crew), context);
                    break;
                case "book":
                    await client.BookCargo(new(name, key), context);
                    break;
                case "track":
                    await foreach (var _ in client.TrackCargo(new(name, crew), context)) { }

                    break;
                default:
                    await client.DropCargo(new(name, crew), context);
                    break;
            }

            return context.ResponseTrailers();
        }

        async Task<Metadata> ProtoFirst()
        {
            var client = new Cargo.CargoClient(channel);
            switch (operation)
            {
                case "load":
                    return await Trailers(client.LoadCargoAsync(new() { Name = name, Crew = crew }, cancellationToken: Cancellation));
                case "book":
                    return await Trailers(client.BookCargoAsync(new() { Name = name, IdempotencyKey = new(key ?? "") }, cancellationToken: Cancellation));
                case "drop":
                    return await Trailers(client.DropCargoAsync(new() { Name = name, Crew = crew }, cancellationToken: Cancellation));
                default:
                    using (var call = client.TrackCargo(new() { Name = name, Crew = crew }, cancellationToken: Cancellation))
                    {
                        while (await call.ResponseStream.MoveNext(Cancellation)) { }

                        return call.GetTrailers();
                    }
            }
        }

        static async Task<Metadata> Trailers<T>(AsyncUnaryCall<T> call)
        {
            using (call)
            {
                await call;
                return call.GetTrailers();
            }
        }
    }
}

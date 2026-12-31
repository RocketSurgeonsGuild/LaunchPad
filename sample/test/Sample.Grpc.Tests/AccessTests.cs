using Grpc.AspNetCore.Server;
using Grpc.Core;

using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

using Sample.Testing;

namespace Sample.Grpc.Tests;

/// <summary>No method of a service answers a caller who may not call it.</summary>
public class AccessTests : WebAppFixtureTest<Program>
{
    [Test]
    public Task Should_Answer_Nobody_Who_Is_Not_Signed_In() => Check(AlbaHost.Server.CreateHandler(), StatusCode.Unauthenticated);

    [Test]
    public Task Should_Answer_Nobody_Without_Scopes() => Check(AlbaHost.CreateHandler([]), StatusCode.PermissionDenied);

    private async Task Check(HttpMessageHandler handler, StatusCode refusal)
    {
        var invoker = AlbaHost.CreateGrpcChannel(handler).CreateCallInvoker();
        var bytes = Marshallers.Create(static (byte[] message) => message, static message => message);
        var methods = ServiceProvider.GetRequiredService<EndpointDataSource>().Endpoints
                                     .Select(static endpoint => endpoint.Metadata.GetMetadata<GrpcMethodMetadata>()?.Method)
                                     .OfType<IMethod>()
                                     .ToArray();

        await methods.Length.Should().BeEqualTo(10);
        foreach (var method in methods)
        {
            // an empty message, as every field of a message may be left out
            var call = invoker.AsyncUnaryCall(new Method<byte[], byte[]>(method.Type, method.ServiceName, method.Name, bytes, bytes), null, new(cancellationToken: TestContext.CancellationToken), []);

            var failure = await Assert.ThrowsAsync<RpcException>(async () => await call);
            await failure!.StatusCode.Should().BeEqualTo(refusal).Because(method.FullName);
        }
    }
}

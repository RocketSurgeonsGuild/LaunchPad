using Grpc.AspNetCore.Server;

using Joinery.Dovetail;
using Joinery.Dovetail.Joints;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Grpc;
using Rocket.Surgery.LaunchPad.Grpc.Joints;

namespace Grpc.Tests.Joints;

public class GrpcJointTests
{
    [Test]
    public async Task Should_Add_The_Exception_Interceptors_In_Order()
    {
        using var provider = await BuildAsync();

        var interceptors = provider
                          .GetRequiredService<IOptions<GrpcServiceOptions>>()
                          .Value
                          .Interceptors
                          .Select(z => z.Type)
                          .ToArray();

        await interceptors.Should().BeEquivalentTo([
                typeof(NotAuthenticatedInterceptor),
                typeof(NotAuthorizedInterceptor),
                typeof(NotFoundInterceptor),
                typeof(RequestFailedInterceptor),
            ], CollectionOrdering.Matching);
    }

    // Dovetail resolves joints whose category is not in the context's category set, so the set stays empty to run every joint.
    private static async Task<IDovetailContext> CreateContextAsync() => await DovetailContextBuilder
                                                                              .Create([], new Dictionary<object, object>(), [])
                                                                              .AppendJoint<GrpcJoint>()
                                                                              .CreateAsync();

    private static async Task<ServiceProvider> BuildAsync()
    {
        var context = await CreateContextAsync();
        var services = new ServiceCollection();
        await services.ApplyService(context);
        return services.AddLogging().BuildServiceProvider();
    }
}

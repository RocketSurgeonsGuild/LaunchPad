using HotChocolate.Execution;
using HotChocolate.Execution.Configuration;
using Joinery.Dovetail;
using Joinery.Dovetail.Joints;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Rocket.Surgery.LaunchPad.HotChocolate.Joints;

namespace HotChocolate.Tests;

public class HotChocolateJointTests
{
    [Test]
    public async Task Names_Nested_Types_After_Their_Declaring_Type()
    {
        var executor = await Executor();

        await executor.Schema.ToString().Should().Contain("type OuterInner");
    }

    [Test]
    public async Task Configures_The_Request_Executor_Setup_With_The_Context_Data_Options()
    {
        var services = new ServiceCollection();
        new HotChocolateJoint().Register(await JointContext.Create(), services);

        await services
           .Where(x => x.ServiceType == typeof(IConfigureOptions<RequestExecutorSetup>))
           .Select(x => x.ImplementationType?.Name)
           .Should().Contain("HotChocolateContextDataConfigureOptions");
    }

    private static async Task<IRequestExecutor> Executor()
    {
        var serviceCollection = new ServiceCollection();
        // The joints as an application gets them.
        var dovetailContext = await DovetailContext.FromAsync(Imports.Joints());
        dovetailContext.GetOrAdd(() => serviceCollection.AddGraphQL()).AddQueryType<NestedQuery>();
        await serviceCollection.ApplyService(dovetailContext);
        return await serviceCollection.BuildServiceProvider().GetRequiredService<IRequestExecutorProvider>().GetExecutorAsync();
    }
}

public class NestedQuery
{
    public Outer.Inner Nested() => new();
}

public static class Outer
{
    public class Inner
    {
        public string Value => "inner";
    }
}

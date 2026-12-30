using System.Reflection;
using HotChocolate.Execution;
using Joinery.Dovetail;
using Joinery.Dovetail.Attributes;
using Joinery.Dovetail.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.HotChocolate.Joints;
using Rocket.Surgery.LaunchPad.HotChocolate.Rivets;
using Rocket.Surgery.LaunchPad.Validation;

namespace HotChocolate.Tests;

public class GraphqlJointTests
{
    [Test]
    [Arguments("missing", "NOTFOUND", "nothing here", null)]
    [Arguments("notSignedIn", "UNAUTHENTICATED", "who are you?", "Unauthorized")]
    [Arguments("notAllowed", "FORBIDDEN", "not yours", "Forbidden")]
    [Arguments("notTheOwner", "FORBIDDEN", "not yours", "NotTheOwner")]
    [Arguments("failed", "FAILED", "bad request", null)]
    // No message of its own: an error always has one.
    [Arguments("failedWithTitle", "FAILED", "The pad is closed", null)]
    [Arguments("failedInSilence", "FAILED", "Unexpected Execution Error", null)]
    // Without LaunchPad.Validation.HotChocolate, which makes an error of each failure.
    [Arguments("invalid", "BAD_USER_INPUT", "Name must not be empty", null)]
    [Arguments("invalidInSilence", "BAD_USER_INPUT", "Unexpected Execution Error", null)]
    public async Task Gives_Each_Exception_Its_Code(string field, string code, string message, string? @case)
    {
        var executor = await Executor();

        var result = ( await executor.ExecuteAsync($"{{ {field} }}") ).ExpectOperationResult();

        var error = await result.Errors.Should().HaveSingleItem();
        await error.Code.Should().BeEqualTo(code);
        await error.Message.Should().BeEqualTo(message);
        await ( error.Extensions!.GetValueOrDefault("case") as string ).Should().BeEqualTo(@case);
    }

    [Test]
    public async Task Is_Exported_To_Run_Before_The_Hot_Chocolate_Joint()
    {
        var export = Exports.Joints().Single(x => x.Joint is GraphqlJoint);

        await export.HostType.Should().BeEqualTo(DovetailHostType.Undefined);
        var x = await export.Dependencies.Should().HaveSingleItem();
        await x.Direction.Should().BeEqualTo(DependencyDirection.DependentOf);
        await x.Type.Should().BeEqualTo(typeof(HotChocolateJoint));
        await export.Category.ToString().Should().BeEqualTo(DovetailCategory.Application);
        await typeof(GraphqlJoint).GetCustomAttribute<DovetailCategoryAttribute>()!.Category.ToString().Should().BeEqualTo(DovetailCategory.Application);
    }

    [Test]
    public async Task Runs_Before_The_Hot_Chocolate_Joint_Whatever_The_Export_Order()
    {
        var context = await DovetailContext.FromAsync(
            DovetailContextBuilder.Create(
                [.. Exports.Joints().Reverse()],
                new Dictionary<object, object>(),
                DovetailHostType.Live,
                []
            )
        );

        var order = context.Joints.Select(x => x.GetType()).ToList();

        await order.IndexOf(typeof(GraphqlJoint)).Should().BeLessThan(order.IndexOf(typeof(HotChocolateJoint)));
    }

    private static async Task<IRequestExecutor> Executor()
    {
        var services = new ServiceCollection();
        var context = await JointContext.Create();
        context.GetOrAdd(() => services.AddGraphQL()).AddQueryType<Query>();
        new GraphqlJoint().Register(context, services);
        return await services.BuildServiceProvider().GetRequiredService<IRequestExecutorProvider>().GetExecutorAsync();
    }

    public class Query
    {
        public string Missing() => throw new NotFoundException("nothing here");
        public string NotSignedIn() => throw new NotAuthenticatedException("who are you?");
        public string NotAllowed() => throw new NotAuthorizedException("not yours");
        public string NotTheOwner() => throw new NotAuthorizedException("not yours") { Properties = { ["case"] = "NotTheOwner", }, };
        public string Failed() => throw new RequestFailedException("bad request");
        public string FailedWithTitle() => throw new RequestFailedException { Title = "The pad is closed" };
        public string FailedInSilence() => throw new RequestFailedException();
        public string Invalid() => throw new ValidationFailedException("Name must not be empty");
        public string InvalidInSilence() => throw new ValidationFailedException("");
    }
}

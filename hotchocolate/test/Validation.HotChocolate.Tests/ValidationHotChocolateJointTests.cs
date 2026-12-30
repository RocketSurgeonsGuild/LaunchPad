using System.Reflection;

using HotChocolate;
using HotChocolate.Execution;

using Joinery.Dovetail;
using Joinery.Dovetail.Attributes;
using Joinery.Dovetail.Infrastructure;

using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.HotChocolate.Joints;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.HotChocolate;
using Rocket.Surgery.LaunchPad.Validation.HotChocolate.Joints;
using Rocket.Surgery.LaunchPad.Validation.HotChocolate.Rivets;

using ValidationResult = Rocket.Surgery.LaunchPad.Validation.ValidationResult;

namespace Validation.HotChocolate.Tests;

public class ValidationHotChocolateJointTests
{
    [Test]
    public async Task Is_Exported_To_Run_After_The_Graphql_Joint()
    {
        var export = ValidationExports.Joints().Single(x => x.Joint is ValidationHotChocolateJoint);

        await export.HostType.Should().BeEqualTo(DovetailHostType.Undefined);
        var x = await export.Dependencies.Should().HaveSingleItem();
        await x.Direction.Should().BeEqualTo(DependencyDirection.DependsOn);
        await x.Type.Should().BeEqualTo(typeof(GraphqlJoint));
        await typeof(ValidationHotChocolateJoint).GetCustomAttribute<DovetailCategoryAttribute>()!.Category.ToString().Should().BeEqualTo(DovetailCategory.Application);
    }

    [Test]
    public async Task Reports_Each_Failure_As_A_Validation_Error()
    {
        var executor = await Executor();

        var result = ( await executor.ExecuteAsync("""{ echo(name: "") }""") ).ExpectOperationResult();

        await result.Errors.Should().NotBeNull();
        var errors = result.Errors!;
        await errors.Select(x => x.Message).Should().BeEquivalentTo(["Name must not be empty", "Name must be at least 3 characters long"], CollectionOrdering.Matching);
        await errors.Should().All(x => x.Code == ValidationErrorFilter.ValidationCode);
        await errors[0].Extensions!["propertyName"].Should().BeEqualTo("Name");
        await errors[0].Extensions!["errorCode"].Should().BeEqualTo("NotEmpty");
        await errors[0].Extensions!["severity"].Should().BeEqualTo("Error");
        var arguments = await Assert.That(errors[1].Extensions!["arguments"]).IsTypeOf<Dictionary<string, object?>>();
        await arguments!["Min"].Should().BeEqualTo("3");
    }

    [Test]
    public async Task Leaves_Other_Errors_Alone()
    {
        var executor = await Executor();

        var result = ( await executor.ExecuteAsync("""{ echo(name: "boom") }""") ).ExpectOperationResult();

        await ( await ( await result.Errors.Should().NotBeNull() )!.Should().HaveSingleItem() ).Code.Should().NotBeEqualTo(ValidationErrorFilter.ValidationCode);
    }

    // Thrown with a message and no failures: there is no failure to make an error of.
    [Test]
    public async Task Reports_A_Validation_Exception_Without_Failures()
    {
        var executor = await Executor();

        var result = ( await executor.ExecuteAsync("""{ echo(name: "silent") }""") ).ExpectOperationResult();

        await ( await result.Errors.Should().NotBeNull() )!.Should().HaveSingleItem();
    }

    // A request that is accepted with a warning: the data is the resolver's, and the warning travels as an extension of the result.
    [Test]
    public async Task Sends_The_Warnings_Of_An_Accepted_Request_As_An_Extension()
    {
        var executor = await Executor();

        var quiet = ( await executor.ExecuteAsync("""{ echo(name: "Falcon") }""") ).ExpectOperationResult();
        await ( quiet.Extensions?.ContainsKey(ValidationNoticesMiddleware.ExtensionName) ?? false ).Should().BeFalse();

        var warned = ( await executor.ExecuteAsync("""{ echo(name: "warn") }""") ).ExpectOperationResult();
        await ( warned.Errors ?? [] ).Select(x => x.Message).Should().BeEmpty();
        var notices = await Assert.That(warned.Extensions![ValidationNoticesMiddleware.ExtensionName]).IsTypeOf<List<Dictionary<string, object?>>>();
        var notice = await notices!.Should().HaveSingleItem();
        await notice["path"].Should().BeEqualTo("Name");
        await notice["code"].Should().BeEqualTo("Lowercase");
        await notice["severity"].Should().BeEqualTo("Warning");
    }

    private static async Task<IRequestExecutor> Executor()
    {
        var services = new ServiceCollection();
        var context = await DovetailContext.FromAsync(DovetailContextBuilder.Create([], new Dictionary<object, object>(), []));
        context.GetOrAdd(() => services.AddGraphQL()).AddQueryType<Query>();
        new GraphqlJoint().Register(context, services);
        new ValidationHotChocolateJoint().Register(context, services);
        return await services.BuildServiceProvider().GetRequiredService<IRequestExecutorProvider>().GetExecutorAsync();
    }

    public class Query
    {
        public string Echo(string name, ValidationNotices notices)
        {
            switch (name)
            {
                case "":
                    throw new ValidationFailedException(
                        new ValidationResult(
                            [
                                new("Name", "NotEmpty", "Name must not be empty"),
                                new("Name", "MinLength", "Name must be at least 3 characters long", ValidationSeverity.Error, [new("Min", 3),]),
                            ]
                        )
                    );
                case "boom":
                    throw new InvalidOperationException("boom");
                case "silent":
                    throw new ValidationFailedException("Not today");
                case "warn":
                    notices.Add(new ValidationResult([new("Name", "Lowercase", "Name should start with a capital", ValidationSeverity.Warning),]));
                    return name;
                default:
                    return name;
            }
        }
    }
}

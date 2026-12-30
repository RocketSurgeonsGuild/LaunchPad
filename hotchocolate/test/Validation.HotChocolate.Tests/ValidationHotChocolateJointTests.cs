using System.Reflection;
using System.Text.Json;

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
    public async Task Reports_A_Rejected_Request_As_One_Error_With_Every_Failure()
    {
        var executor = await Executor();

        var result = ( await executor.ExecuteAsync("""{ echo(name: "") }""") ).ExpectOperationResult();

        await result.Errors.Should().NotBeNull();
        var errors = result.Errors!;
        var error = await errors.Should().HaveSingleItem();
        await error.Message.Should().BeEqualTo("One or more validation errors occurred.");
        await error.Code.Should().BeEqualTo(ValidationErrorFilter.ErrorCode);
        await error.Extensions!["case"].Should().BeEqualTo("UnprocessableEntity");
        await JsonSerializer
             .Serialize(error.Extensions!["errors"])
             .Should()
             .BeEqualTo(
                  """{"Name":[{"code":"NotEmpty","message":"Name must not be empty","arguments":{}},{"code":"MinLength","message":"Name must be at least 3 characters long","arguments":{"Min":"3"}}]}"""
              );
    }

    [Test]
    public async Task Leaves_Other_Errors_Alone()
    {
        var executor = await Executor();

        var result = ( await executor.ExecuteAsync("""{ echo(name: "boom") }""") ).ExpectOperationResult();

        await ( await ( await result.Errors.Should().NotBeNull() )!.Should().HaveSingleItem() ).Code.Should().NotBeEqualTo(ValidationErrorFilter.ErrorCode);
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

    [Test]
    public async Task Sends_The_Warnings_Of_A_Batch_With_Its_First_Result()
    {
        var executor = await Executor();
        var request = OperationRequestBuilder.New().SetDocument("query($name: String!) { echo(name: $name) }").SetVariableValues("""[{ "name": "Falcon" }, { "name": "warn" }]""").Build();

        var batch = ( await executor.ExecuteAsync(request) ).ExpectOperationResultBatch();

        await batch.Results.Count.Should().BeEqualTo(2);
        var notices = await Assert.That(batch.Results[0].ExpectOperationResult().Extensions![ValidationNoticesMiddleware.ExtensionName]).IsTypeOf<List<Dictionary<string, object?>>>();
        await notices!.Should().HaveSingleItem();
        await ( batch.Results[1].ExpectOperationResult().Extensions?.ContainsKey(ValidationNoticesMiddleware.ExtensionName) ?? false ).Should().BeFalse();
    }

    // The operations of a WebSocket all run in the HTTP request that opened it.
    [Test]
    public async Task Sends_The_Warnings_Of_One_Operation_Only()
    {
        var executor = await Executor();
        var connection = ValidationNotices.Begin();

        foreach (var _ in new[] { 1, 2 })
        {
            var warned = ( await executor.ExecuteAsync("""{ echo(name: "warn") }""") ).ExpectOperationResult();
            var notices = await Assert.That(warned.Extensions![ValidationNoticesMiddleware.ExtensionName]).IsTypeOf<List<Dictionary<string, object?>>>();
            await notices!.Should().HaveSingleItem();
        }

        await connection.IsEmpty.Should().BeTrue();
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

using System.Reflection;
using System.Text.Json;
using Grpc.AspNetCore.Server;
using Grpc.Core;
using Joinery.Dovetail;
using Joinery.Dovetail.Attributes;
using Joinery.Dovetail.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Rocket.Surgery.LaunchPad.Grpc.Joints;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Grpc;
using Rocket.Surgery.LaunchPad.Validation.Grpc.Joints;
using Rocket.Surgery.LaunchPad.Validation.Grpc.Rivets;
using ValidationResult = Rocket.Surgery.LaunchPad.Validation.ValidationResult;

namespace Validation.Grpc.Tests;

public class ValidationGrpcJointTests
{
    [Test]
    public async Task Is_Exported_To_Run_After_The_Grpc_Joint()
    {
        var export = ValidationExports.Joints().Single(x => x.Joint is ValidationGrpcJoint);

        await export.HostType.Should().BeEqualTo(DovetailHostType.Undefined);
        var x = await export.Dependencies.Should().HaveSingleItem();
        await x.Direction.Should().BeEqualTo(DependencyDirection.DependsOn);
        await x.Type.Should().BeEqualTo(typeof(GrpcJoint));
        await typeof(ValidationGrpcJoint).GetCustomAttribute<DovetailCategoryAttribute>()!.Category.ToString().Should().BeEqualTo(DovetailCategory.Application);
    }

    [Test]
    public async Task Adds_The_Validation_Interceptor_And_The_Notices()
    {
        var services = new ServiceCollection();
        new ValidationGrpcJoint().Register(await Context(), services);
        using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<IOptions<GrpcServiceOptions>>().Value.Interceptors.Select(x => x.Type).Should().BeEquivalentTo([typeof(ValidationInterceptor)], CollectionOrdering.Matching);
        await services.Count(x => x.ServiceType == typeof(ValidationNotices) && x.Lifetime == ServiceLifetime.Scoped).Should().BeEqualTo(1);
    }

    // The detail lists the errors and a trailer carries them, each with its path, code and placeholder values. The warning is among the notices.
    [Test]
    public async Task Rejects_An_Invalid_Request_With_Invalid_Argument()
    {
        var interceptor = new ValidationInterceptor();
        var trailers = new Metadata();
        var context = Mock.Of<ServerCallContext>();
        context.ResponseTrailersCore.Returns(trailers);

        var exception = await ( (Func<Task>)( () => interceptor.UnaryServerHandler<string, string>(
                "request",
                context.Object,
                (_, _) => throw Failure(
                    new("Stages[2].Thrust", "GreaterThan", "Thrust must be greater than 0", ValidationSeverity.Error, [new("Other", 0d),]),
                    new("", "Must", "The request is not valid"),
                    new("Crew", "LessThanOrEqualTo", "Crew is over 7", ValidationSeverity.Warning)
                )
            ) ) ).Should().Throw<RpcException>();

        await exception.StatusCode.Should().BeEqualTo(StatusCode.InvalidArgument);
        await exception.Status.Detail.Should().BeEqualTo("One or more validation errors occurred.\nStages[2].Thrust: Thrust must be greater than 0\nThe request is not valid");
        using var failures = JsonDocument.Parse(exception.Trailers.GetValueBytes(ValidationInterceptor.FailuresTrailer)!);
        await failures.RootElement.GetArrayLength().Should().BeEqualTo(2);
        await failures.RootElement[0].GetProperty("path").GetString().Should().BeEqualTo("Stages[2].Thrust");
        await failures.RootElement[0].GetProperty("code").GetString().Should().BeEqualTo("GreaterThan");
        await failures.RootElement[0].GetProperty("arguments").GetProperty("Other").GetString().Should().BeEqualTo("0");
        await exception.Trailers.GetValue("case").Should().BeEqualTo("UnprocessableEntity");
        using var notices = JsonDocument.Parse(trailers.GetValueBytes(ValidationInterceptor.NoticesTrailer)!);
        await notices.RootElement.GetArrayLength().Should().BeEqualTo(1);
        await notices.RootElement[0].GetProperty("path").GetString().Should().BeEqualTo("Crew");
    }

    [Test]
    public async Task Rejects_An_Invalid_Stream_With_Invalid_Argument()
    {
        var interceptor = new ValidationInterceptor();

        var exception = await ( (Func<Task>)( () => interceptor.ServerStreamingServerHandler(
                "request",
                IServerStreamWriter<string>.Mock().Object,
                Mock.Of<ServerCallContext>().Object,
                (_, _, _) => throw Failure(new ValidationFailure("Id", "NotEmpty", "Id must not be empty"))
            ) ) ).Should().Throw<RpcException>();

        await exception.StatusCode.Should().BeEqualTo(StatusCode.InvalidArgument);
    }

    // A call that succeeds with a warning: the response is the handler's, and the warning travels in a trailer.
    [Test]
    public async Task Sends_The_Warnings_Of_A_Successful_Call_In_A_Trailer()
    {
        var interceptor = new ValidationInterceptor();
        var trailers = new Metadata();
        var context = Mock.Of<ServerCallContext>();
        context.ResponseTrailersCore.Returns(trailers);

        var response = await interceptor.UnaryServerHandler(
            "request",
            context.Object,
            (_, _) =>
            {
                ValidationNotices.Current!.Add(new ValidationResult([new("Crew", "LessThanOrEqualTo", "Crew is over 7", ValidationSeverity.Warning),]));
                return Task.FromResult("called");
            }
        );

        await response.Should().BeEqualTo("called");
        using var notices = JsonDocument.Parse(trailers.GetValueBytes(ValidationInterceptor.NoticesTrailer)!);
        await notices.RootElement[0].GetProperty("path").GetString().Should().BeEqualTo("Crew");
        await notices.RootElement[0].GetProperty("severity").GetString().Should().BeEqualTo("Warning");
    }

    // The trailer of a call that succeeds with more warnings than fit is as long as the application lets it be, for a stream too.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Keeps_The_Notices_Within_The_Limits_Of_The_Application(bool isStream)
    {
        var usual = await Notices(new(), isStream);
        var limited = await Notices(new(Options.Create(new ValidationLimits { MaxNoticesSize = 600 })), isStream);

        // gRPC writes the bytes in base 64, which is what the limit counts.
        await Convert.ToBase64String(usual).Length.Should().BeGreaterThan(600);
        await Convert.ToBase64String(limited).Length.Should().BeLessThanOrEqualTo(600);
        using var notices = JsonDocument.Parse(limited);
        await notices.RootElement[0].GetProperty("path").GetString().Should().BeEqualTo("Crew[0]");
        await notices.RootElement.EnumerateArray().Last().GetProperty("code").GetString().Should().BeEqualTo(ValidationLimits.MoreFailures);

        static async Task<byte[]> Notices(ValidationInterceptor interceptor, bool isStream)
        {
            var trailers = new Metadata();
            var context = Mock.Of<ServerCallContext>();
            context.ResponseTrailersCore.Returns(trailers);
            if (isStream)
            {
                await interceptor.ServerStreamingServerHandler("request", IServerStreamWriter<string>.Mock().Object, context.Object, (_, _, _) => Task.FromResult(Warn()));
            }
            else
            {
                await interceptor.UnaryServerHandler("request", context.Object, (_, _) => Task.FromResult(Warn()));
            }

            return trailers.GetValueBytes(ValidationInterceptor.NoticesTrailer)!;
        }

        static string Warn()
        {
            ValidationNotices.Current!.Add(
                new ValidationResult([.. Enumerable.Range(0, 20).Select(number => new ValidationFailure($"Crew[{number}]", "LessThan", "Crew is over 7", ValidationSeverity.Warning))])
            );
            return "called";
        }
    }

    [Test]
    public async Task Passes_Other_Exceptions_Through()
    {
        var interceptor = new ValidationInterceptor();

        await ( (Func<Task>)( () => interceptor.UnaryServerHandler<string, string>("request", Mock.Of<ServerCallContext>().Object, (_, _) => throw new InvalidOperationException()) ) ).Should().Throw<InvalidOperationException>();
    }

    private static ValidationFailedException Failure(params ValidationFailure[] failures) => new(new ValidationResult([.. failures,]));

    private static async Task<IDovetailContext> Context() =>
        await DovetailContext.FromAsync(DovetailContextBuilder.Create([], new Dictionary<object, object>(), []));
}

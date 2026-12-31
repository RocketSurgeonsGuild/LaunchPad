using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Grpc.Core;
using Grpc.Net.Client;

using Joinery.Dovetail;
using Joinery.Dovetail.Joints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Grpc.Joints;

namespace Grpc.Tests;

/// <summary>
///     What a client of a running server gets for an exception: its own status and every detail, whatever the details are named and hold.
/// </summary>
public class ProblemDetailsTrailerTests
{
    [Test]
    [Arguments("rocket id")]
    [Arguments("größe")]
    [Arguments("")]
    [Arguments("serial-bin")]
    [Arguments("Stages[2].Thrust")]
    [Arguments("grpc-status")]
    public async Task Should_Send_A_Property_Whatever_Its_Name(string name)
    {
        var error = await CallAsync(new NotFoundException("no rocket") { Properties = { [name] = "42" } });

        await error.StatusCode.Should().BeEqualTo(StatusCode.NotFound);
        await Details(error).GetProperty("properties").GetProperty(name).GetString().Should().BeEqualTo("42");
    }

    [Test]
    public async Task Should_Send_A_Title_And_Message_That_Are_Not_Ascii()
    {
        var error = await CallAsync(
            new NotFoundException("Die Rakete „Ångström” gibt es nicht\n🚀")
            {
                Title = "Rakete nicht gefunden: Ångström",
                Instance = "/raketen/Ångström",
                Link = "https://example.com/probleme/größe",
                Properties = { ["name"] = "Ångström" },
            }
        );

        await error.StatusCode.Should().BeEqualTo(StatusCode.NotFound);
        await error.Status.Detail.Should().BeEqualTo("Rakete nicht gefunden: Ångström");
        var details = Details(error);
        await details.GetProperty("title").GetString().Should().BeEqualTo("Rakete nicht gefunden: Ångström");
        await details.GetProperty("detail").GetString().Should().BeEqualTo("Die Rakete „Ångström” gibt es nicht\n🚀");
        await details.GetProperty("instance").GetString().Should().BeEqualTo("/raketen/Ångström");
        await details.GetProperty("type").GetString().Should().BeEqualTo("https://example.com/probleme/größe");
        await details.GetProperty("properties").GetProperty("name").GetString().Should().BeEqualTo("Ångström");
    }

    [Test]
    public async Task Should_Send_A_Property_No_Context_Knows_As_Text()
    {
        var error = await CallAsync(new NotFoundException("no rocket") { Properties = { ["rocket"] = new Rocket("falcon"), ["attempts"] = 3 } });

        await error.StatusCode.Should().BeEqualTo(StatusCode.NotFound);
        await Details(error).GetProperty("properties").GetProperty("rocket").GetString().Should().BeEqualTo("Rocket { Name = falcon }");
    }

    // JSON has no NaN, and a member can throw what it likes: neither may take the place of the error.
    [Test]
    public async Task Should_Send_A_Value_That_Cannot_Be_Written_As_Text()
    {
        var error = await CallAsync(
            new NotFoundException("no rocket") { Properties = { ["ratio"] = double.NaN, ["broken"] = new Broken() } },
            new DefaultJsonTypeInfoResolver()
        );

        await error.StatusCode.Should().BeEqualTo(StatusCode.NotFound);
        await Details(error).GetProperty("properties").GetProperty("ratio").GetString().Should().BeEqualTo("NaN");
        await Details(error).GetProperty("properties").GetProperty("broken").GetString().Should().BeEqualTo("broken");
    }

    // The name of the case is text, as the generated services send it. One that can't be a text trailer is in the details only.
    [Test]
    [Arguments("NotTheOwner", "NotTheOwner")]
    [Arguments("NichtDerEigentümer", "Forbidden")]
    [Arguments(null, "Forbidden")]
    public async Task Should_Name_The_Case_Of_A_Refusal(string? own, string expected)
    {
        var exception = new NotAuthorizedException("not yours");
        if (own is { }) exception.Properties["case"] = own;

        var error = await CallAsync(exception);

        await error.StatusCode.Should().BeEqualTo(StatusCode.PermissionDenied);
        await error.Trailers.GetValue("case").Should().BeEqualTo(expected);
        if (own is { }) await Details(error).GetProperty("properties").GetProperty("case").GetString().Should().BeEqualTo(own);
    }

    private static JsonElement Details(RpcException error)
    {
        using var document = JsonDocument.Parse(error.Trailers.GetValueBytes("problem-details-bin")!);
        return document.RootElement.Clone();
    }

    private static async Task<RpcException> CallAsync(Exception exception, IJsonTypeInfoResolver? resolver = null)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        await builder.Services.ApplyService(await DovetailContextBuilder.Create([], new Dictionary<object, object>(), []).AppendJoint<GrpcJoint>().CreateAsync());
        // where a test names none it is as with reflection off: only a context's types are JSON
        builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.TypeInfoResolver = resolver ?? JsonTypeInfoResolver.Combine());
        builder.Services.AddSingleton(exception);
        await using var app = builder.Build();
        app.MapGrpcService<ThrowingService>();
        await app.StartAsync();

        using var channel = GrpcChannel.ForAddress("http://localhost", new() { HttpHandler = app.GetTestServer().CreateHandler() });
        var error = await ( (Func<Task>)( async () => await channel.CreateCallInvoker().AsyncUnaryCall(ThrowingServiceBase.ThrowMethod, null, default, "request") ) ).Should().Throw<RpcException>();
        await app.StopAsync();
        return error!;
    }

    private sealed record Rocket(string Name);

    private sealed class Broken
    {
        public string Value => throw new FormatException("no value");
        public override string ToString() => "broken";
    }
}

/// <summary>
///     A service without generated code: one method, whose messages are strings.
/// </summary>
[BindServiceMethod(typeof(ThrowingServiceBase), nameof(BindService))]
public abstract class ThrowingServiceBase
{
    private static readonly Marshaller<string> _text = Marshallers.Create(Encoding.UTF8.GetBytes, Encoding.UTF8.GetString);

    internal static readonly Method<string, string> ThrowMethod = new(MethodType.Unary, "tests.Throwing", nameof(Throw), _text, _text);

    public abstract Task<string> Throw(string request, ServerCallContext context);

    public static void BindService(ServiceBinderBase binder, ThrowingServiceBase? service) =>
        binder.AddMethod(ThrowMethod, service is null ? null : new UnaryServerMethod<string, string>(service.Throw));
}

public sealed class ThrowingService(Exception exception) : ThrowingServiceBase
{
    public override Task<string> Throw(string request, ServerCallContext context) => throw exception;
}

extern alias keryxserver;
using System.Net;
using System.Text;
using System.Text.Json;
using Api.Functional.Keryx.Contracts;
using Grpc.Core;
using Grpc.Net.Client;
using Joinery.Dovetail;
using Joinery.Dovetail.Joints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using ProtoBuf.Grpc.Client;
using Rocket.Surgery.LaunchPad.AspNetCore.Joints;
using Rocket.Surgery.LaunchPad.AspNetCore.Mvc.Joints;
using Rocket.Surgery.LaunchPad.Grpc.Joints;
using Rocket.Surgery.LaunchPad.HotChocolate.Joints;
using Refusals = keryxserver::Api.Functional.Keryx.Server;

namespace Api.Functional.Tests;

/// <summary>
///     A refused caller is answered the same way whether the handler returns the <c>Unauthorized</c> or <c>Forbidden</c> case of its response or
///     throws <c>NotAuthenticatedException</c> or <c>NotAuthorizedException</c>, which a stream and a request with no response have to.
/// </summary>
public class RefusalTests
{
    [Test]
    [MatrixDataSource]
    public async Task Should_Answer_A_Thrown_Refusal_As_The_Case_Over_Http(
        [Matrix(false, true)] bool controllers,
        [Matrix(Refusal.Unauthorized, Refusal.Forbidden)] int status,
        CancellationToken cancellationToken
    )
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();

        var answered = await Problem(http, HttpMethod.Get, "answered", status, cancellationToken);
        await answered.Case.Should().BeEqualTo(status == Refusal.Forbidden ? "Forbidden" : "Unauthorized");
        await answered.Detail.Should().BeEqualTo(status == Refusal.Forbidden ? Refusal.NotAllowed : Refusal.NotSignedIn);

        await ( await Problem(http, HttpMethod.Get, "thrown", status, cancellationToken) ).Should().BeEqualTo(answered);
        await ( await Problem(http, HttpMethod.Delete, "without-response", status, cancellationToken) ).Should().BeEqualTo(answered);
        await ( await Problem(http, HttpMethod.Get, "streamed", status, cancellationToken) ).Should().BeEqualTo(answered);
    }

    [Test]
    [Arguments(Refusal.Unauthorized)]
    [Arguments(Refusal.Forbidden)]
    public async Task Should_Answer_A_Thrown_Refusal_As_The_Case_Over_Grpc(int status, CancellationToken cancellationToken)
    {
        await using var server = await Start(grpc: true);
        using var channel = GrpcChannel.ForAddress(server.GetTestServer().BaseAddress, new() { HttpHandler = server.GetTestServer().CreateHandler() });
        var refusals = channel.CreateGrpcService<Refusals.IRefusalsServiceContract>();
        var context = new ProtoBuf.Grpc.CallContext(new CallOptions(cancellationToken: cancellationToken));

        var answered = await Status(async () => await refusals.AnswerRefusal(new AnswerRefusal.Request(status), context));
        await answered.Should().BeEqualTo(
            status == Refusal.Forbidden ? (StatusCode.PermissionDenied, Refusal.NotAllowed, "Forbidden") : (StatusCode.Unauthenticated, Refusal.NotSignedIn, "Unauthorized")
        );

        await ( await Status(async () => await refusals.ThrowRefusal(new ThrowRefusal.Request(status), context)) ).Should().BeEqualTo(answered);
        await ( await Status(async () => await refusals.ThrowRefusalWithoutResponse(new ThrowRefusalWithoutResponse.Request(status), context)) ).Should().BeEqualTo(answered);
        await ( await Status(async () => { await foreach (var _ in refusals.StreamRefusal(new StreamRefusal.Request(status), context)) { } }) ).Should().BeEqualTo(answered);
    }

    // GraphQL hosts have no streams (LPAD1015).
    [Test]
    [Arguments(Refusal.Unauthorized)]
    [Arguments(Refusal.Forbidden)]
    public async Task Should_Answer_A_Thrown_Refusal_As_The_Case_Over_GraphQL(int status, CancellationToken cancellationToken)
    {
        await using var server = await Start(graphql: true);
        using var http = server.GetTestClient();

        var answered = await Error(http, "answerRefusal", "AnswerRefusalRequest", " { id }", status, cancellationToken);
        await answered.Should().BeEqualTo(status == Refusal.Forbidden ? ("FORBIDDEN", Refusal.NotAllowed, "Forbidden") : ("UNAUTHENTICATED", Refusal.NotSignedIn, "Unauthorized"));

        await ( await Error(http, "throwRefusal", "ThrowRefusalRequest", " { id }", status, cancellationToken) ).Should().BeEqualTo(answered);
        await ( await Error(http, "throwRefusalWithoutResponse", "ThrowRefusalWithoutResponseRequest", "", status, cancellationToken) ).Should().BeEqualTo(answered);
    }

    private static async Task<WebApplication> Start(bool controllers = false, bool grpc = false, bool graphql = false)
    {
        var specular = ISpecularProvider.Mock();
        specular.GetAssemblies(Any(), Any(), Any(), Any()).Returns([]);
        var context = await DovetailContextBuilder.Create([], new Dictionary<object, object>(), []).Set(specular.Object).CreateAsync();
        return await Refusals.ServerApp.StartAsync(
            controllers,
            grpc,
            graphql,
            refusals: true,
            services: services =>
            {
                services.AddSingleton<IStartupFilter, ExceptionHandler>();
                IServiceJoint[] joints =
                [
                    new ProblemDetailsJoint(),
                    .. controllers ? [new MvcJoint()] : Array.Empty<IServiceJoint>(),
                    .. grpc ? [new GrpcJoint()] : Array.Empty<IServiceJoint>(),
                    .. graphql ? [new GraphqlJoint()] : Array.Empty<IServiceJoint>(),
                ];
                foreach (var joint in joints) joint.Register(context, services);
            }
        );
    }

    private static async Task<Answer> Problem(System.Net.Http.HttpClient http, HttpMethod method, string route, int status, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, new Uri($"api/refusals/{route}?status={status}", UriKind.Relative));
        using var response = await http.SendAsync(request, cancellationToken);
        await response.StatusCode.Should().BeEqualTo((HttpStatusCode)status);
        await response.Content.Headers.ContentType?.MediaType.Should().BeEqualTo("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        await problem.GetProperty("status").GetInt32().Should().BeEqualTo(status);
        return new(Text("title"), Text("detail"), Text("case"));

        string? Text(string name) => problem.TryGetProperty(name, out var value) ? value.GetString() : null;
    }

    private static async Task<(StatusCode Status, string Detail, string? Case)> Status(Func<Task> call)
    {
        var error = await call.Should().Throw<RpcException>();
        return (error!.StatusCode, error.Status.Detail, error.Trailers.GetValue("case"));
    }

    private static async Task<(string? Code, string? Message, string? Case)> Error(
        System.Net.Http.HttpClient http,
        string field,
        string input,
        string selection,
        int status,
        CancellationToken cancellationToken
    )
    {
        var body = JsonSerializer.Serialize(
            new { query = $"mutation($request: {input}!) {{ {field}(request: $request){selection} }}", variables = new { request = new { status } } }
        );
        using var response = await http.PostAsync("graphql", new StringContent(body, Encoding.UTF8, "application/json"), cancellationToken);
        var answer = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        var error = answer.GetProperty("errors")[0];
        var extensions = error.GetProperty("extensions");
        return (
            extensions.GetProperty("code").GetString(),
            error.GetProperty("message").GetString(),
            extensions.TryGetProperty("case", out var @case) ? @case.GetString() : null
        );
    }

    // Without the type, which a generated controller leaves out of its problem cases and ASP.NET Core fills in for the others.
    private sealed record Answer(string? Title, string? Detail, string? Case);

    // The exception handler, as an application adds it: app.UseExceptionHandler().
    private sealed class ExceptionHandler : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
            app =>
            {
                app.UseExceptionHandler();
                next(app);
            };
    }
}

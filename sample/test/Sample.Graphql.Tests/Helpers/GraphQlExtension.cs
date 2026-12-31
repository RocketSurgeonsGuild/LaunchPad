using Alba;

using HotChocolate;
using HotChocolate.AspNetCore.Instrumentation;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Sample.Core;
using Sample.Testing;

namespace Sample.Graphql.Tests.Helpers;

internal class GraphQlExtension : IAlbaExtension
{
    public void Dispose() { }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    public Task Start(IAlbaHost host) => Task.CompletedTask;

    public void Configure(IAlbaHostBuilder builder)
    {
        builder.ConfigureServices(
            z => z
                .AddW3CLogging(_ => { })
                .AddHttpLogging(_ => { })
                .AddGraphQL()
                // the listener is a schema service; the logger comes from the application services
                .AddDiagnosticEventListener(
                     sp => new TestServerDiagnosticEventListener(
                         sp.GetRootServiceProvider().GetRequiredService<ILogger<TestServerDiagnosticEventListener>>()
                     )
                 )
                .ModifyRequestOptions(
                     opt => opt.IncludeExceptionDetails = true
                 )
        );
        builder.ConfigureServices(
            s =>
            {
                s.AddHttpClient();
                s.AddRocketClient();
                s.ConfigureOptions<CO>();
            }
        );
    }

    public class CO(TestServer testServer) : PostConfigureOptions<HttpClientFactoryOptions>(Options.DefaultName, null)
    {
        public override void PostConfigure(string? name, HttpClientFactoryOptions options)
        {
            options.HttpMessageHandlerBuilderActions.Add(
                builder => builder.PrimaryHandler = testServer.CreateHandler(Scopes.All)
            );

            options.HttpClientActions.Add(
                client => client.BaseAddress = new(testServer.BaseAddress + "graphql/")
            );
        }
    }
}

public class TestServerDiagnosticEventListener(ILogger<TestServerDiagnosticEventListener> logger) : ServerDiagnosticEventListener
{
    public override void HttpRequestError(HttpContext context, Exception exception) => logger.LogError(exception, "HttpRequestError");

    public override void HttpRequestError(HttpContext context, IError error) => logger.LogError(error.Exception, "HttpRequestError");
}

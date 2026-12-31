using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Refit;

using Sample.Core;

namespace Sample.Testing;

/// <summary>
///     A test that calls its own web app through the Refit client Chirograph generates from the application's OpenAPI document.
/// </summary>
/// <typeparam name="TEntryPoint">The <c>Program</c> of the web app.</typeparam>
/// <typeparam name="TClient">The generated client.</typeparam>
/// <param name="addClient">The <c>AddSampleClient()</c> that is generated with it.</param>
public abstract class RefitClientTest<TEntryPoint, TClient>(Func<IServiceCollection, IHttpClientBuilder> addClient) : WebAppFixtureTest<TEntryPoint>
    where TEntryPoint : class
    where TClient : class
{
    // Refit 17 has no reflection based JSON until it is asked for.
    static RefitClientTest() => ReflectionSupport.EnsureRegistered();

    /// <summary>
    ///     For a header the generated client takes as an argument but the test doesn't send (If-Match, If-None-Match, Idempotency-Key):
    ///     Refitter makes every header an operation lists a required parameter, and a null one is left out of the request.
    /// </summary>
    protected static string NoHeader => null!;

    /// <summary>
    ///     The Refit client Chirograph generates from the sample's OpenAPI document, registered with its generated
    ///     <c>AddSampleClient()</c> and sent to the test server.
    /// </summary>
    /// <remarks>
    ///     Properties without a value are left out of the requests: the sample's patch requests treat a property that is sent as
    ///     <see langword="null" /> as a change, where an <c>Assigned</c> value it doesn't send is left alone.
    /// </remarks>
    protected TClient Client => field ??= CreateRefitClient();

    private TClient CreateRefitClient()
    {
        var services = new ServiceCollection();
        // the client's address, under the section the generated registration reads (Clients:SampleClient)
        services.AddSingleton<IConfiguration>(
            new ConfigurationBuilder()
               .AddInMemoryCollection([new("Clients:SampleClient:BaseAddress", AlbaHost.Server.BaseAddress.ToString())])
               .Build()
        );
        services.AddSingleton(
            new RefitSettings(
                new SystemTextJsonContentSerializer(
                    new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)
                    {
                        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
                    }
                )
            )
        );
        // the project references Microsoft.Extensions.ServiceDiscovery (through LaunchPad's hosting), so the generated registration resolves
        // its address through service discovery, which needs a provider: the pass-through one sends the BaseAddress as it is
        services.AddServiceDiscovery();
        addClient(services).ConfigurePrimaryHttpMessageHandler(() => AlbaHost.CreateHandler(Scopes.All));
        return services.BuildServiceProvider().GetRequiredService<TClient>();
    }

    /// <summary>
    ///     Sends <paramref name="json" /> as a patch to <paramref name="path" /> on the test server, and returns its status and its body: for
    ///     a body the generated client can't write, which leaves <see langword="null" /> properties out.
    /// </summary>
    protected async Task<(System.Net.HttpStatusCode Status, System.Text.Json.Nodes.JsonObject? Body)> PatchJson(string path, string json)
    {
        using var http = CreateClient();
        using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        using var response = await http.PatchAsync(new Uri(path, UriKind.Relative), content);
        var body = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, body.Length > 0 ? System.Text.Json.Nodes.JsonNode.Parse(body) as System.Text.Json.Nodes.JsonObject : null);
    }

    /// <summary>
    ///     Runs a request that has to fail, and returns its status and its problem details.
    /// </summary>
    protected static async Task<(System.Net.HttpStatusCode Status, TProblem? Problem)> Failure<TProblem>(Func<Task> request)
        where TProblem : class
    {
        try
        {
            await request();
        }
        catch (ApiException e)
        {
            return (e.StatusCode, await e.GetContentAsAsync<TProblem>());
        }

        throw new InvalidOperationException("The request succeeded");
    }
}

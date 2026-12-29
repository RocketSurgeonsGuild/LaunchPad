using System.Text.Json;

using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Networks;

using Floci.Testcontainers.Az;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;

using TUnit.Core.Interfaces;

namespace Rocket.Surgery.LaunchPad.Tests;

/// <summary>
///     The Azure SQL of Floci's emulator of Azure (https://floci.io/floci-az/): a real SQL Server in a container that the emulator starts, one for
///     the whole run.
/// </summary>
/// <remarks>
///     It gets the Docker socket for that. Both containers are removed when the run ends or is killed. On Linux they are published to this machine
///     only; Docker Desktop ignores the setting for that. The server is Microsoft's image, whose licence is accepted here for tests. Read committed
///     snapshot isolation is off in the databases it makes, as everywhere but in Azure.
/// </remarks>
internal sealed class SqlServerContainer : IAsyncInitializer, IAsyncDisposable
{
    /// <summary>
    ///     The requests in a database that wait for another transaction, as the end of a query. SQL Server's own tasks wait for locks too, and
    ///     <c>blocking_session_id</c> also says that a request waits for something else, such as a page to be read.
    /// </summary>
    public const string WaitingForALock =
        "FROM sys.dm_exec_requests AS request JOIN sys.dm_exec_sessions AS session ON session.session_id = request.session_id WHERE request.database_id = DB_ID() AND session.is_user_process = 1 AND request.wait_type LIKE 'LCK%'";

    private const string Server = "/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/tests/providers/Microsoft.Sql/servers/tests";

    private readonly INetwork _network;
    private readonly FlociAzContainer _container;

    public SqlServerContainer()
    {
        // The emulator can't be told where to publish the server, so the network both are on says it.
        var network = $"launchpad-{Guid.NewGuid():n}";
        _network = new NetworkBuilder()
                  .WithName(network)
                  .WithCreateParameterModifier(parameters => parameters.Options = new Dictionary<string, string> { ["com.docker.network.bridge.host_binding_ipv4"] = "127.0.0.1" })
                  .Build();
        _container = new FlociAzBuilder("floci/floci-az:0.20.0")
                    .WithSql(new() { AcceptEula = "Y" })
                    .WithNetwork(_network)
                    .WithEnvironment("FLOCI_AZ_DOCKER_NETWORK", network)
                    .Build();
    }

    /// <summary>The master database, for an administrator.</summary>
    public string ConnectionString { get; private set; } = "";

    public async Task InitializeAsync()
    {
        // Testcontainers' own cleanup knows the emulator, not the containers the emulator starts.
        var reaper = await ResourceReaper.GetAndStartDefaultAsync(TestcontainersSettings.OS.DockerEndpointAuthConfig, NullLogger.Instance);
        await reaper.RegisterFilterAsync($"label=floci_namespace={_container.ResourceNamespace}");
        await _network.CreateAsync();
        await _container.StartAsync();

        using var azure = new HttpClient { BaseAddress = new(_container.GetEndpoint()) };
        var (user, password) = ("launchpad", $"Aa1!{Guid.NewGuid():n}");
        using var created = await azure.PutAsJsonAsync($"{Server}?api-version=2021-11-01", new { location = "eastus", properties = new { administratorLogin = user, administratorLoginPassword = password } });
        created.EnsureSuccessStatusCode();
        using var limit = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        while (await State(azure, limit.Token) is not "Ready" and var state)
        {
            if (state == "Failed") throw new InvalidOperationException($"SQL Server didn't start.{Environment.NewLine}{( await _container.GetLogsAsync(ct: limit.Token) ).Stdout}");
            await Task.Delay(500, limit.Token);
        }

        var address = await azure.GetFromJsonAsync<JsonElement>("/devstoreaccount1-sql/servers/tests/connect", limit.Token);
        ConnectionString = new SqlConnectionStringBuilder
        {
            DataSource = $"{address.GetProperty("host").GetString()},{address.GetProperty("port").GetInt32()}",
            InitialCatalog = "master",
            UserID = user,
            Password = password,
            TrustServerCertificate = true,
            // A machine that emulates the server's processor takes its time.
            ConnectTimeout = 60,
            CommandTimeout = 120,
        }.ConnectionString;
    }

    public async ValueTask DisposeAsync()
    {
        await _container.DisposeAsync();
        await _network.DisposeAsync();
    }

    private static async Task<string?> State(HttpClient azure, CancellationToken cancellationToken) =>
        ( await azure.GetFromJsonAsync<JsonElement>($"{Server}?api-version=2021-11-01", cancellationToken) ).GetProperty("properties").GetProperty("state").GetString();
}

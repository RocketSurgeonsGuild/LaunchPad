using System.Text;
using System.Text.Json;

using Docker.DotNet;
using Docker.DotNet.Models;

using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Networks;

using Floci.Testcontainers.Az;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;

using TUnit.Core.Interfaces;

#pragma warning disable CA2025 // The log is followed until its task has ended, before the stream it is copied to is disposed.

namespace Rocket.Surgery.LaunchPad.Tests;

/// <summary>
///     The Azure SQL of Floci's emulator of Azure (https://floci.io/floci-az/): a real SQL Server in a container that the emulator starts, one for
///     the whole run.
/// </summary>
/// <remarks>
///     It gets the Docker socket for that. Both containers are removed when the run ends or is killed. On Linux they are published to this machine
///     only; Docker Desktop ignores the setting for that. The server is Microsoft's image, whose licence is accepted here for tests. Read committed
///     snapshot isolation is off in the databases it makes, as everywhere but in Azure. A server that doesn't come up, as happens on
///     CI now and then, is started once more. That is never silent: what the first start wrote goes to the console, and to the summary of a run on
///     CI when the second one works. When that fails too, the exception has both.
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

    private const int Starts = 2;

    private readonly INetwork _network;
    private readonly FlociAzContainer _container;

    public SqlServerContainer() : this(new() { AcceptEula = "Y" }) { }

    /// <summary>With settings of its own, for a test of what is said when the server doesn't start.</summary>
    public SqlServerContainer(SqlConfig settings)
    {
        // The emulator can't be told where to publish the server, so the network both are on says it.
        var network = $"launchpad-{Guid.NewGuid():n}";
        _network = new NetworkBuilder()
                  .WithName(network)
                  .WithCreateParameterModifier(parameters => parameters.Options = new Dictionary<string, string> { ["com.docker.network.bridge.host_binding_ipv4"] = "127.0.0.1" })
                  .Build();
        _container = new FlociAzBuilder("floci/floci-az:0.20.0")
                    .WithSql(settings)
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
        using var docker = TestcontainersSettings.OS.DockerEndpointAuthConfig.GetDockerClientBuilder().Build();
        var (user, password) = ("launchpad", $"Aa1!{Guid.NewGuid():n}");
        var failures = "";
        for (var start = 1; await Start(azure, docker, user, password) is { } failure; start++)
        {
            var said = $"SQL Server didn't start (start {start} of {Starts}). {failure}{Environment.NewLine}";
            failures += said;
            if (start == Starts) throw new InvalidOperationException(failures);
            // At once, as the run may be cancelled during the next start.
            Console.WriteLine(said);
        }

        if (failures.Length > 0) await Report(failures);

        var address = await azure.GetFromJsonAsync<JsonElement>("/devstoreaccount1-sql/servers/tests/connect");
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

    /// <summary>Starts the server, and says everything there is to know when it didn't come up.</summary>
    private async Task<string?> Start(HttpClient azure, DockerClient docker, string user, string password)
    {
        using var written = new MemoryStream();
        using var following = new CancellationTokenSource();
        // From the beginning, as the emulator removes the server's container, and its log, when it gives up.
        var log = Follow(docker, written, following.Token);
        var reason = await Create(azure, user, password);
        following.CancelAfter(reason is null ? TimeSpan.Zero : TimeSpan.FromSeconds(5));
        await log;
        return reason is null
            ? null
            : $"{reason}{Environment.NewLine}The server wrote:{Environment.NewLine}{Encoding.UTF8.GetString(written.ToArray())}{Environment.NewLine}The emulator wrote:{Environment.NewLine}{await EmulatorLog()}";
    }

    /// <summary>What the emulator wrote. It is for a message only, so it never fails.</summary>
    private async Task<string> EmulatorLog()
    {
        try
        {
            // Each question for the state is two lines of it.
            return string.Join('\n', ( await _container.GetLogsAsync() ).Stdout.Split('\n').Where(line => !line.Contains("Incoming request", StringComparison.Ordinal) && !line.Contains("Dispatching", StringComparison.Ordinal)));
        }
        catch (Exception exception)
        {
            return $"(Not read: {exception.Message})";
        }
    }

    /// <summary>Asks for the server, which starts one that failed again, and waits for it. Says why it isn't ready.</summary>
    private static async Task<string?> Create(HttpClient azure, string user, string password)
    {
        // The emulator gives up after a minute or two, and the first start may have to pull the image.
        using var limit = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        try
        {
            using var created = await azure.PutAsJsonAsync(
                $"{Server}?api-version=2021-11-01",
                new { location = "eastus", properties = new { administratorLogin = user, administratorLoginPassword = password } },
                limit.Token
            );
            created.EnsureSuccessStatusCode();
            while (true)
            {
                var state = await State(azure, limit.Token);
                if (state == "Ready") return null;
                if (state == "Failed") return "The emulator gave up.";
                await Task.Delay(500, limit.Token);
            }
        }
        catch (Exception exception)
        {
            return exception.ToString();
        }
    }

    /// <summary>Copies what the server's container writes until it ends, and says how it ended. It is for a message only, so it never fails.</summary>
    private async Task Follow(DockerClient docker, MemoryStream written, CancellationToken cancellationToken)
    {
        try
        {
            var label = new Dictionary<string, bool> { [$"floci_namespace={_container.ResourceNamespace}"] = true };
            var ofThisEmulator = new ContainersListParameters { All = true, Filters = new Dictionary<string, IDictionary<string, bool>> { ["label"] = label } };
            ContainerListResponse? server;
            while (( server = ( await docker.Containers.ListContainersAsync(ofThisEmulator, cancellationToken) ).FirstOrDefault(IsServer) ) is null) await Task.Delay(500, cancellationToken);
            // Asked for before it ends, as there is nobody to ask once the emulator has removed the container.
            var ended = docker.Containers.WaitContainerAsync(server.ID, cancellationToken);
            using (var log = await docker.Containers.GetContainerLogsAsync(server.ID, new() { ShowStdout = true, ShowStderr = true, Follow = true }, cancellationToken))
                await log.CopyOutputToAsync(Stream.Null, written, written, cancellationToken);
            written.Write(Encoding.UTF8.GetBytes($"It ended with exit code {( await ended ).StatusCode}{( await HadNoMemory(server.ID) ? ", as it had no memory left" : "" )}."));
        }
        catch (Exception exception)
        {
            written.Write(Encoding.UTF8.GetBytes($"(Not followed any further: {exception.Message})"));
        }

        async Task<bool> HadNoMemory(string container)
        {
            try
            {
                return ( await docker.Containers.InspectContainerAsync(container, cancellationToken) ).State.OOMKilled;
            }
            catch (DockerContainerNotFoundException)
            {
                return false;
            }
        }

        // Docker ends the log of a container that hasn't started at once, empty.
        static bool IsServer(ContainerListResponse container) => container.State != "created" && container.Names.Any(name => name.EndsWith("-sql-tests", StringComparison.Ordinal));
    }

    /// <summary>Says that a server came up at its second start only, in the summary that a run on CI shows first.</summary>
    private static async Task Report(string failures)
    {
        if (Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is not { Length: > 0 } summary) return;
        try
        {
            await File.AppendAllTextAsync(summary, $"\n### SQL Server was started twice for {typeof(SqlServerContainer).Assembly.GetName().Name}\n\n```text\n{failures}\n```\n");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine(exception);
        }
    }

    private static async Task<string?> State(HttpClient azure, CancellationToken cancellationToken) =>
        ( await azure.GetFromJsonAsync<JsonElement>($"{Server}?api-version=2021-11-01", cancellationToken) ).GetProperty("properties").GetProperty("state").GetString();
}

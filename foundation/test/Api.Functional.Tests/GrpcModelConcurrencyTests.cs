using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;

namespace Api.Functional.Tests;

/// <summary>
///     Every generated gRPC host adds the types it carries to protobuf-net's process-wide <c>RuntimeTypeModel.Default</c>, once. Hosts mapped at
///     the same time (several servers started by parallel tests, or two services carrying the same contracts) must not race on it: no
///     <c>Duplicate type</c>, and no host building its serializers before the model holds its configuration.
/// </summary>
public class GrpcModelConcurrencyTests
{
    /// <summary>The environment variable with how many times the hosts race. `mise run test:stress` sets it, which CI runs every night.</summary>
    private const string RoundsVariable = "LAUNCHPAD_STRESS_ROUNDS";
    private const int DefaultRounds = 5;
    private const int CallsPerHost = 8;

    private static readonly string[] Hosts = ["Api.Functional.Keryx.Server.RocketsService", "Api.Functional.Keryx.Server.LaunchesService"];

    // The model is configured once per process, so each iteration loads the server and protobuf-net into a fresh load context: a fresh
    // RuntimeTypeModel.Default, configured from scratch by every host at once.
    [Test]
    public async Task Should_Configure_The_Model_From_Many_Hosts_At_Once() => await ( await Race(Rounds()) ).Should().BeEmpty();

    // Each round takes seconds, so a normal run does a few. A value that isn't a number fails: it would leave the full run out without a word.
    private static int Rounds() =>
        Environment.GetEnvironmentVariable(RoundsVariable) is { Length: > 0 } rounds ? Math.Max(1, int.Parse(rounds, NumberStyles.None, CultureInfo.InvariantCulture)) : DefaultRounds;

    // protobuf-net gives up on a model that another thread is busy with, and the service is then mapped without some of its operations. A
    // millisecond stands for the 5 seconds a busy server can take.
    [Test]
    public async Task Should_Keep_Every_Operation_When_The_Model_Is_Busy() => await ( await Race(5, patience: 1) ).Should().BeEmpty();

    private static async Task<List<string>> Race(int iterations, int? patience = null)
    {
        var expected = Sequentially();
        var failures = new List<string>();

        for (var iteration = 0; iteration < iterations; iteration++)
        {
            var context = new IsolatedServerContext();
            try
            {
                if (patience is { } milliseconds) context.SetPatience(milliseconds);
                var calls = new List<(string Host, MethodInfo GetProto)>();
                foreach (var host in Hosts)
                {
                    var getProto = context.LoadServer().GetType(host, throwOnError: true)!.GetMethod("GetProto", BindingFlags.Public | BindingFlags.Static)!;
                    for (var call = 0; call < CallsPerHost; call++) calls.Add((host, getProto));
                }

                using var start = new Barrier(calls.Count);
                var tasks = new Task<string>[calls.Count];
                for (var i = 0; i < calls.Count; i++)
                {
                    var getProto = calls[i].GetProto;
                    tasks[i] = Task.Factory.StartNew(
                        () =>
                        {
                            start.SignalAndWait();
                            return (string)getProto.Invoke(null, null)!;
                        },
                        CancellationToken.None,
                        TaskCreationOptions.LongRunning,
                        TaskScheduler.Default
                    );
                }

                for (var i = 0; i < tasks.Length; i++)
                {
                    try
                    {
                        var proto = await tasks[i];
                        if (!string.Equals(proto, expected[calls[i].Host], StringComparison.Ordinal))
                            failures.Add($"iteration {iteration}: {calls[i].Host}.GetProto() described another model: {Difference(expected[calls[i].Host], proto)}");
                    }
                    catch (TargetInvocationException exception) when (exception.InnerException is { } inner)
                    {
                        failures.Add($"iteration {iteration}: {calls[i].Host}.GetProto() threw {inner.GetType().Name}: {inner.Message}");
                    }
                }
            }
            finally
            {
                context.Unload();
            }
        }

        return failures;
    }

    // The first line that is not the same, without which a failure on a build server says nothing about its cause.
    private static string Difference(string expected, string actual)
    {
        var (expectedLines, actualLines) = (expected.Split('\n'), actual.Split('\n'));
        var line = expectedLines.Zip(actualLines).TakeWhile(pair => string.Equals(pair.First, pair.Second, StringComparison.Ordinal)).Count();
        return $"line {line + 1} is '{actualLines.ElementAtOrDefault(line)}' and not '{expectedLines.ElementAtOrDefault(line)}'";
    }

    // What each host describes when nothing races it: in a fresh load context too, so both sides see the same model.
    private static Dictionary<string, string> Sequentially()
    {
        var context = new IsolatedServerContext();
        try
        {
            var server = context.LoadServer();
            var protos = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var host in Hosts)
                protos[host] = (string)server.GetType(host, throwOnError: true)!.GetMethod("GetProto", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
            return protos;
        }
        finally
        {
            context.Unload();
        }
    }

    // protobuf-net and the server (with its contracts) load afresh; everything else is shared with the test.
    private sealed class IsolatedServerContext() : AssemblyLoadContext(nameof(IsolatedServerContext), isCollectible: true)
    {
        public Assembly LoadServer() => LoadFromAssemblyName(new("Api.Functional.Keryx.Server"));

        public void SetPatience(int milliseconds)
        {
            var type = LoadFromAssemblyName(new("protobuf-net")).GetType("ProtoBuf.Meta.RuntimeTypeModel", throwOnError: true)!;
            var model = type.GetProperty("Default", BindingFlags.Public | BindingFlags.Static)!.GetValue(null);
            type.GetProperty("MetadataTimeoutMilliseconds")!.SetValue(model, milliseconds);
        }

        protected override Assembly? Load(AssemblyName assemblyName) =>
            assemblyName.Name is { } name && ( name.StartsWith("protobuf-net", StringComparison.Ordinal) || name.StartsWith("Api.Functional.Keryx.", StringComparison.Ordinal) )
                ? LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory, name + ".dll"))
                : null;
    }
}

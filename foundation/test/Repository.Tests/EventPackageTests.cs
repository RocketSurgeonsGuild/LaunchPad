using System.Text.RegularExpressions;
using System.Xml.Linq;

using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     The packages of events are split by direction (ADR-0024): what an application gets with one says what it does with events.
/// </summary>
public partial class EventPackageTests
{
    private const string Events = "Rocket.Surgery.LaunchPad.Events";
    private const string Producers = "Rocket.Surgery.LaunchPad.Events.Producers";
    private const string Consumers = "Rocket.Surgery.LaunchPad.Events.Consumers";

    [Test]
    public async Task Should_Not_Bring_One_Direction_With_The_Other()
    {
        await Reached(Events).Should().NotContain(Producers).And.NotContain(Consumers);
        await Reached(Producers).Should().Contain(Events).And.NotContain(Consumers);
        await Reached(Consumers).Should().Contain(Events).And.NotContain(Producers);
    }

    [Test]
    [Arguments("Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents")]
    [Arguments("Rocket.Surgery.LaunchPad.Events.Producers.SignalR")]
    [Arguments("Rocket.Surgery.LaunchPad.Events.EntityFramework")]
    [Arguments("Rocket.Surgery.LaunchPad.Events.AzureServiceBus")]
    [Arguments("Rocket.Surgery.LaunchPad.Events.AzureFunctions")]
    public async Task Should_Bring_The_Publisher_With_What_Sends(string package) =>
        await Reached(package).Should().Contain(Producers).And.NotContain(Consumers);

    // It describes the events of both directions and carries neither.
    [Test]
    public async Task Should_Describe_Events_Without_Either_Direction() =>
        await Reached("Rocket.Surgery.LaunchPad.Events.AsyncApi").Should().Contain(Events).And.NotContain(Producers).And.NotContain(Consumers);

    /// <summary>
    ///     The packages of the repository and of others that an application gets with <paramref name="package" />.
    /// </summary>
    private static IReadOnlyCollection<string> Reached(string package)
    {
        HashSet<string> reached = [];
        Stack<string> left = new([package]);
        while (left.TryPop(out var next))
        {
            if (RepositoryFiles.SolutionProjects.FirstOrDefault(z => Path.GetFileName(z) == $"{next}.csproj") is not { } project) continue;

            foreach (var reference in References(RepositoryFiles.Read(project)).Where(reached.Add)) left.Push(reference);
        }

        return reached;
    }

    // A package has the name of its project.
    private static IEnumerable<string> References(string project) =>
        XDocument.Parse(project)
                 .Descendants()
                 .Where(z => z.Name.LocalName is "ProjectReference" or "PackageReference")
                 .SelectMany(z => ( (string?)z.Attribute("Include") ?? "" ).Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                 .Select(z => ProjectPath().Replace(z, ""));

    [GeneratedRegex(@"^.*[\\/]|\.csproj$")]
    private static partial Regex ProjectPath();
}

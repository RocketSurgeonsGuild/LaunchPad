using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Code;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Api.MinimalApi;
using static Rocket.Surgery.LaunchPad.Analyzers.Api.Core.ApiSyntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Events;

/// <summary>
///     Generates <c>Add{Host}()</c> of every event host over Azure Service Bus, which registers the topic of each listed event and the outbox
///     that keeps the event until it is sent.
/// </summary>
/// <remarks>
///     This is the only place that knows both: Rocket.Surgery.LaunchPad.AzureServiceBus sends and references no database, and
///     Rocket.Surgery.LaunchPad.EntityFramework.Events keeps events for any broker.
/// </remarks>
[Generator]
public sealed class AzureServiceBusGenerator : IIncrementalGenerator
{
    private const string ServiceCollection = "global::Microsoft.Extensions.DependencyInjection.IServiceCollection";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var hosts = EventHostPipeline.Hosts(context)
                                     .Select(static (hosts, _) => hosts.Where(host => host.Transport == EventTransportKind.AzureServiceBus).ToEquatableArray())
                                     .WithTrackingName("AzureServiceBusHosts");
        context.RegisterSourceOutput(hosts, static (output, models) => Emit(output, models));
        context.RegisterSourceOutput(hosts.Combine(JsonMetadataCoverage.Provider(context, hosts)), static (output, pair) => JsonMetadataCoverage.Report(output, pair.Left, pair.Right));
    }

    private static void Emit(SourceProductionContext output, EquatableArray<EventHostModel> hosts)
    {
        var topics = new Dictionary<string, (EventHostModel Host, EventListingModel Listing)>(StringComparer.OrdinalIgnoreCase);
        var hintNames = new HintNames();
        foreach (var host in hosts)
        {
            output.AddSource(hintNames.Add(host.FullyQualifiedName, ".AzureServiceBus.g.cs"), Write(host));
            foreach (var listing in host.Events)
            {
                if (topics.TryGetValue(listing.Name, out var other))
                {
                    output.ReportDiagnostic(
                        Diagnostic.Create(
                            EventDiagnostics.DuplicateTopic,
                            listing.Location?.ToLocation() ?? Location.None,
                            Display(other.Listing),
                            other.Host.Name,
                            Display(listing),
                            host.Name,
                            listing.Name
                        )
                    );
                }
                else
                {
                    topics.Add(listing.Name, (host, listing));
                }
            }
        }
    }

    private static string Display(EventListingModel listing) => listing.Type.Replace("global::", "");

    private static string Write(EventHostModel host)
    {
        var add = Method(
                Modifiers(SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword),
                Type(ServiceCollection),
                $"Add{host.Name}",
                Parameters(This(Type(ServiceCollection), "services")),
                Registrations(host)
            )
           .Documented(
                $"<summary>\n    Registers what keeps a published event of <see cref=\"{host.Identifier}\" /> with the changes of <see cref=\"{Xml(host.DbContext!)}\" />, and sends it to\n    its Azure Service Bus topic once they are committed. Calling it again changes nothing.\n</summary>\n<returns>The services.</returns>"
            );
        var type = Class(host.Identifier, Modifiers(Accessibility(host.Accessibility), SyntaxKind.StaticKeyword, SyntaxKind.PartialKeyword), [add])
           .AddAttributeLists(GeneratedCode("Rocket.Surgery.LaunchPad.Events.AzureServiceBus", typeof(AzureServiceBusGenerator).Assembly.GetName().Version));
        return Render(host.Namespace, [type]).AllowObsolete(host.Events.Any(e => e.IsObsolete));
    }

    private static IEnumerable<CodeStatement> Registrations(EventHostModel host)
    {
        var services = Id("services");
        var name = host.Namespace is null ? host.Name : $"{host.Namespace}.{host.Name}";
        yield return ThrowIfNull("services");
        yield return Statement(Invoke(Member($"global::{EventNames.Namespace}.EventServiceCollectionExtensions", "AddLaunchPadEvents"), services));
        foreach (var listing in host.Events)
        {
            yield return Statement(
                Invoke(
                    Member($"global::{EventNames.AzureServiceBusPackage}.AzureServiceBusServiceCollectionExtensions", "AddAzureServiceBusTopic"),
                    services,
                    Literal(listing.Name)
                )
            );
            yield return Statement(
                Invoke(
                    GenericMember(Name($"global::{EventNames.OutboxPackage}.OutboxServiceCollectionExtensions"), "AddOutboxEvent", Type(host.DbContext!), Type(listing.Type)),
                    services,
                    Literal(name),
                    Literal(listing.Name),
                    StaticLambda(
                        "provider",
                        Invoke(Member($"global::{EventNames.AzureServiceBusPackage}.AzureServiceBusEventSender", "Create"), Id("provider"), Literal(listing.Name))
                    )
                )
            );
        }

        yield return Return(services);
    }
}

using Rocket.Surgery.LaunchPad.Analyzers.Json;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Analyzers.Tests;

public class JsonContextManifestGeneratorTests() : GeneratorTest()
{
    [Test]
    public async Task Should_List_Requests_Responses_Patches_And_Opted_In_Types()
    {
        var result = await Builder
                          .WithGenerator<JsonContextManifestGenerator>()
                          // C# 15, for the native union below
                          .WithLanguageVersion(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Preview)
                          .AddReferences(typeof(JsonContextTypeAttribute), typeof(IPropertyTracking<>), typeof(Keryx.IRequest<>))
                          .AddSources(
                               """
                               #nullable enable
                               using System.Collections.Generic;
                               using Keryx;
                               using Rocket.Surgery.LaunchPad.Foundation;
                               using Rocket.Surgery.LaunchPad.Foundation;

                               namespace Sample.Core
                               {
                                   public record RocketModel(System.Guid Id, string Name);
                                   public record LaunchModel(string Pad);

                                   public static class GetRocket { public record Request(System.Guid Id) : IRequest<RocketModel?>; }
                                   public static class ListRockets { public record Request(string? Name) : IStreamRequest<RocketModel>; }
                                   public static class ListLaunches { public record Request : IRequest<IEnumerable<LaunchModel>>; }
                                   public static class DeleteRocket { public record Request(System.Guid Id) : IRequest; }
                                   public static class CountRockets { public record Request : IRequest<int>; }
                                   public static partial class EditRocket
                                   {
                                       public record Request(System.Guid Id, string Name) : IRequest<RocketModel>;
                                       public partial record PatchRequest(System.Guid Id) : IRequest<RocketModel>, IPropertyTracking<Request>
                                       {
                                           public Request ApplyChanges(Request state) => state;
                                           void IPropertyTracking<Request>.ResetChanges() { }
                                       }
                                   }

                                   // A union response: its cases are listed, not the union, and LaunchPad's standard problems aren't.
                                   public record RocketConflict(System.Guid ExistingId);
                                   public static class RenameRocket
                                   {
                                       public record Request(System.Guid Id, string Name) : IRequest<Result>;

                                       public union Result(RocketModel, NotFound, RocketConflict);
                                   }

                                   [IncludeInJsonContext]
                                   public record Telemetry(double Altitude);

                                   // Not listed: the application's context couldn't name it.
                                   internal record Hidden(string Value) : IRequest<RocketModel>;
                                   public record Unmarked(string Value);
                               }
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result).UseFileName($"{nameof(JsonContextManifestGeneratorTests)}.{nameof(Should_List_Requests_Responses_Patches_And_Opted_In_Types)}");
    }

    [Test]
    public async Task Should_Write_Nothing_Without_LaunchPad_Foundation()
    {
        var result = await Builder
                          .WithGenerator<JsonContextManifestGenerator>()
                          .AddReferences(typeof(Keryx.IRequest<>))
                          .AddSources("namespace Sample.Core { public record Request : Keryx.IRequest<int>; }")
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result).UseFileName($"{nameof(JsonContextManifestGeneratorTests)}.{nameof(Should_Write_Nothing_Without_LaunchPad_Foundation)}");
    }

    // Keryx's request shapes: a unary request answering a model, a stream, a request without a response (an IRequest, whose unit response
    // isn't listed) and a patch.
    [Test]
    public async Task Should_List_The_Requests_Of_Each_Shape()
    {
        var result = await Builder
                          .WithGenerator<JsonContextManifestGenerator>()
                          .AddReferences(typeof(JsonContextTypeAttribute), typeof(IPropertyTracking<>), typeof(Keryx.IRequest<>))
                          .AddSources(
                               """
                               #nullable enable
                               using Keryx;
                               using Rocket.Surgery.LaunchPad.Foundation;

                               namespace Sample.Core
                               {
                                   public record RocketModel(System.Guid Id, string Name);
                                   public record LaunchModel(string Pad);

                                   public static class GetRocket { public record Request(System.Guid Id) : IRequest<RocketModel?>; }
                                   public static class LaunchRocket { public record Request(System.Guid Id) : IRequest<LaunchModel>; }
                                   public static class ListRockets { public record Request(string? Name) : IStreamRequest<RocketModel>; }
                                   public static class DeleteRocket { public record Request(System.Guid Id) : IRequest; }

                                   public static partial class EditRocket
                                   {
                                       public record Request(System.Guid Id, string Name);
                                       public partial record PatchRequest(System.Guid Id) : IRequest<RocketModel>, IPropertyTracking<Request>
                                       {
                                           public Request ApplyChanges(Request state) => state;
                                           void IPropertyTracking<Request>.ResetChanges() { }
                                       }
                                   }

                                   [IncludeInJsonContext]
                                   public record Telemetry(double Altitude);
                               }
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    // A paged response lists its page type and the item type, the item type once however many page shapes use it, and a page that is the
    // value case of a union too.
    [Test]
    public async Task Should_List_The_Page_Types_Of_Each_Item_Type()
    {
        var result = await Builder
                          .WithGenerator<JsonContextManifestGenerator>()
                          .WithLanguageVersion(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Preview)
                          .AddReferences(typeof(JsonContextTypeAttribute), typeof(CursorPage<>), typeof(Keryx.IRequest<>))
                          .AddSources(
                               """
                               #nullable enable
                               using Keryx;
                               using Rocket.Surgery.LaunchPad.Foundation;

                               namespace Sample.Core
                               {
                                   public record RocketModel(System.Guid Id, string Name);
                                   public record LaunchModel(string Pad);

                                   public static class PageRockets { public record Request(string? After, int? Limit) : IRequest<CursorPage<RocketModel>>, ICursorPageRequest; }
                                   public static class NumberRockets { public record Request(int? Page, int? PageSize) : IRequest<OffsetPage<RocketModel>>, IOffsetPageRequest; }
                                   public static class PageLaunches
                                   {
                                       public record Request(string? After, int? Limit) : IRequest<Result>, ICursorPageRequest;

                                       public union Result(CursorPage<LaunchModel>, NotFound);
                                   }
                               }
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    // An event crosses the wire like a request does. A type marked [Event] is listed where it is declared, and one an event host lists where the
    // host is, which is what covers a closed generic event and one of a library that marks nothing. A union is written as itself, so it is listed
    // as itself.
    [Test]
    public async Task Should_List_Events()
    {
        var result = await Builder
                          .WithGenerator<JsonContextManifestGenerator>()
                          .WithLanguageVersion(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Preview)
                          .AddReferences(typeof(JsonContextTypeAttribute))
                          .AddSources(
                               """
                               #nullable enable
                               using Rocket.Surgery.LaunchPad.Events;

                               namespace Sample.Core
                               {
                                   [Event] public record RocketLaunched(System.Guid Id);
                                   [Event(Name = "countdown.held")] public readonly record struct CountdownHeld(string Reason);
                                   [Event] public union Outcome(Landed, Lost);
                                   public record Landed(string Site);
                                   public record Lost(string LastContact);
                                   public record Changed<T>(T Value);
                                   public record Listed(string Value);

                                   // Not listed: nothing says it is an event, or the application's context couldn't name it.
                                   public record Unmarked(string Value);
                                   [Event] internal record Hidden(string Value);
                                   [Sends<Unmarked>] public static partial class NotAHost;

                                   [EventHost(EventTransport.ServerSentEvents)]
                                   [Sends<RocketLaunched>]
                                   [Sends<Listed>]
                                   [Sends<Changed<RocketLaunched>>]
                                   public static partial class LaunchEvents;
                               }
                               """,
                               // What LaunchPad writes into the project, which the harness doesn't show this generator.
                               """
                               namespace Rocket.Surgery.LaunchPad.Events
                               {
                                   internal enum EventTransport { ServerSentEvents }
                                   internal sealed class EventAttribute : System.Attribute { public string? Name { get; set; } }
                                   internal sealed class EventHostAttribute(EventTransport transport) : System.Attribute { public EventTransport Transport { get; } = transport; }
                                   [System.AttributeUsage(System.AttributeTargets.Class, AllowMultiple = true)]
                                   internal sealed class SendsAttribute<TEvent> : System.Attribute;
                               }
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    // Only the event is read from the message: the request LaunchPad makes from it, and the outcome of its handler, stay in the application.
    [Test]
    public async Task Should_List_Received_Events_Without_Their_Requests()
    {
        var result = await Builder
                          .WithGenerator<JsonContextManifestGenerator>()
                          .WithLanguageVersion(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Preview)
                          .AddReferences(typeof(JsonContextTypeAttribute), typeof(Keryx.IRequest<>), typeof(Rocket.Surgery.LaunchPad.Events.Outcome), typeof(Rocket.Surgery.LaunchPad.Events.Received<>))
                          .AddSources(
                               """
                               #nullable enable
                               using Rocket.Surgery.LaunchPad.Events;

                               namespace Sample.Core
                               {
                                   public record RocketLaunched(System.Guid Id);
                                   public static class OnLaunched { public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event); }

                                   [EventHost(EventTransport.AzureServiceBus)]
                                   [Receives<RocketLaunched>]
                                   public static partial class LaunchEvents;
                               }
                               """,
                               // What LaunchPad writes into the project, which the harness doesn't show this generator.
                               """
                               namespace Rocket.Surgery.LaunchPad.Events
                               {
                                   internal enum EventTransport { AzureServiceBus }
                                   internal sealed class EventHostAttribute(EventTransport transport) : System.Attribute { public EventTransport Transport { get; } = transport; }
                                   [System.AttributeUsage(System.AttributeTargets.Class, AllowMultiple = true)]
                                   internal sealed class ReceivesAttribute<TEvent> : System.Attribute;
                               }
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }
}

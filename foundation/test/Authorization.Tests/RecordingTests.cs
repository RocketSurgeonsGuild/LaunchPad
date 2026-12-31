using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Security.Claims;

using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Authorization;

namespace Authorization.Tests;

/// <summary>What is recorded about a refusal: who, what and why in the log, and no caller in the metrics.</summary>
public class RecordingTests
{
    [Test]
    public async Task Should_Log_The_Request_The_Rule_And_The_Caller()
    {
        await using var application = await Application.Create();
        await application.Send(new NeedsScope.Request(), Callers.Named("alice", ("scope", "rockets:read")));
        await application.Send(new NeedsScope.Request(), null);
        await application.Send(new NeedsMissingPolicy.Request(), new(new ClaimsIdentity([new("client_id", "launch-tool"),], "Test")));
        await application.Log.Messages.Should().BeEquivalentTo(
            [
                ( LogLevel.Information, "Refused Authorization.Tests.NeedsScope+Request from alice-id because of RequireScope(\"rockets:write\"): rule_not_met" ),
                ( LogLevel.Information, "Refused Authorization.Tests.NeedsScope+Request from nobody because of RequireScope(\"rockets:write\"): not_signed_in" ),
                ( LogLevel.Error,
                  "Refused Authorization.Tests.NeedsMissingPolicy+Request from launch-tool because of RequirePolicy(\"Misspelled\"): policy_not_found. There is no policy \"Misspelled\". Add it with AddAuthorizationCore() or AddAuthorization()." ),
            ],
            CollectionOrdering.Matching
        );
    }

    [Test]
    public async Task Should_Keep_An_ID_On_One_Line_Of_The_Log()
    {
        await using var application = await Application.Create();
        await application.Send(new NeedsScope.Request(), new(new ClaimsIdentity([new("sub", "x\r\nfail: Refused\u2028Payment" + new string('y', 5000)),], "Test")));
        var text = application.Log.Messages.Single().Text;
        await text.Should().Contain("from x??fail: Refused?Payment");
        await ( text.Length < 500 ).Should().BeTrue();
    }

    [Test]
    public async Task Should_Say_That_A_Signed_In_Caller_Has_No_ID()
    {
        await using var application = await Application.Create();
        // Neither an empty ID counts, nor that of an identity nobody authenticated.
        await application.Send(
            new NeedsScope.Request(),
            new([new ClaimsIdentity([new("sub", ""), new(ClaimTypes.Name, "alice"),], "Test"), new ClaimsIdentity([new("sub", "mallory"),]),])
        );
        await application.Log.Messages.Single().Text.Should()
                         .BeEqualTo("Refused Authorization.Tests.NeedsScope+Request from a caller without an ID because of RequireScope(\"rockets:write\"): rule_not_met");
    }

    [Test]
    public async Task Should_Log_Nothing_About_A_Request_That_Runs()
    {
        await using var application = await Application.Create();
        await application.Send(new NeedsScope.Request(), Callers.WithScopes("rockets:write"));
        await application.Log.Messages.Count.Should().BeEqualTo(0);
    }

    [Test]
    public async Task Should_Count_The_Request_The_Rule_And_The_Reason_And_Not_The_Caller()
    {
        var counted = new ConcurrentQueue<(long Count, string Tags)>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, self) =>
        {
            if (instrument is { Meter.Name: AuthorizationInstrumentation.Name, Name: "launchpad.authorization.refusals", }) self.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>(
            (_, count, tags, _) =>
            {
                var text = string.Join(' ', tags.ToArray().Select(tag => $"{tag.Key}={tag.Value}"));
                // Other tests run at the same time; only this one sends this request.
                if (text.Contains(nameof(NeedsTwoScopes), StringComparison.Ordinal) && text.Contains("not_signed_in", StringComparison.Ordinal)) counted.Enqueue((count, text));
            }
        );
        listener.Start();

        using var activity = new Activity("test").Start();
        await using var application = await Application.Create();
        await application.Send(new NeedsTwoScopes.Request(), null);

        const string tags =
            "launchpad.authorization.request=Authorization.Tests.NeedsTwoScopes+Request launchpad.authorization.rule=RequireScope(\"rockets:read\", \"rockets:write\") launchpad.authorization.reason=not_signed_in";
        await counted.Should().BeEquivalentTo([(1L, tags),]);
        var marked = activity.Events.Single();
        await marked.Name.Should().BeEqualTo("launchpad.authorization.refused");
        await string.Join(' ', marked.Tags.Select(tag => $"{tag.Key}={tag.Value}")).Should().BeEqualTo(tags);
    }
}

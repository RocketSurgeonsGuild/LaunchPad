using System.Text.RegularExpressions;
using Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions;

namespace Events.Consumers.AzureServiceBus.AzureFunctions.Tests;

public partial class FunctionNamesTests
{
    [Test]
    [Arguments("payment.settled", "launch-control", "payment_settled_launch_control")]
    [Arguments("RocketLaunched", "billing", "RocketLaunched_billing")]
    [Arguments("2fa.enabled", "mail", "event_2fa_enabled_mail")]
    public async Task Should_Say_What_The_Function_Receives(string topic, string subscription, string expected) =>
        await Names((topic, subscription)).Should().BeEquivalentTo([expected]);

    // Both would be a_b_c: neither gets the plain name, so it doesn't depend on which comes first.
    [Test]
    public async Task Should_Tell_Names_Apart_That_Read_The_Same()
    {
        var names = Names(("a.b", "c"), ("a", "b-c"), ("d", "e"));

        await names.Distinct(StringComparer.OrdinalIgnoreCase).Count().Should().BeEqualTo(3);
        await names.Should().Contain("d_e");
        await names.Should().NotContain("a_b_c");
        await Names(("a", "b-c"), ("d", "e"), ("a.b", "c")).Order().Should().BeEquivalentTo(names.Order());
    }

    // The host takes no more than 128 characters, a topic's name has up to 260.
    [Test]
    public async Task Should_Shorten_A_Long_Name()
    {
        var names = Names((new string('t', 260), "one"), (new string('t', 260), "two"));

        await names.Distinct().Count().Should().BeEqualTo(2);
        await names.All(name => Allowed().IsMatch(name)).Should().BeTrue();
    }

    private static string[] Names(params (string Topic, string Subscription)[] subscriptions) =>
        [.. FunctionNames.For(subscriptions.Select(one => new EventSubscription(one.Topic, one.Subscription, "Tests.PaymentEvents", _ => null!))).Select(one => one.Name)];

    // The rule of the Functions host.
    [GeneratedRegex(@"^[a-z][a-z0-9_\-]{0,127}$(?<!^host$)", RegexOptions.IgnoreCase)]
    private static partial Regex Allowed();
}

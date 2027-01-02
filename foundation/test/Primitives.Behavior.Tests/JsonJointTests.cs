using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Foundation.Joints;
using Rocket.Surgery.LaunchPad.Primitives.Generated;

namespace Primitives.Behavior.Tests;

/// <summary>
///     A JSON context in the project that declares the domain primitives, as an application has that keeps both in one project. The
///     System.Text.Json generator doesn't see the converters the domain primitive generator writes there, so the context alone writes a domain
///     primitive as an object; with the joint Primitives writes into the application, the application's JSON options write it as its value.
/// </summary>
public class JsonJointTests
{
    private static readonly Guid Id = Guid.Parse("01936f3c-0000-7000-8000-000000000001");

    private static readonly Shipment Sent = new(
        CustomerId.Create(Id),
        CustomerId.Create(Id),
        EmailAddress.Create("ada@example.com"),
        OrderStatus.Processing,
        new() { Street = "12 St James's Square", Country = Country.Create("GB") },
        [Score.Create(1), Score.Create(2)]
    );

    private const string Json =
        """{"customer":"01936f3c-0000-7000-8000-000000000001","payer":"01936f3c-0000-7000-8000-000000000001","email":"ada@example.com","status":"processing","at":{"street":"12 St James\u0027s Square","city":null,"country":"GB","floor":null},"scores":[1,2]}""";

    private static async Task<JsonSerializerOptions> ApplicationOptions()
    {
        var context = await JointContext.Create();
        var services = new ServiceCollection();
        services.AddOptions();
        new SystemTextJsonJoint().Register(context, services);
        new LaunchPadPrimitivesJsonJoint().Register(context, services);
        // An application's own context, at the order an application's contexts have
        services.AddJsonTypeInfoResolver(SameProjectJsonContext.Default);
        return services.BuildServiceProvider().GetRequiredService<IOptions<JsonSerializerOptions>>().Value;
    }

    [Test]
    public async Task Should_Write_A_Domain_Primitive_Of_The_Same_Project_As_Its_Value()
    {
        var options = await ApplicationOptions();
        await JsonSerializer.Serialize(Sent, options).Should().BeEqualTo(Json);
    }

    [Test]
    public async Task Should_Read_A_Domain_Primitive_Of_The_Same_Project_From_Its_Value()
    {
        var options = await ApplicationOptions();
        var read = JsonSerializer.Deserialize<Shipment>(Json, options)!;
        await read.Customer.Should().BeEqualTo(Sent.Customer);
        await read.Payer.Should().BeEqualTo(Sent.Payer);
        await read.Email.Should().BeEqualTo(Sent.Email);
        await read.Status.Should().BeSameReferenceAs(OrderStatus.Processing);
        await read.At.Should().BeEqualTo(Sent.At);
        await read.Scores.Should().BeEquivalentTo(Sent.Scores);
    }

    [Test]
    public async Task Should_Read_A_Value_Through_Its_Rules()
    {
        var options = await ApplicationOptions();
        await PrimitiveAssert.Throws<JsonException>(() => JsonSerializer.Deserialize<Shipment>(Json.Replace("[1,2]", "[101]", StringComparison.Ordinal), options));
    }

    // A context that has the options' own settings writes its types without asking the options (its fast path), which would write the object
    // the System.Text.Json generator took a domain primitive for. A resolver that isn't a context turns that off for the whole chain.
    [Test]
    public async Task Should_Write_The_Value_Where_The_Context_Has_The_Settings_Of_The_Options()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { TypeInfoResolverChain = { LaunchPadPrimitives.JsonResolver, SameProjectWebJsonContext.Default } };
        await JsonSerializer.Serialize(Sent, options).Should().BeEqualTo(Json);
    }

    [Test]
    public async Task Should_Answer_For_Domain_Primitives_Only()
    {
        var options = await ApplicationOptions();
        await Assert.That(LaunchPadPrimitives.JsonResolver.GetTypeInfo(typeof(Shipment), options)).IsNull();
        await Assert.That(LaunchPadPrimitives.JsonResolver.GetTypeInfo(typeof(CustomerId), options)).IsNotNull();
    }
}

public sealed record Shipment(CustomerId Customer, CustomerId? Payer, EmailAddress Email, OrderStatus Status, Address At, IReadOnlyList<Score> Scores);

[JsonSerializable(typeof(Shipment))]
internal sealed partial class SameProjectJsonContext : JsonSerializerContext;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Shipment))]
internal sealed partial class SameProjectWebJsonContext : JsonSerializerContext;

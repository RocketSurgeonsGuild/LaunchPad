using System.Text;
using System.Text.Json;

using NetTopologySuite.Geometries;

using Rocket.Surgery.LaunchPad.Spatial.StrawberryShake;

using StrawberryShake;
using StrawberryShake.Json;

namespace Spatial.StrawberryShake.Tests;

/// <summary>A GeoJSON position in both directions: as a client sends it in the variables of an operation, and as it reads it.</summary>
public class PositionSerializerTests
{
    public static IEnumerable<Func<(Coordinate Position, string Json)>> Positions()
    {
        yield return static () => (new(30.5, -10), "[30.5,-10]");
        yield return static () => (new CoordinateZ(30.5, -10, 120.25), "[30.5,-10,120.25]");
        // A Z that isn't there is NaN, which JSON doesn't have.
        yield return static () => (new CoordinateZ(30.5, -10), "[30.5,-10]");
    }

    [Test]
    [MethodDataSource(nameof(Positions))]
    public async Task Should_Send_A_Position_As_A_Variable_And_Read_It_Back(Coordinate position, string json)
    {
        var serializer = new PositionSerializer();

        using var sent = Send(serializer.Format(position));

        var variable = sent.RootElement.GetProperty("variables").GetProperty("at");
        await variable.GetRawText().Should().BeEqualTo(json);
        var read = serializer.Parse(variable);
        await (read.X, read.Y, read.Z).Should().BeEqualTo((position.X, position.Y, position.Z));
        await ( read is CoordinateZ ).Should().BeEqualTo(!double.IsNaN(position.Z));
    }

    [Test]
    [Arguments("[30.5]")]
    [Arguments("[30.5,-10,120.25,7]")]
    [Arguments("[]")]
    [Arguments("\"30.5,-10\"")]
    public async Task Should_Refuse_What_Is_No_Position_And_Show_It(string json)
    {
        using var document = JsonDocument.Parse(json);

        var refused = Assert.Throws<JsonException>(() => new PositionSerializer().Parse(document.RootElement));

        await refused.Message.Should().Contain(json);
    }

    // As StrawberryShake writes the body of an HTTP request.
    private static JsonDocument Send(object? at)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            new JsonOperationRequestSerializer().Serialize(new("Land", new Document(), new Dictionary<string, object?> { ["at"] = at }), writer);
        }

        return JsonDocument.Parse(stream.ToArray());
    }

    private sealed class Document : IDocument
    {
        public OperationKind Kind => OperationKind.Mutation;
        public ReadOnlySpan<byte> Body => "mutation Land($at: Position!) { land(at: $at) }"u8;
        public DocumentHash Hash { get; } = new("MD5", Convert.ToHexString(Encoding.UTF8.GetBytes("land")));
    }
}

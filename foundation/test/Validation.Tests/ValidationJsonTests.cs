using System.Text.Json.Nodes;
using Rocket.Surgery.LaunchPad.Validation;

namespace Validation.Tests;

public class ValidationJsonTests
{
    [Test]
    public async Task Should_Format_The_Value_Of_A_Placeholder_The_Same_In_Every_Culture()
    {
        await ValidationJson.Format(null).Should().BeNull();
        await ValidationJson.Format("Falcon").Should().BeEqualTo("Falcon");
        await ValidationJson.Format(true).Should().BeEqualTo("true");
        await ValidationJson.Format(false).Should().BeEqualTo("false");
        await ValidationJson.Format(1234.5m).Should().BeEqualTo("1234.5");
        await ValidationJson.Format(-0.25d).Should().BeEqualTo("-0.25");
        await ValidationJson.Format(new DateOnly(2027, 2, 1)).Should().BeEqualTo("2027-02-01");
        await ValidationJson.Format(new TimeOnly(4, 30)).Should().BeEqualTo("04:30:00.0000000");
        await ValidationJson.Format(new DateTime(2027, 2, 1, 4, 30, 0, DateTimeKind.Utc)).Should().BeEqualTo("2027-02-01T04:30:00.0000000Z");
        await ValidationJson.Format(new DateTimeOffset(2027, 2, 1, 4, 30, 0, TimeSpan.FromHours(-5))).Should().BeEqualTo("2027-02-01T04:30:00.0000000-05:00");
        await ValidationJson.Format(new Pad("39A")).Should().BeEqualTo("pad 39A");
    }

    [Test]
    public async Task Should_Write_Every_Part_Of_A_Failure()
    {
        ValidationFailure failure = new("Stages[2].Name", "MaxLength", "Too long", ValidationSeverity.Warning, [new("Max", 30), new("Value", null)]);

        var written = JsonNode.Parse(ValidationJson.ToText([failure]))!;

        await JsonNode.DeepEquals(
                           written,
                           JsonNode.Parse("""[{"path":"Stages[2].Name","code":"MaxLength","message":"Too long","severity":"Warning","arguments":{"Max":"30","Value":null}}]""")
                       )
                      .Should()
                      .BeTrue();
        await JsonNode.DeepEquals(JsonNode.Parse(ValidationJson.ToUtf8Bytes([failure])), written).Should().BeTrue();
        await ValidationJson.ToText([]).Should().BeEqualTo("[]");
    }

    [Test]
    public async Task Should_Write_Text_A_Header_Can_Carry()
    {
        const string Message = "Zu lang: \"Größe\" 名前 🚀\r\nX-Injected: 1";

        var text = ValidationJson.ToText([new("Größe", "MaxLength", Message)]);

        await text.All(static it => it is >= ' ' and <= '~').Should().BeTrue();
        await JsonNode.Parse(text)![0]!["message"]!.GetValue<string>().Should().BeEqualTo(Message);
        await JsonNode.Parse(text)![0]!["path"]!.GetValue<string>().Should().BeEqualTo("Größe");
    }

    private sealed class Pad(string name)
    {
        public override string ToString() => "pad " + name;
    }
}

using System.Text.Json.Serialization;

namespace Sample.Classic.Restful;

public class WeatherForecast
{
    public DateTime Date { get; set; }

    public int TemperatureC { get; set; }

    public int TemperatureF => 32 + (int)( TemperatureC / 0.5556 );

    public string? Summary { get; set; }
}

/// <summary>
///     The JSON of the hand-written controller. LaunchPad writes a context for the operations only, and an OpenAPI document that describes a type
///     no context knows answers 500.
/// </summary>
[JsonSerializable(typeof(IEnumerable<WeatherForecast>))]
internal sealed partial class WeatherForecastJsonContext : JsonSerializerContext;

using NodaTime;
using NodaTime.Text;

namespace Rocket.Surgery.LaunchPad.NodaTime.StrawberryShake;

/// <summary>
/// General purpose LocalTime Serializer
/// </summary>
public sealed class LocalTimeSerializer : NodaTimeStringScalarSerializer<LocalTime>
{
    /// <summary>
    /// Create a new LocalTimeSerializer
    /// </summary>
    public LocalTimeSerializer() : base(LocalTimePattern.CreateWithInvariantCulture("HH':'mm':'ss;FFFFFFFFF"), "LocalTime")
    {
    }
}

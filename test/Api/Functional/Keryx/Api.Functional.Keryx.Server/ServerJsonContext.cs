using System.Text.Json.Serialization;
using Api.Functional.Keryx.Contracts;

namespace Api.Functional.Keryx.Server;

/// <summary>The JSON metadata of the bodies and responses the generated Minimal API endpoints read and write (LPAD1030).</summary>
[JsonSerializable(typeof(RocketModel))]
[JsonSerializable(typeof(CreateRocket.Request), TypeInfoPropertyName = "CreateRocketRequest")]
[JsonSerializable(typeof(CreateRocket.Response), TypeInfoPropertyName = "CreateRocketResponse")]
[JsonSerializable(typeof(EditRocket.Request), TypeInfoPropertyName = "EditRocketRequest")]
[JsonSerializable(typeof(LaunchRocket.Request), TypeInfoPropertyName = "LaunchRocketRequest")]
[JsonSerializable(typeof(ScheduleLaunch.Request), TypeInfoPropertyName = "ScheduleLaunchRequest")]
[JsonSerializable(typeof(TaggedRocket))]
[JsonSerializable(typeof(RenameRocket.Request), TypeInfoPropertyName = "RenameRocketRequest")]
#pragma warning disable CS0618 // ScrubLaunch is deprecated, and exposed as a deprecated operation
[JsonSerializable(typeof(ScrubLaunch.Request), TypeInfoPropertyName = "ScrubLaunchRequest")]
#pragma warning restore CS0618
[JsonSerializable(typeof(Countdown))]
[JsonSerializable(typeof(StartCountdown.Request), TypeInfoPropertyName = "StartCountdownRequest")]
[JsonSerializable(typeof(StartCountdown.Response), TypeInfoPropertyName = "StartCountdownResponse")]
internal sealed partial class ServerJsonContext : JsonSerializerContext;

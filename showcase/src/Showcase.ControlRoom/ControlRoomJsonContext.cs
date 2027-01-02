using System.Text.Json;
using System.Text.Json.Serialization;

using Showcase.ControlRoom.Events;
using Showcase.ControlRoom.Received;

namespace Showcase.ControlRoom;

/// <summary>
///     The JSON of the control room's events: LaunchPad never serializes through reflection, so each event the application sends, pushes or
///     receives is declared here.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
// The events the control room sends over Service Bus
[JsonSerializable(typeof(RocketLaunched))]
[JsonSerializable(typeof(RocketLost))]
[JsonSerializable(typeof(BoosterReturned))]
[JsonSerializable(typeof(BoosterLost))]
[JsonSerializable(typeof(PayloadDeployed))]
// What it pushes to whoever watches
[JsonSerializable(typeof(RocketPosition))]
[JsonSerializable(typeof(FlightChanged))]
// The events it receives: the records its build writes from the documents of the factory and the launch site
[JsonSerializable(typeof(BoosterCompleted))]
[JsonSerializable(typeof(PayloadCompleted))]
[JsonSerializable(typeof(LaunchPlanned))]
[JsonSerializable(typeof(LaunchCancelled))]
[JsonSerializable(typeof(BoosterReady))]
internal sealed partial class ControlRoomJsonContext : JsonSerializerContext;

using System.Text.Json.Serialization;

namespace Sample.LaunchControl;

/// <summary>
///     The requests and responses declared in this project. The events come from a library, so the build writes a context for them.
/// </summary>
[JsonSerializable(typeof(CreateLaunch.Request), TypeInfoPropertyName = "CreateLaunchRequest")]
[JsonSerializable(typeof(CreateLaunch.Response), TypeInfoPropertyName = "CreateLaunchResponse")]
internal sealed partial class LaunchControlJsonContext : JsonSerializerContext;

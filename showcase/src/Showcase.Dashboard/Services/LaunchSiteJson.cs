using System.Text.Json;
using System.Text.Json.Serialization;

using Refit;

using Showcase.Dashboard.LaunchSite;

using ProblemDetails = Showcase.Dashboard.LaunchSite.ProblemDetails;

namespace Showcase.Dashboard.Services;

/// <summary>
///     The JSON of <see cref="ILaunchSiteClient" />: Refit reads and writes the models Refitter generates through this context, as LaunchPad
///     never serializes JSON through reflection.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(GetInventoryResponse))]
[JsonSerializable(typeof(OffsetPageOfBoosterModel))]
[JsonSerializable(typeof(OffsetPageOfPayloadModel))]
[JsonSerializable(typeof(OffsetPageOfLaunchModel))]
[JsonSerializable(typeof(LaunchModel))]
[JsonSerializable(typeof(PlanLaunchRequest))]
[JsonSerializable(typeof(PlanLaunchResponse))]
[JsonSerializable(typeof(ChangeLaunchRequest))]
[JsonSerializable(typeof(CancelLaunchRequest))]
[JsonSerializable(typeof(ProblemDetails))]
[JsonSerializable(typeof(UnprocessableEntityProblem))]
internal sealed partial class LaunchSiteJson : JsonSerializerContext
{
    /// <summary>The settings the generated registration takes from the container.</summary>
    /// <remarks>Created when first read: <see cref="Default" /> is initialized in the generated part, after a field initializer of this one may run.</remarks>
    public static RefitSettings Settings => field ??= new(new SystemTextJsonContentSerializer(Default.Options));
}

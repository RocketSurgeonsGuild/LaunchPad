using Rocket.Surgery.LaunchPad.Api;

using Sample.Core.Operations.LaunchRecords;

namespace Sample.Minimal;

/// <summary>The launch record operations, mapped by the generator to /v1/launch-records with app.MapLaunchRecordsEndpoints().</summary>
/// <remarks>Private: the operations of the application's own front end, described by the private-v1 document.</remarks>
[OperationHost(RoutePrefix = "", Version = "1.0")]
[Operation<ListLaunchRecords.Request>(Audience = ApiAudience.Private)]
[Operation<GetLaunchRecord.Request>(Audience = ApiAudience.Private)]
[Operation<CreateLaunchRecord.Request>(Audience = ApiAudience.Private)]
[Operation<EditLaunchRecord.Request>(Audience = ApiAudience.Private)]
[Operation<EditLaunchRecord.PatchRequest>(Audience = ApiAudience.Private)]
[Operation<DeleteLaunchRecord.Request>(Audience = ApiAudience.Private)]
internal static partial class LaunchRecordsEndpoints;

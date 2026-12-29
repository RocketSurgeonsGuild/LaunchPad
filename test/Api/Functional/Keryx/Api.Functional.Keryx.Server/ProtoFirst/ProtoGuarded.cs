using Api.Functional.Keryx.Contracts;
using Rocket.Surgery.LaunchPad.Api;

namespace Api.Functional.Keryx.Server.ProtoFirst;

// The settings of GuardedRocketsService on the services of proto_first.proto, which has one service for the rockets and one for the launches.
[Operation<GetRocket.Request>(AllowAnonymous = true)]
[Operation<ListRockets.Request>(Policy = ["crew", "night"])]
[Operation<CreateRocket.Request>(Roles = ["pilot", "engineer"])]
[Operation<EditRocket.Request>(Policy = ["crew"], Roles = ["pilot"], AuthenticationSchemes = ["Badge"])]
[Operation<DeleteRocket.Request>(AuthenticationSchemes = ["Badge"])]
public partial class ProtoGuardedRocketsService : Rockets.RocketsBase;

[Operation<LaunchRocket.Request>(Policy = ["crew"])]
[Operation<ListLaunches.Request>(Policy = ["crew"])]
public partial class ProtoGuardedLaunchesService : Launches.LaunchesBase;

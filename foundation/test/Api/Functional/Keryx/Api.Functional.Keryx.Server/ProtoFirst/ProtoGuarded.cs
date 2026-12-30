using Api.Functional.Keryx.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Identity.Web.Resource;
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

// As RestrictedRocketsService.
[Host(GuardedApp.RestrictedHost)]
[Authorize]
[RequiredScope("launch")]
[RequestSizeLimit(1_000_000)]
[Operation<CreateRocket.Request>]
public partial class ProtoRestrictedRocketsService : Rockets.RocketsBase;

// As LimitedRocketsService and UnlimitedRocketsService.
[EnableCors(LimitedApp.Partners)]
[EnableRateLimiting(LimitedApp.Once)]
[Operation<CreateRocket.Request>]
public partial class ProtoLimitedRocketsService : Rockets.RocketsBase;

[DisableCors]
[DisableRateLimiting]
[Operation<CreateRocket.Request>]
public partial class ProtoUnlimitedRocketsService : Rockets.RocketsBase;

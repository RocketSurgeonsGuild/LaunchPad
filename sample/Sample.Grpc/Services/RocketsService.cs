using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Keryx;
using Riok.Mapperly.Abstractions;
using Rocket.Surgery.LaunchPad.Authorization.AspNetCore;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core.Operations.Rockets;
using NodaTimeMapper = Sample.Core.Models.NodaTimeMapper;

namespace Sample.Grpc.Services;

// [RequireAccessOf<T>] asks the access rules of the request before the message is read, as the generated services do. Without it the mediator
// would refuse the request all the same.
[Mapper]
[UseStaticMapper(typeof(NodaTimeMapper))]
[UseStaticMapper(typeof(WellKnownGrpcTypesMapper))]
public partial class RocketsService : Rockets.RocketsBase
{
    private static IMediator Mediator(ServerCallContext context) => context.GetHttpContext().RequestServices.GetRequiredService<IMediator>();

    [MapProperty(nameof(CreateRocketRequest.IdempotencyKey), nameof(CreateRocketRequest.IdempotencyKey), Use = nameof(@WellKnownGrpcTypesMapper.MapIdempotencyKey))]
    public static partial CreateRocket.Request Map(CreateRocketRequest request);
    public static partial CreateRocketResponse Map(CreateRocket.Response request);
    public static partial GetRocket.Request Map(GetRocketRequest request);
    [MapProperty(nameof(UpdateRocketRequest.IfMatch), nameof(UpdateRocketRequest.IfMatch), Use = nameof(@WellKnownGrpcTypesMapper.ParseEntityTag))]
    public static partial EditRocket.Request Map(UpdateRocketRequest request);
    public static partial ListRockets.Request Map(ListRocketsRequest request);
    [MapProperty(nameof(DeleteRocketRequest.IfMatch), nameof(DeleteRocketRequest.IfMatch), Use = nameof(@WellKnownGrpcTypesMapper.ParseEntityTag))]
    public static partial DeleteRocket.Request Map(DeleteRocketRequest request);
    public static partial RocketModel Map(Core.Models.RocketModel request);

    [RequireAccessOf<CreateRocket.Request>]
    public override async Task<CreateRocketResponse> CreateRocket(CreateRocketRequest request, ServerCallContext context) => Map(( await Mediator(context).Send(Map(request), context.CancellationToken) ).Value.ValueOrStatus<CreateRocket.Response>());

    [RequireAccessOf<EditRocket.Request>]
    public override async Task<RocketModel> EditRocket(UpdateRocketRequest request, ServerCallContext context) => Map(( await Mediator(context).Send(Map(request), context.CancellationToken) ).Value.ValueOrStatus<Core.Models.RocketModel>());

    [RequireAccessOf<DeleteRocket.Request>]
    public override async Task<Empty> DeleteRocket(DeleteRocketRequest request, ServerCallContext context)
    {
        ( await Mediator(context).Send(Map(request), context.CancellationToken) ).Value.ValueOrStatus<NoContent>();
        return new();
    }

    [RequireAccessOf<GetRocket.Request>]
    public override async Task<RocketModel> GetRockets(GetRocketRequest request, ServerCallContext context) => Map(( await Mediator(context).Send(Map(request), context.CancellationToken) ).Value.ValueOrStatus<Core.Models.RocketModel>());

    [RequireAccessOf<ListRockets.Request>]
    public override async Task<ListRocketsResponse> ListRockets(ListRocketsRequest request, ServerCallContext context) =>
        ( await Mediator(context).Send(Map(request), context.CancellationToken) ).Value.ValueOrStatus<OffsetPage<Core.Models.RocketModel>>().ToMessage<ListRocketsResponse, Core.Models.RocketModel, RocketModel>(Map);
}

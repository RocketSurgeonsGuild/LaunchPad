using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Keryx;
using Riok.Mapperly.Abstractions;
using Rocket.Surgery.LaunchPad.Authorization.AspNetCore;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core.Operations.LaunchRecords;
using NodaTimeMapper = Sample.Core.Models.NodaTimeMapper;

namespace Sample.Grpc.Services;

// [RequireAccessOf<T>] asks the access rules of the request before the message is read, as the generated services do. Without it the mediator
// would refuse the request all the same.
[Mapper]
[UseStaticMapper(typeof(NodaTimeMapper))]
[UseStaticMapper(typeof(WellKnownGrpcTypesMapper))]
public partial class LaunchRecordsService : LaunchRecords.LaunchRecordsBase
{
    private static IMediator Mediator(ServerCallContext context) => context.GetHttpContext().RequestServices.GetRequiredService<IMediator>();

    [MapProperty(nameof(CreateLaunchRecordRequest.IdempotencyKey), nameof(CreateLaunchRecordRequest.IdempotencyKey), Use = nameof(@WellKnownGrpcTypesMapper.MapIdempotencyKey))]
    public static partial CreateLaunchRecord.Request Map(CreateLaunchRecordRequest request);
    public static partial CreateLaunchRecordResponse Map(CreateLaunchRecord.Response request);
    public static partial GetLaunchRecord.Request Map(GetLaunchRecordRequest request);
    [MapProperty(nameof(UpdateLaunchRecordRequest.IfMatch), nameof(UpdateLaunchRecordRequest.IfMatch), Use = nameof(@WellKnownGrpcTypesMapper.ParseEntityTag))]
    public static partial EditLaunchRecord.Request Map(UpdateLaunchRecordRequest request);
    public static partial ListLaunchRecords.Request Map(ListLaunchRecordsRequest request);
    [MapProperty(nameof(DeleteLaunchRecordRequest.IfMatch), nameof(DeleteLaunchRecordRequest.IfMatch), Use = nameof(@WellKnownGrpcTypesMapper.ParseEntityTag))]
    public static partial DeleteLaunchRecord.Request Map(DeleteLaunchRecordRequest request);
    public static partial LaunchRecordModel Map(Core.Models.LaunchRecordModel request);

    [RequireAccessOf<CreateLaunchRecord.Request>]
    public override async Task<CreateLaunchRecordResponse> CreateLaunchRecord(CreateLaunchRecordRequest request, ServerCallContext context) =>
        Map(( await Mediator(context).Send(Map(request), context.CancellationToken) ).Value.ValueOrStatus<CreateLaunchRecord.Response>());

    [RequireAccessOf<EditLaunchRecord.Request>]
    public override async Task<LaunchRecordModel> EditLaunchRecord(UpdateLaunchRecordRequest request, ServerCallContext context) => Map(( await Mediator(context).Send(Map(request), context.CancellationToken) ).Value.ValueOrStatus<Core.Models.LaunchRecordModel>());

    [RequireAccessOf<DeleteLaunchRecord.Request>]
    public override async Task<Empty> DeleteLaunchRecord(DeleteLaunchRecordRequest request, ServerCallContext context)
    {
        ( await Mediator(context).Send(Map(request), context.CancellationToken) ).Value.ValueOrStatus<NoContent>();
        return new();
    }

    [RequireAccessOf<GetLaunchRecord.Request>]
    public override async Task<LaunchRecordModel> GetLaunchRecords(GetLaunchRecordRequest request, ServerCallContext context) => Map(( await Mediator(context).Send(Map(request), context.CancellationToken) ).Value.ValueOrStatus<Core.Models.LaunchRecordModel>());

    [RequireAccessOf<ListLaunchRecords.Request>]
    public override async Task<ListLaunchRecordsResponse> ListLaunchRecords(ListLaunchRecordsRequest request, ServerCallContext context) =>
        ( await Mediator(context).Send(Map(request), context.CancellationToken) )
       .Value.ValueOrStatus<OffsetPage<Core.Models.LaunchRecordModel>>()
       .ToMessage<ListLaunchRecordsResponse, Core.Models.LaunchRecordModel, LaunchRecordModel>(Map);
}

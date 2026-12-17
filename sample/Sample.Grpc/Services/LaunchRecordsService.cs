using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Keryx;
using Riok.Mapperly.Abstractions;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core.Operations.LaunchRecords;
using NodaTimeMapper = Sample.Core.Models.NodaTimeMapper;

namespace Sample.Grpc.Services;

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

    public override async Task<CreateLaunchRecordResponse> CreateLaunchRecord(CreateLaunchRecordRequest request, ServerCallContext context) =>
        Map(( await Mediator(context).Send(Map(request), context.CancellationToken) ).Value.ValueOrStatus<CreateLaunchRecord.Response>());

    public override async Task<LaunchRecordModel> EditLaunchRecord(UpdateLaunchRecordRequest request, ServerCallContext context) => Map(( await Mediator(context).Send(Map(request), context.CancellationToken) ).Value.ValueOrStatus<Core.Models.LaunchRecordModel>());

    public override async Task<Empty> DeleteLaunchRecord(DeleteLaunchRecordRequest request, ServerCallContext context)
    {
        ( await Mediator(context).Send(Map(request), context.CancellationToken) ).Value.ValueOrStatus<NoContent>();
        return new();
    }

    public override async Task<LaunchRecordModel> GetLaunchRecords(GetLaunchRecordRequest request, ServerCallContext context) => Map(( await Mediator(context).Send(Map(request), context.CancellationToken) ).Value.ValueOrStatus<Core.Models.LaunchRecordModel>());

    public override async Task<ListLaunchRecordsResponse> ListLaunchRecords(ListLaunchRecordsRequest request, ServerCallContext context) =>
        ( await Mediator(context).Send(Map(request), context.CancellationToken) )
       .Value.ValueOrStatus<OffsetPage<Core.Models.LaunchRecordModel>>()
       .ToMessage<ListLaunchRecordsResponse, Core.Models.LaunchRecordModel, LaunchRecordModel>(Map);
}

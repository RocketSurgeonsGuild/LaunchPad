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

    public static partial CreateLaunchRecord.Request Map(CreateLaunchRecordRequest request);
    public static partial CreateLaunchRecordResponse Map(CreateLaunchRecord.Response request);
    public static partial GetLaunchRecord.Request Map(GetLaunchRecordRequest request);
    public static partial EditLaunchRecord.Request Map(UpdateLaunchRecordRequest request);
    public static partial ListLaunchRecords.Request Map(ListLaunchRecordsRequest request);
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
        Map(( await Mediator(context).Send(Map(request), context.CancellationToken) ).Value.ValueOrStatus<OffsetPage<Core.Models.LaunchRecordModel>>());

    // The page message: its repeated field has no setter, so the items are added to it.
    private static ListLaunchRecordsResponse Map(OffsetPage<Core.Models.LaunchRecordModel> page) =>
        new() { Items = { page.Items.Select(Map) }, Page = page.Page, PageSize = page.PageSize, TotalCount = page.TotalCount };
}

using Api.Functional.Keryx.Contracts;
using Rocket.Surgery.LaunchPad.Api;
using ZeroAlloc.Mapping;

namespace Api.Functional.Keryx.Server.ProtoFirst;

// As SeatsService, without the request that has required members, which ZeroAlloc.Mapping doesn't set. The messages of proto_first.proto have every member of the requests, those the server fills too.
[Operation<BookSeat.Request>]
[Operation<ChangeSeat.Request>]
[Operation<FindSeat.Request>]
public partial class ProtoSeatsService : Seats.SeatsBase;

[Map<LaunchSiteMessage, LaunchSite>]
[Map<BookSeatRequest, BookSeat.Request>]
[Map<ChangeSeatRequest, ChangeSeat.Request>]
[Map<FindSeatRequest, FindSeat.Request>]
[Map<SeatRead, SeatReply>]
public static partial class ProtoSeatMappings
{
    public static partial void Map(ChangeSeatRequest src, ChangeSeat.Request existingDst);

    public static partial void Map(SeatRead src, SeatReply existingDst);
}

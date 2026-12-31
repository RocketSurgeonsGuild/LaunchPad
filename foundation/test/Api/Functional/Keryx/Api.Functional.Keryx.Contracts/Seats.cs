using System.Runtime.Serialization;
using Keryx;
using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Foundation;
namespace Api.Functional.Keryx.Contracts;

// Requests with members the server fills, whatever a call carries: [ApiIgnore] members have their default and [ApiService] ones are the
// application's. Each operation answers with the members its handler has. Served only by the Seats* hosts.

/// <summary>Where the rockets start: a service that could be sent, as any other type of a contract.</summary>
[DataContract]
public sealed record LaunchSite([property: DataMember(Order = 1)] string Name)
{
    // protobuf-net makes a member of a message with it.
    public LaunchSite()
        : this("") { }
}

[DataContract]
public sealed record SeatRead([property: DataMember(Order = 1)] string Values)
{
    public static SeatRead Of(string name, string? cabin, int bags, bool isCrew, LaunchSite? site) => new($"{name} {cabin ?? "none"} {bags} {isCrew} {site?.Name ?? "none"}");
}

// A record class: a parameter with a default, one without, a service, and an initializer that uses it.
public static partial class BookSeat
{
    [DataContract]
    public sealed record Request(
        [property: DataMember(Order = 1)] string Name,
        [property: DataMember(Order = 4), ApiIgnore] bool IsCrew,
        [property: DataMember(Order = 5), ApiService] LaunchSite Site,
        [property: DataMember(Order = 2), ApiIgnore] string Cabin = "economy"
    ) : IRequest<SeatRead>
    {
        // The site is null while the body of a call is read.
        [DataMember(Order = 3), ApiIgnore] public int Bags { get; init; } = Site?.Name is "Florida" ? 1 : 0;
    }

    public sealed partial class Handler
    {
        private ValueTask<SeatRead> Handle(Request request, CancellationToken cancellationToken) => new(SeatRead.Of(request.Name, request.Cabin, request.Bags, request.IsCrew, request.Site));
    }
}

// A class, with a member of its base class.
[DataContract]
public abstract class SeatChange
{
    [DataMember(Order = 2), ApiIgnore] public string Cabin { get; set; } = "economy";
}

public static partial class ChangeSeat
{
    [DataContract]
    public sealed class Request : SeatChange, IRequest<SeatRead>
    {
        [DataMember(Order = 1)] public string Name { get; set; } = "";
        [DataMember(Order = 3), ApiIgnore] public int Bags { get; set; } = 1;
        [DataMember(Order = 4), ApiIgnore] public bool IsCrew { get; set; }
        [DataMember(Order = 5), ApiService] public LaunchSite? Site { get; set; }
    }

    public sealed partial class Handler
    {
        private ValueTask<SeatRead> Handle(Request request, CancellationToken cancellationToken) => new(SeatRead.Of(request.Name, request.Cabin, request.Bags, request.IsCrew, request.Site));
    }
}

// A struct, which GET and DELETE operations have too.
public static partial class FindSeat
{
    [DataContract]
    public readonly record struct Request([property: DataMember(Order = 1)] string Name, [property: DataMember(Order = 2), ApiIgnore] string Cabin = "economy") : IRequest<SeatRead>
    {
        [DataMember(Order = 3), ApiIgnore] public int Bags { get; init; } = 1;
        [DataMember(Order = 4), ApiIgnore] public bool IsCrew { get; init; }
        [DataMember(Order = 5), ApiService] public LaunchSite Site { get; init; } = null!;
    }

    public sealed partial class Handler
    {
        private ValueTask<SeatRead> Handle(Request request, CancellationToken cancellationToken) => new(SeatRead.Of(request.Name, request.Cabin, request.Bags, request.IsCrew, request.Site));
    }
}

// Members that are required, of the caller and of the server, whose default a constructor sets.
public static partial class CancelSeat
{
    [DataContract]
    public sealed record Request : IRequest<SeatRead>
    {
        [SetsRequiredMembers]
        public Request() => (Name, IsCrew) = ("", false);

        [DataMember(Order = 1)] public required string Name { get; init; }
        [DataMember(Order = 2), ApiIgnore] public string Cabin { get; init; } = "economy";
        [DataMember(Order = 3), ApiIgnore] public int Bags { get; init; } = 1;
        [DataMember(Order = 4), ApiIgnore] public required bool IsCrew { get; init; }
        [DataMember(Order = 5), ApiService] public LaunchSite Site { get; init; } = null!;
    }

    public sealed partial class Handler
    {
        private ValueTask<SeatRead> Handle(Request request, CancellationToken cancellationToken) => new(SeatRead.Of(request.Name, request.Cabin, request.Bags, request.IsCrew, request.Site));
    }
}

// A patch of BookSeat: a member that BookSeat keeps from its caller is kept from the caller of the patch, and has what GetRequest loads.
public static partial class PatchSeat
{
    [DataContract]
    public sealed partial record Request([property: DataMember(Order = 1)] string Name) : IRequest<SeatRead>, IPropertyTracking<BookSeat.Request>;

    public sealed partial class Handler(ISender sender)
    {
        private ValueTask<SeatRead> Handle(Request request, CancellationToken cancellationToken) => HandlePatch(request, cancellationToken);

        private partial ValueTask<BookSeat.Request> GetRequest(Request request, CancellationToken cancellationToken) =>
            new(new BookSeat.Request(request.Name, false, new("stored"), "first") { Bags = 2 });
    }
}

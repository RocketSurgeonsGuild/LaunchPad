using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using System.Text.Json;
using System.Text.Json.Serialization;

using Keryx;

using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using Validation.Transports.Tests.Protos;

using ZeroAlloc.Mapping;

namespace Validation.Transports.Tests;

/// <summary>The rules of the requests every transport serves: two errors on one member, and a warning on another.</summary>
[Validate]
public interface ICargo
{
    [MinLength(3)]
    // Takes twice as long for each letter of a name it doesn't match.
    [Matches("^[A-Z]([a-z]+)*$")]
    string Name { get; }

    [LessThanOrEqualTo(7, Severity = ValidationSeverity.Warning)]
    int Crew { get; }
}

public readonly union CargoResult(Craft, NotFound, Conflict, Invalid, UnprocessableEntity, CargoRejected);

/// <summary>An application's own case for a request that is not valid, which may say nothing of why.</summary>
[ApiError(422)]
[DataContract]
public sealed record CargoRejected([property: DataMember(Order = 1)] string Reason)
{
    private CargoRejected() : this("") { }

    public Dictionary<string, ValidationError[]>? Errors { get; init; }
}

/// <summary>Answers with the case of its response.</summary>
public static partial class LoadCargo
{
    [DataContract]
    public sealed record Request([property: DataMember(Order = 1)] string Name, [property: DataMember(Order = 2)] int Crew) : IRequest<CargoResult>, ICargo
    {
        private Request() : this("", 0) { }
    }

    private static CargoResult Handle(Request request, Handled handled) => handled.Craft(request.Name);
}

/// <summary>Streams, so a failure is thrown.</summary>
public static partial class TrackCargo
{
    [DataContract]
    public sealed record Request([property: DataMember(Order = 1)] string Name, [property: DataMember(Order = 2)] int Crew) : IStreamRequest<Craft>, ICargo
    {
        private Request() : this("", 0) { }
    }

    private static async IAsyncEnumerable<Craft> Handle(Request request, Handled handled, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.Yield();
        yield return handled.Craft(request.Name);
    }
}

/// <summary>Has no response, so a failure is thrown.</summary>
public static partial class DropCargo
{
    [DataContract]
    public sealed record Request([property: DataMember(Order = 1)] string Name, [property: DataMember(Order = 2)] int Crew) : IRequest, ICargo
    {
        private Request() : this("", 0) { }
    }

    private static void Handle(Request request, Handled handled) => handled.Craft(request.Name);
}

/// <summary>What only the handler can find out, which it answers itself: once for each key.</summary>
public static partial class BookCargo
{
    [DataContract]
    public sealed record Request([property: DataMember(Order = 1)] string Name, [property: DataMember(Order = 2)] IdempotencyKey? IdempotencyKey) : IRequest<CargoResult>, IIdempotent
    {
        private Request() : this("", null) { }
    }

    private static CargoResult Handle(Request request, Handled handled)
    {
        handled.Craft(request.Name);
        return request.Name switch
        {
            "missing" => new NotFound("There is no such cargo"),
            "booked" => new Conflict("Somebody was first"),
            "malformed" => new Invalid("Not a cargo") { Errors = Error("Unknown", "There is no such cargo") },
            "heavy" => new CargoRejected("Too heavy") { Errors = Error("Heavy", "The cargo is too heavy") },
            "odd" => new CargoRejected("Odd"),
            _ => new UnprocessableEntity("Not this cargo") { Errors = Error("Taken", "The cargo is booked") },
        };
    }

    private static Dictionary<string, ValidationError[]> Error(string code, string message) => new() { ["Name"] = [new(code, message)] };
}

[OperationHost(Group = "minimal-cargo")]
[Operation<LoadCargo.Request>(Route = "load", Verb = "POST")]
[Operation<TrackCargo.Request>(Route = "track", Verb = "POST")]
[Operation<DropCargo.Request>(Route = "drop", Verb = "POST")]
public static partial class CargoEndpoints;

[OperationHost(Group = "controller-cargo")]
[Operation<LoadCargo.Request>(Route = "load", Verb = "POST", Name = "LoadCargoAction")]
[Operation<TrackCargo.Request>(Route = "track", Verb = "POST", Name = "TrackCargoAction")]
[Operation<DropCargo.Request>(Route = "drop", Verb = "POST", Name = "DropCargoAction")]
public partial class CargoController;

[Operation<LoadCargo.Request>]
[Operation<BookCargo.Request>]
[Operation<TrackCargo.Request>]
[Operation<DropCargo.Request>]
public partial class CargoService;

[Operation<LoadCargo.Request>]
[Operation<BookCargo.Request>]
[Operation<TrackCargo.Request>]
[Operation<DropCargo.Request>]
public partial class ProtoCargoService : Cargo.CargoBase;

[Map<LoadCargoRequest, LoadCargo.Request>]
[Map<BookCargoRequest, BookCargo.Request>]
[Map<TrackCargoRequest, TrackCargo.Request>]
[Map<DropCargoRequest, DropCargo.Request>]
[Map<Craft, CraftReply>]
public static partial class CargoMappings
{
    public static partial void Map(Craft src, CraftReply existingDst);
}

[OperationHost]
[Operation<LoadCargo.Request>]
[Operation<BookCargo.Request>]
[Operation<DropCargo.Request>]
public sealed partial class CargoMutations;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(LoadCargo.Request), TypeInfoPropertyName = "LoadCargoRequest")]
[JsonSerializable(typeof(TrackCargo.Request), TypeInfoPropertyName = "TrackCargoRequest")]
[JsonSerializable(typeof(DropCargo.Request), TypeInfoPropertyName = "DropCargoRequest")]
[JsonSerializable(typeof(BookCargo.Request), TypeInfoPropertyName = "BookCargoRequest")]
[JsonSerializable(typeof(CargoRejected))]
internal sealed partial class CargoJsonContext : JsonSerializerContext;

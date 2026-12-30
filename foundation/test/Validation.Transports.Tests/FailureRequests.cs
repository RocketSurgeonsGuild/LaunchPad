using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

using Keryx;

using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Validation.Transports.Tests;

/// <summary>What is wrong with a stage has the path of the stage.</summary>
[Validate]
public sealed record FlightStage([property: GreaterThan(0)] int Thrust);

/// <summary>The rules of the requests that differ in how they answer only: two on one member, one on each stage and one on the whole request.</summary>
[Validate]
public partial interface IFlight
{
    [NotEmpty]
    [MinLength(3)]
    [Matches("^[A-Z]")]
    string Name { get; }

    [ValidateNested]
    IReadOnlyList<FlightStage> Stages { get; }

    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<IFlight> v) =>
        v.Ensure(x => x).Must(static x => x.Stages.Count > 1).WithCode("TooFewStages").WithMessage("A flight needs two stages");
}

public readonly union FlightResult(Craft, Invalid, UnprocessableEntity);

/// <summary>Answers with the case of its response.</summary>
public static partial class PlanFlight
{
    public sealed record Request(string Name, IReadOnlyList<FlightStage> Stages) : IRequest<FlightResult>, IFlight;

    private static FlightResult Handle(Request request, Handled handled) => handled.Craft(request.Name);
}

/// <summary>Streams, so a failure is thrown.</summary>
public static partial class TrackFlight
{
    public sealed record Request(string Name, IReadOnlyList<FlightStage> Stages) : IStreamRequest<Craft>, IFlight;

    private static async IAsyncEnumerable<Craft> Handle(Request request, Handled handled, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.Yield();
        yield return handled.Craft(request.Name);
    }
}

/// <summary>Has no response, so a failure is thrown.</summary>
public static partial class AbortFlight
{
    public sealed record Request(string Name, IReadOnlyList<FlightStage> Stages) : IRequest, IFlight;

    private static void Handle(Request request, Handled handled) => handled.Craft(request.Name);
}

/// <summary>What only the handler can find out, which it answers itself.</summary>
public static partial class BookFlight
{
    public sealed record Request(string Name, bool Malformed) : IRequest<FlightResult>;

    private static FlightResult Handle(Request request) =>
        request.Malformed
            ? new Invalid("Not a flight") { Errors = new Dictionary<string, ValidationError[]> { ["Name"] = [new("Unknown", "There is no such flight")] } }
            : new UnprocessableEntity("Not this flight") { Errors = new Dictionary<string, ValidationError[]> { ["Name"] = [new("Taken", "The flight is booked")] } };
}

[OperationHost(Group = "minimal-flights")]
[Operation<PlanFlight.Request>(Route = "plan", Verb = "POST")]
[Operation<TrackFlight.Request>(Route = "track", Verb = "POST")]
[Operation<AbortFlight.Request>(Route = "abort", Verb = "POST")]
[Operation<BookFlight.Request>(Route = "book", Verb = "POST")]
public static partial class FlightsEndpoints;

[OperationHost(Group = "controller-flights")]
[Operation<PlanFlight.Request>(Route = "plan", Verb = "POST", Name = "PlanFlightAction")]
[Operation<TrackFlight.Request>(Route = "track", Verb = "POST", Name = "TrackFlightAction")]
[Operation<AbortFlight.Request>(Route = "abort", Verb = "POST", Name = "AbortFlightAction")]
[Operation<BookFlight.Request>(Route = "book", Verb = "POST", Name = "BookFlightAction")]
public partial class FlightsController;

[OperationHost]
[Operation<BookFlight.Request>]
[Operation<PlanFlight.Request>]
public sealed partial class FlightsMutations;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(PlanFlight.Request), TypeInfoPropertyName = "PlanFlightRequest")]
[JsonSerializable(typeof(TrackFlight.Request), TypeInfoPropertyName = "TrackFlightRequest")]
[JsonSerializable(typeof(IAsyncEnumerable<Craft>))]
[JsonSerializable(typeof(AbortFlight.Request), TypeInfoPropertyName = "AbortFlightRequest")]
[JsonSerializable(typeof(BookFlight.Request), TypeInfoPropertyName = "BookFlightRequest")]
internal sealed partial class FlightsJsonContext : JsonSerializerContext;

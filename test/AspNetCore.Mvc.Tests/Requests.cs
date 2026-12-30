using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

using Keryx;

using Microsoft.AspNetCore.Mvc;

using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace AspNetCore.Mvc.Tests;

public sealed record Craft(string Name);

public readonly union CraftResult(Craft, NotFound, UnprocessableEntity);

/// <summary>What an engine of the craft has to be: a value within the body with rules of its own.</summary>
[Validate]
public sealed record Engine([property: Required, StringLength(10)] string Model);

/// <summary>Everything a server reads: a route value, a header, an entity tag it needs and a body, with rules of both kinds.</summary>
public static partial class EditCraft
{
    [Validate]
    public sealed record Request(
        int Id,
        [property: FromHeader(Name = "X-Pad")] int Pad,
        [property: IfMatch] int Version,
        [property: Required, StringLength(10)] string Name,
        [property: GreaterThan(0)] int Crew,
        [property: ValidateNested] Engine? Engine
    ) : IRequest<CraftResult>;

    private static CraftResult Handle(Request request, Handled handled) => handled.Craft(request.Name);
}

/// <summary>The rule is in a function, and no member is one MVC knows a rule of but the one that can't be null.</summary>
public static partial class AddCraft
{
    public sealed record Request(string Name) : IRequest<CraftResult>;

    private static void Validate(IValidationBuilder<Request> v) => v.Ensure(x => x.Name).NotEmpty();

    private static CraftResult Handle(Request request, Handled handled) => handled.Craft(request.Name);
}

/// <summary>A value type, whose default MVC makes when it can't read one.</summary>
public static partial class MoveCraft
{
    [Validate]
    public readonly record struct Request([property: Range(1, 9)] int Pad) : IRequest<CraftResult>;

    private static CraftResult Handle(Request request, Handled handled) => handled.Craft("moved");
}

/// <summary>Read from the route and the query string alone.</summary>
public static partial class FindCraft
{
    [Validate]
    public sealed record Request(int Id, [property: InclusiveBetween(1, 5)] int Count) : IRequest<CraftResult>;

    private static CraftResult Handle(Request request, Handled handled) => handled.Craft("found");
}

/// <summary>Counts the handlers and actions that ran.</summary>
public sealed class Handled
{
    private int _count;
    public int Count => _count;

    public Craft Craft(string name)
    {
        Interlocked.Increment(ref _count);
        return new(name);
    }
}

[OperationHost(Group = "crafts")]
[Operation<AddCraft.Request>(Route = "", Verb = "POST")]
[Operation<EditCraft.Request>(Route = "{id}", Verb = "PUT")]
[Operation<MoveCraft.Request>(Route = "move", Verb = "POST")]
[Operation<FindCraft.Request>(Route = "{id}", Verb = "GET")]
public partial class CraftsController;

/// <summary>What a hand-written action takes.</summary>
public sealed record Pad([Required, StringLength(10)] string Name);

/// <summary>A controller the application writes itself.</summary>
[ApiController]
[Route("api/pads")]
public sealed class PadsController(Handled handled) : ControllerBase
{
    [HttpPost]
    public ActionResult<Craft> Post(Pad pad) => handled.Craft(pad.Name);
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Craft))]
[JsonSerializable(typeof(Pad))]
[JsonSerializable(typeof(AddCraft.Request), TypeInfoPropertyName = "AddCraftRequest")]
[JsonSerializable(typeof(MoveCraft.Request), TypeInfoPropertyName = "MoveCraftRequest")]
[JsonSerializable(typeof(EditCraft.Request), TypeInfoPropertyName = "EditCraftRequest")]
internal sealed partial class CraftsJsonContext : JsonSerializerContext;

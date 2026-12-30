using System.Runtime.Serialization;
using System.Text.Json;
using System.Text.Json.Serialization;

using Keryx;

using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using ValidationResult = Rocket.Surgery.LaunchPad.Validation.ValidationResult;

namespace Validation.Transports.Tests;

/// <summary>What a handler answers: no case for the failures of a request.</summary>
[DataContract]
public sealed record Craft([property: DataMember(Order = 1)] string Name)
{
    // protobuf-net makes it before it reads the members.
    private Craft() : this("") { }
}

/// <summary>A union, but none of its cases says that the request is not valid.</summary>
public readonly union CraftResult(Craft, NotFound);

/// <summary>The rules are attributes, none of which waits.</summary>
public static partial class RenameCraft
{
    [Validate]
    [DataContract]
    public sealed record Request([property: DataMember(Order = 1), NotEmpty] string Name) : IRequest<Craft>
    {
        private Request() : this("") { }
    }

    private static Craft Handle(Request request, Handled handled) => handled.Craft(request.Name);
}

/// <summary>The rule is in a function, and waits.</summary>
public static partial class FuelCraft
{
    [DataContract]
    public sealed record Request([property: DataMember(Order = 1)] string Name) : IRequest<CraftResult>
    {
        private Request() : this("") { }
    }

    private static void Validate(IValidationBuilder<Request> v) =>
        v.Ensure(x => x.Name)
         .MustAsync(
              static async (name, _) =>
              {
                  await Task.Yield();
                  return name.Length > 0;
              }
          )
         .WithCode("NotEmpty");

    private static CraftResult Handle(Request request, Handled handled) => handled.Craft(request.Name);
}

/// <summary>The rule is in a class.</summary>
public static partial class PaintCraft
{
    [DataContract]
    public sealed record Request([property: DataMember(Order = 1)] string Name) : IRequest<Craft>
    {
        private Request() : this("") { }
    }

    private static Craft Handle(Request request, Handled handled) => handled.Craft(request.Name);
}

public sealed partial class PaintCraftValidator : IValidatorDefinition<PaintCraft.Request>
{
    public void Validate(IValidationBuilder<PaintCraft.Request> v) => v.Ensure(x => x.Name).NotEmpty();
}

[Validate]
public interface IHasName
{
    [NotEmpty]
    string Name { get; }
}

/// <summary>The rule is that of an interface.</summary>
public static partial class ScrapCraft
{
    [DataContract]
    public sealed record Request([property: DataMember(Order = 1)] string Name) : IRequest<Craft>, IHasName
    {
        private Request() : this("") { }
    }

    private static Craft Handle(Request request, Handled handled) => handled.Craft(request.Name);
}

/// <summary>The rule is in a validator the application registers itself, which only the running application knows.</summary>
public static partial class WeighCraft
{
    public sealed record Request(string Name) : IRequest<Craft>;

    private static Craft Handle(Request request, Handled handled) => handled.Craft(request.Name);
}

public sealed class WeighCraftValidator : IValidator<WeighCraft.Request>
{
    public ValueTask<ValidationResult> ValidateAsync(WeighCraft.Request value, CancellationToken cancellationToken = default) =>
        ValueTask.FromResult(value.Name.Length > 0 ? ValidationResult.Valid : new([new("Name", "NotEmpty", "Name must not be empty")]));
}

/// <summary>Has a case for the failures, and may be null.</summary>
public readonly union CheckedCraft(Craft, UnprocessableEntity);

/// <summary>Declared in two parts, the first of which doesn't say that it is a request.</summary>
public static partial class CheckCraft
{
    [Validate]
    public sealed partial record Request([property: NotEmpty] string Name);

    public sealed partial record Request : IRequest<CheckedCraft?>;

    private static CheckedCraft? Handle(Request request, Handled handled) => handled.Craft(request.Name);
}

/// <summary>Counts the handlers that ran.</summary>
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

[OperationHost(Group = "minimal")]
[Operation<RenameCraft.Request>(Route = "rename", Verb = "POST")]
[Operation<FuelCraft.Request>(Route = "fuel", Verb = "POST")]
[Operation<PaintCraft.Request>(Route = "paint", Verb = "POST")]
[Operation<ScrapCraft.Request>(Route = "scrap", Verb = "POST")]
public static partial class CraftsEndpoints;

[OperationHost(Group = "controller")]
[Operation<RenameCraft.Request>(Route = "rename", Verb = "POST", Name = "RenameCraftAction")]
[Operation<FuelCraft.Request>(Route = "fuel", Verb = "POST", Name = "FuelCraftAction")]
[Operation<PaintCraft.Request>(Route = "paint", Verb = "POST", Name = "PaintCraftAction")]
[Operation<ScrapCraft.Request>(Route = "scrap", Verb = "POST", Name = "ScrapCraftAction")]
public partial class CraftsController;

[Operation<RenameCraft.Request>]
[Operation<FuelCraft.Request>]
[Operation<PaintCraft.Request>]
[Operation<ScrapCraft.Request>]
public partial class CraftsService;

[OperationHost]
[Operation<RenameCraft.Request>]
[Operation<FuelCraft.Request>]
[Operation<PaintCraft.Request>]
[Operation<ScrapCraft.Request>]
public sealed partial class CraftsMutations;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Craft))]
[JsonSerializable(typeof(RenameCraft.Request), TypeInfoPropertyName = "RenameCraftRequest")]
[JsonSerializable(typeof(FuelCraft.Request), TypeInfoPropertyName = "FuelCraftRequest")]
[JsonSerializable(typeof(PaintCraft.Request), TypeInfoPropertyName = "PaintCraftRequest")]
[JsonSerializable(typeof(ScrapCraft.Request), TypeInfoPropertyName = "ScrapCraftRequest")]
internal sealed partial class CraftsJsonContext : JsonSerializerContext;

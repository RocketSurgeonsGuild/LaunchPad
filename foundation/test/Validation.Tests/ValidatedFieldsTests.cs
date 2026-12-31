using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using Validation.Tests.Contracts;
using Validation.Tests.Types;

using ValidationResult = Rocket.Surgery.LaunchPad.Validation.ValidationResult;

namespace Validation.Tests;

[Validate]
public class Vessel
{
    [ValidateNested]
    public Crew Crew { get; set; } = new("Ada");
}

[Validate]
public sealed class Tanker : Vessel
{
    [NotEmpty]
    public string Load { get; set; } = "Oxygen";
}

/// <summary>Has only the rules it copies, the one for its crew among them.</summary>
[InheritFrom<Vessel>]
[Validate]
public sealed partial class Boat;

public sealed class Hull
{
    public int Plates { get; set; }
}

/// <summary>Written by hand: it knows the whole value only.</summary>
public sealed class HullValidator : IValidator<Hull>
{
    public ValueTask<ValidationResult> ValidateAsync(Hull value, CancellationToken cancellationToken = default) =>
        new(new ValidationResult([new("Plates", "Few", "Too few"), new("Bolts", "Few", "Too few")]));
}

[Validate]
public sealed class Yard
{
    [ValidateWith<HullValidator>]
    public Hull Hull { get; set; } = new();

    [ValidateNested]
    public Tanker?[] Docks { get; set; } = [];
}

public sealed class Bow
{
    public string Name { get; set; } = "";
}

public sealed class Stern
{
    public string Name { get; set; } = "";
}

/// <summary>One class validates both.</summary>
public sealed class EndsValidator : IValidator<Bow>, IValidator<Stern>
{
    public ValueTask<ValidationResult> ValidateAsync(Bow value, CancellationToken cancellationToken = default) => new(new ValidationResult([new("Name", "Bow", "No bow")]));
    public ValueTask<ValidationResult> ValidateAsync(Stern value, CancellationToken cancellationToken = default) => new(new ValidationResult([new("Name", "Stern", "No stern")]));
}

[Validate]
public sealed class Ends
{
    [ValidateWith<EndsValidator>]
    public Bow Bow { get; set; } = new();

    [ValidateWith<EndsValidator>]
    public Stern Stern { get; set; } = new();
}

/// <summary>The same object in two places, and in itself.</summary>
[Validate]
public sealed class Fleet
{
    [ValidateNested]
    public Crew First { get; set; } = new("Ada");

    [ValidateNested]
    public Crew Second { get; set; } = new("Ada");
}

/// <summary>Holds simple values, objects with rules of their own, and objects whose rules are here.</summary>
public sealed partial record Cargo(IReadOnlyList<string?> Labels, IReadOnlyList<Crew?> Crews, IReadOnlyList<Hull> Hulls)
{
    private static void Validate(IValidationBuilder<Cargo> v)
    {
        v.EnsureEach(z => z.Labels).MaxLength(3);
        v.Ensure(z => z.Crews).ValidateNested();
        v.EnsureEach(z => z.Hulls, h => h.Ensure(z => z.Plates).GreaterThan(0));
    }
}

/// <summary>The form of one.</summary>
[Mutable<Cargo>]
public sealed partial class CargoModel;

/// <summary>Holds ships, each with a crew of its own. The view model's own validator has no rule for them.</summary>
[Validate]
public sealed record Convoy([property: NotEmpty] string Name, [property: ValidateNested] IReadOnlyList<Vessel?> Ships, [property: ValidateNested] Vessel? Lead = null);

/// <summary>The form of one.</summary>
[Mutable<Convoy>]
public sealed partial class ConvoyModel;

/// <summary>What a form asks: whose a failure is, and what the rules of one input say.</summary>
public class ValidatedFieldsTests
{
    [Test]
    public async Task Should_Find_The_Objects_Of_A_Base_Class()
    {
        var tanker = new Tanker { Crew = new("", new("Grace", new(""))) };

        await Located(tanker, "Crew.Captain").Should().BeEqualTo((tanker.Crew, "Captain"));
        await Located(tanker, "Crew.Backup.Backup.Captain").Should().BeEqualTo((tanker.Crew.Backup!.Backup!, "Captain"));
        await Located(tanker, "Load").Should().BeEqualTo((tanker, "Load"));
        await ( await Validate(tanker, tanker.Crew.Backup.Backup!, "Captain") ).Should().BeEquivalentTo(["Crew.Backup.Backup.Captain:NotEmpty"], CollectionOrdering.Matching);
        await ( await Validate(tanker, tanker.Crew.Backup, "Captain") ).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Find_The_Objects_Of_Copied_Members()
    {
        var boat = new Boat { Crew = new("") };

        await Located(boat, "Crew.Captain").Should().BeEqualTo((boat.Crew, "Captain"));
        await ( await Validate(boat, boat.Crew, "Captain") ).Should().BeEquivalentTo(["Crew.Captain:NotEmpty"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Take_What_Is_About_The_Field_From_A_Validator_Of_The_Whole_Value()
    {
        var yard = new Yard();

        await Located(yard, "Hull.Plates").Should().BeEqualTo((yard.Hull, "Plates"));
        await Field(yard, yard.Hull, "Plates").TryValidate(new(), out _).Should().BeFalse();
        await ( await Validate(yard, yard.Hull, "Plates") ).Should().BeEquivalentTo(["Hull.Plates:Few"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Use_A_Validator_Of_Two_Types_For_Each()
    {
        var ends = new Ends();

        await ( await Validate(ends, ends.Bow, "Name") ).Should().BeEquivalentTo(["Bow.Name:Bow"], CollectionOrdering.Matching);
        await ( await Validate(ends, ends.Stern, "Name") ).Should().BeEquivalentTo(["Stern.Name:Stern"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Find_What_Is_In_An_Object_That_Is_In_Two_Places()
    {
        var crew = new Crew("Ada", new("Grace", new("Mary")));
        var fleet = new Fleet { First = crew, Second = crew };

        await Located(fleet, "First.Backup.Backup.Captain").Should().BeEqualTo((crew.Backup!.Backup!, "Captain"));
        await Located(fleet, "Second.Backup.Backup.Captain").Should().BeEqualTo((crew.Backup.Backup!, "Captain"));
        await Located(fleet, "Second.Backup.Missing.Captain").Should().BeEqualTo((fleet, "Second.Backup.Missing.Captain"));
    }

    [Test]
    public async Task Should_Count_The_Items_That_Are_Missing()
    {
        var yard = new Yard { Docks = [null, new() { Load = "" }] };

        await Located(yard, "Docks[1].Load").Should().BeEqualTo((yard.Docks[1]!, "Load"));
        await Located(yard, "Docks[0]").Should().BeEqualTo((yard.Docks, "0"));
        await ( await Validate(yard, yard.Docks[1]!, "Load") ).Should().BeEquivalentTo(["Docks[1].Load:NotEmpty"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Find_The_Simple_Values_Of_A_Collection()
    {
        var cargo = new Cargo(new List<string?> { "a", null, "long" }, new List<Crew?> { null, new("") }, new List<Hull> { null!, new() });

        await Located(cargo, "Labels[2]").Should().BeEqualTo((cargo.Labels, "2"));
        await Located(cargo, "Labels[1]").Should().BeEqualTo((cargo.Labels, "1"));
        await ( await Validate(cargo, cargo.Labels, "2") ).Should().BeEquivalentTo(["Labels[2]:MaxLength"], CollectionOrdering.Matching);
        await ( await Validate(cargo, cargo.Labels, "1") ).Should().BeEmpty();
        await ( await Validate(cargo, cargo.Crews[1]!, "Captain") ).Should().BeEquivalentTo(["Crews[1].Captain:NotEmpty"], CollectionOrdering.Matching);
        await Located(cargo, "Hulls[1].Plates").Should().BeEqualTo((cargo.Hulls[1], "Plates"));
    }

    [Test]
    public async Task Should_Find_The_Simple_Values_Of_A_Collection_In_A_View_Model()
    {
        var cargo = new CargoModel { Labels = new List<string?> { "a", null, "long" }, Crews = new List<Crew?> { null, new("") }, Hulls = new List<Hull> { null!, new() } };

        await Located(cargo, "Labels[2]").Should().BeEqualTo((cargo.Labels, "2"));
        await Located(cargo, "Labels[1]").Should().BeEqualTo((cargo.Labels, "1"));
        await Located(cargo, "Crews[1].Captain").Should().BeEqualTo((cargo.Crews[1]!, "Captain"));
        await ( await Validate(cargo, cargo.Labels, "2") ).Should().BeEquivalentTo(["Labels[2]:MaxLength"], CollectionOrdering.Matching);
        await ( await Validate(cargo, cargo.Crews[1]!, "Captain") ).Should().BeEquivalentTo(["Crews[1].Captain:NotEmpty"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Find_What_Is_In_The_Objects_A_View_Model_Holds()
    {
        var convoy = new ConvoyModel { Ships = new List<Vessel?> { null, new() { Crew = new("") }, new() { Crew = new("") } }, Lead = new() { Crew = new("") } };

        await Located(convoy, "Ships[1].Crew.Captain").Should().BeEqualTo((convoy.Ships[1]!.Crew, "Captain"));
        await Located(convoy, "Ships[2].Crew.Captain").Should().BeEqualTo((convoy.Ships[2]!.Crew, "Captain"));
        await Located(convoy, "Lead.Crew.Captain").Should().BeEqualTo((convoy.Lead!.Crew, "Captain"));
        await ( await Validate(convoy, convoy.Ships[2]!.Crew, "Captain") ).Should().BeEquivalentTo(["Ships[2].Crew.Captain:NotEmpty"], CollectionOrdering.Matching);
        await ( await Validate(convoy, convoy.Lead!.Crew, "Captain") ).Should().BeEquivalentTo(["Lead.Crew.Captain:NotEmpty"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("3")]
    [Arguments("-1")]
    [Arguments("first")]
    public async Task Should_Not_Know_An_Item_The_Collection_Does_Not_Have(string item)
    {
        var cargo = new Cargo(new List<string?> { "a", "b", "c" }, [], []);
        await using var services = Services();

        await Fields(services, cargo).Find(cargo.Labels, "2").Should().NotBeNull();
        await Fields(services, cargo).Find(cargo.Labels, item).Should().BeNull();
    }

    // The validator of the hull is written by hand and says nothing of what is in it.
    [Test]
    [Arguments("Hull.Frame.Width")]
    [Arguments("Hull.Bolts[2]")]
    [Arguments("Hull.Bolts[2].Size")]
    [Arguments("Docks[1].Pumps[0].Valve.Size")]
    public async Task Should_Leave_What_Is_Below_An_Object_No_Validator_Looked_Into_To_The_Whole_Value(string path)
    {
        var yard = new Yard { Docks = [null, new()] };

        await Located(yard, path).Should().BeEqualTo((yard, path));
    }

    [Test]
    [Arguments("")]
    [Arguments("Nothing.Captain")]
    [Arguments("Docks[7].Load")]
    [Arguments("[0]")]
    public async Task Should_Leave_A_Path_That_Leads_Nowhere_To_The_Whole_Value(string path)
    {
        var yard = new Yard();

        await Located(yard, path).Should().BeEqualTo((yard, path));
    }

    [Test]
    public async Task Should_Not_Know_An_Object_The_Validator_Does_Not_Validate()
    {
        await using var services = Services();

        await Fields(services, new Yard()).Find(new Hull(), "Plates").Should().BeNull();
    }

    private static (object, string) Located(object value, string path)
    {
        using var services = Services();
        return Fields(services, value).Locate(path);
    }

    private static ValidatedField Field(object value, object owner, string member)
    {
        using var services = Services();
        return Fields(services, value).Find(owner, member)!;
    }

    private static async Task<string[]> Validate(object value, object owner, string member)
    {
        await using var services = Services();
        var result = await Fields(services, value).Find(owner, member)!.ValidateAsync(new(), TestContext.Current!.Execution.CancellationToken);
        return [.. result.Failures.Select(static z => z.Path + ":" + z.Code)];
    }

    private static ValidatedFields Fields(IServiceProvider services, object value) => services.GetRequiredService<ObjectValidators>().Find(value.GetType())!.Fields(services, value);

    private static ServiceProvider Services() =>
        new ServiceCollection()
           .AddSingleton<ICatalog, Catalog>()
           .AddSingleton<IPostCodes, PostCodes>()
           .AddSingleton<HullValidator>()
           .AddSingleton<EndsValidator>()
           .AddSingleton(TimeProvider.System)
           .AddValidationTestsValidators()
           .BuildServiceProvider();
}
